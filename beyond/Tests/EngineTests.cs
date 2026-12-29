using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Studio.Art;
using Studio.Core;
using Studio.Core.Unix;

namespace Studio.BeyondTests;

// Every test works in its own new temporary directory. Nothing here reads or changes the user's folders.
public sealed class EngineTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-tests-").FullName;
    readonly Journal journal;
    readonly UnixEngine engine;
    static readonly byte[] Ico = Painter.Ico(Catalog.All[0]), Other = Painter.Ico(Catalog.All[1]);
    static bool Linux => OperatingSystem.IsLinux();

    public EngineTests()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix engine");
        journal = new Journal(Path.Combine(root, "state"));
        engine = new UnixEngine(journal) { MetadataSupported = _ => false };
    }
    public void Dispose() { try { Directory.Delete(root, true); } catch (DirectoryNotFoundException) { } }

    string Folder(string name = "Órbita 雪 'x' $y") => Directory.CreateDirectory(Path.Combine(root, "work", name)).FullName;
    static string Real(string path) => UnixFolder.Resolve(path);
    Entry Apply(string folder, byte[]? icon = null) => engine.Apply(new Job(folder, "Test", icon ?? Ico), null);
    // Names, contents, permissions and date: what "exactly as before" means.
    static string Snapshot(string folder) => string.Join("\n", Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal).Select(f =>
        $"{Path.GetFileName(f)} {File.GetUnixFileMode(f)} {Convert.ToHexString(File.ReadAllBytes(f))}")) + "\n" + Directory.GetLastWriteTimeUtc(folder).Ticks + " " + File.GetUnixFileMode(folder);

    [Fact]
    public void ApplyAndUndoGiveBackTheSameFolder()
    {
        var folder = Folder();
        File.WriteAllText(Path.Combine(folder, "notes.txt"), "mine");
        var originalTime = new DateTime(2020, 5, 4, 3, 2, 1, DateTimeKind.Utc);
        Directory.SetLastWriteTimeUtc(folder, originalTime);
        var before = Snapshot(folder);
        var entry = Apply(folder);
        Assert.Equal(Phase.Applied, entry.State);
        if (Linux)
        {
            var icon = Assert.Single(Directory.GetFiles(folder, ".cm-*.png"));
            Assert.Equal($"[Desktop Entry]\nIcon=./{Path.GetFileName(icon)}\n", File.ReadAllText(Path.Combine(folder, ".directory")));
            Assert.Equal(UnixEngine.Pictures(Ico)[256], File.ReadAllBytes(icon));
            // Dolphin ignores changes that leave the same whole modification second.
            Assert.True(Directory.GetLastWriteTimeUtc(folder) >= originalTime.AddSeconds(1));
        }
        Assert.True((Directory.GetLastWriteTimeUtc(folder) - originalTime).TotalSeconds is > 0 and < 3);
        engine.Undo(entry.Id);
        Assert.Equal(before, Snapshot(folder));
        Assert.Throws<InvalidOperationException>(() => engine.Undo(entry.Id));
    }

    [Fact]
    public void FileManagersHearAboutTheChangeAtOnce()
    {
        Assert.SkipUnless(Linux, "inotify");
        var folder = Folder("heard");
        using var heard = new SemaphoreSlim(0);
        // Attributes alone: a notice of new contents makes the managers wait two seconds.
        using var watcher = new FileSystemWatcher(Path.GetDirectoryName(folder)!) { NotifyFilter = NotifyFilters.Attributes };
        watcher.Changed += (_, e) => { if (e.Name == "heard") heard.Release(); };
        watcher.EnableRaisingEvents = true;
        var entry = Apply(folder);
        Assert.True(heard.Wait(5000), "apply");
        while (heard.Wait(200)) { }
        engine.Undo(entry.Id);
        Assert.True(heard.Wait(5000), "undo");
    }

    [Theory]
    [InlineData("# kept\n[Desktop Entry]\nName=Proyectos\nIcon[es]=x\nIcon=folder-red\n\n[Dolphin]\nViewMode=1\n")]
    [InlineData("[Dolphin]\r\nSorting=2\r\n")]
    [InlineData("[Dolphin]\nIcon=not-this-one")]
    [InlineData("")]
    public void ForeignSettingsStayAndComeBackByteForByte(string text)
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder();
        var file = Path.Combine(folder, ".directory");
        File.WriteAllText(file, text);
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var before = Snapshot(folder);
        var entry = Apply(folder);
        var now = File.ReadAllText(file);
        Assert.StartsWith("./.cm-", DirectoryEntry.Icon(Encoding.UTF8.GetBytes(now)));
        foreach (var line in text.Split('\n').Where(l => l.Length > 0 && !l.StartsWith("Icon", StringComparison.Ordinal))) Assert.Contains(line, now);
        if (text.Contains("not-this-one")) Assert.Contains("Icon=not-this-one", now);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
        engine.Undo(entry.Id);
        Assert.Equal(before, Snapshot(folder));
    }

    [Fact]
    public void RestylingKeepsOneIconAndUndoWalksBack()
    {
        var folder = Folder();
        var clean = Snapshot(folder);
        var first = Apply(folder);
        var styled = Snapshot(folder);
        var second = Apply(folder, Other);
        if (Linux) Assert.Single(Directory.GetFiles(folder, ".cm-*.png"));
        Assert.Throws<IOException>(() => engine.Undo(first.Id));
        engine.Undo(second.Id);
        Assert.Equal(styled, Snapshot(folder));
        engine.Undo(first.Id);
        Assert.Equal(clean, Snapshot(folder));
        Assert.Equal(Ico, journal.ReadArchived(first.IconHash));
        Assert.Equal(Other, journal.ReadArchived(second.IconHash));
    }

    [Fact]
    public void AChangeFromOutsideStopsUndoWithoutTouchingAnything()
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder();
        var entry = Apply(folder);
        File.AppendAllText(Path.Combine(folder, ".directory"), "Comment=me\n");
        var before = Snapshot(folder);
        Assert.Throws<IOException>(() => engine.Undo(entry.Id));
        Assert.Equal(before, Snapshot(folder));
        Assert.Equal(Phase.Applied, journal.Load(entry.Id).State);
    }

    [Fact]
    public void AnEditBetweenPlanAndApplyIsAConflict()
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder();
        var target = Assert.Single(engine.Plan([folder], false, default));
        Assert.Null(target.Error);
        File.WriteAllText(Path.Combine(folder, ".directory"), "[Dolphin]\n");
        var before = Snapshot(folder);
        Assert.Throws<IOException>(() => engine.Apply(new Job(folder, "Test", Ico, target.Revision), null));
        Assert.Equal(before, Snapshot(folder));
        Assert.Empty(journal.List());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AFailureHalfWayLeavesTheFolderAsItWas(int step)
    {
        var folder = Folder();
        Apply(folder);
        var before = Snapshot(folder);
        int count = 0;
        bool armed = true;
        engine.BeforeWrite = _ => { if (armed && count++ == step) { armed = false; throw new IOException("Injected"); } };
        if (!Linux && step == 2) return;
        Assert.Throws<IOException>(() => Apply(folder, Other));
        Assert.Equal(before, Snapshot(folder));
        Assert.Equal(1, journal.List().Count(e => e.State == Phase.Restored));
    }

    [Fact]
    public void AnInterruptedChangeCanBeUndoneLater()
    {
        var folder = Folder();
        var before = Snapshot(folder);
        // The process "dies": neither the change nor its repair finishes.
        int count = 0;
        engine.BeforeWrite = _ => { if (count++ >= 1) throw new IOException("Power cut"); };
        Assert.Throws<IOException>(() => Apply(folder));
        Assert.NotEqual(before, Snapshot(folder));
        var pending = Assert.Single(new Journal(journal.Root).List());
        Assert.NotEqual(Phase.Restored, pending.State);
        new UnixEngine(new Journal(journal.Root)) { MetadataSupported = _ => false }.Undo(pending.Id);
        Assert.Equal(before, Snapshot(folder));
    }

    [Fact]
    public void ARenamedOrMovedFolderIsFound()
    {
        var folder = Folder("before");
        var entry = Apply(folder);
        Assert.SkipUnless(entry.Identity.StartsWith("u1-", StringComparison.Ordinal), "File system without birth dates");
        var renamed = Path.Combine(root, "work", "after");
        Directory.Move(folder, renamed);
        Assert.Equal(Real(renamed), engine.Locate(entry));
        var moved = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "elsewhere")).FullName, "deep");
        Directory.Move(renamed, moved);
        Assert.Equal(Real(moved), engine.Locate(entry));
        // A new folder at the old path is somebody else's.
        Directory.CreateDirectory(folder);
        engine.Undo(entry.Id);
        Assert.Empty(Directory.GetFileSystemEntries(moved));
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void LinksAreNeverFollowed()
    {
        var folder = Folder("real");
        var link = Path.Combine(root, "work", "link");
        Directory.CreateSymbolicLink(link, folder);
        Assert.NotNull(Assert.Single(engine.Plan([link], false, default)).Error);
        Assert.Throws<IOException>(() => Apply(link));
        Assert.SkipUnless(Linux, ".directory");
        var outside = Path.Combine(root, "outside"); File.WriteAllText(outside, "[Desktop Entry]\n");
        var file = Path.Combine(folder, ".directory");
        File.CreateSymbolicLink(file, outside);
        Assert.NotNull(Assert.Single(engine.Plan([folder], false, default)).Error);
        Assert.ThrowsAny<IOException>(() => Apply(folder));
        File.Delete(file);
        Run("ln", outside, file);
        Assert.ThrowsAny<Exception>(() => Apply(folder));
        Assert.Equal("[Desktop Entry]\n", File.ReadAllText(outside));
        File.Delete(file);
        Run("mkfifo", file);
        Assert.ThrowsAny<Exception>(() => Apply(folder));
    }
    static void Run(string program, params string[] arguments) { using var p = Process.Start(program, arguments); p.WaitForExit(); Assert.Equal(0, p.ExitCode); }

    [Fact]
    public void ProtectedPlacesAreRefused()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] refused = ["/", "/usr/share", "/etc", "/home", "/tmp", "/var/lib", home, Path.Combine(home, ".config"), AppContext.BaseDirectory, journal.Root, "relative", "/proc/self"];
        foreach (var path in refused.Where(p => !p.StartsWith('/') || Directory.Exists(p)))
        {
            Assert.NotNull(Assert.Single(engine.Plan([path], false, default)).Error);
            Assert.ThrowsAny<Exception>(() => Apply(path));
        }
        var git = Directory.CreateDirectory(Path.Combine(root, "work", ".git", "hooks")).FullName;
        Assert.NotNull(Assert.Single(engine.Plan([git], false, default)).Error);
        foreach (var path in new[] { "/run/media/me/USB/Fotos", "/mnt/data/x", "/media/me/USB/x", "/var/home/me/x", "/srv/x", "/data/x" }) UnixFolder.Check(path, journal.Root, false);
        foreach (var path in new[] { "/run/media/me/", "/run/user/1000/x", "/var/home/me", "/opt/x", "/nix/store" }) Assert.ThrowsAny<UnauthorizedAccessException>(() => UnixFolder.Check(path.TrimEnd('/') is var p && path.EndsWith('/') ? p[..p.LastIndexOf('/')] : p, journal.Root, false));
    }

    [Fact]
    public void ResetRemovesAnyIconAndCanBeUndone()
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder();
        File.WriteAllText(Path.Combine(folder, ".directory"), "[Desktop Entry]\nIcon=folder-blue\nComment=x\n");
        var before = Snapshot(folder);
        var entry = engine.Reset(folder, null, null);
        Assert.Equal("[Desktop Entry]\nComment=x\n", File.ReadAllText(Path.Combine(folder, ".directory")));
        Assert.Throws<InvalidOperationException>(() => engine.Reset(folder, null, null));
        engine.Undo(entry.Id);
        Assert.Equal(before, Snapshot(folder));
        var styled = Apply(folder);
        engine.Reset(folder, null, null);
        Assert.Empty(Directory.GetFiles(folder, ".cm-*"));
        engine.Undo(journal.List()[0].Id);
        engine.Undo(styled.Id);
        Assert.Equal(before, Snapshot(folder));
    }

    [Fact]
    public void AnImportedRecordCannotNameOtherFiles()
    {
        var folder = Folder();
        var entry = Apply(folder);
        Assert.True(entry.IsValid);
        var slot = entry.Unix!.Slots[0];
        foreach (var name in new[] { "../x", "notes.txt", "/etc/passwd", ".cm-x.png", ".cm-00000000000000000000000000000000.png\n", "" })
            Assert.False((entry with { Unix = new([slot with { Name = name }]) }).IsValid);
        Assert.False((entry with { Unix = new([slot with { Kind = SlotKind.Metadata, Name = "metadata::trusted" }]) }).IsValid);
        Assert.False((entry with { Unix = new([slot with { Kind = (SlotKind)9 }]) }).IsValid);
        Assert.False((entry with { Unix = new([slot with { Mode = 0x9FF }]) }).IsValid);
        Assert.False((entry with { Unix = new([slot, slot]) }).IsValid);
        Assert.False((entry with { Unix = new([null!]) }).IsValid);
        Assert.False((entry with { Unix = new(null!) }).IsValid);
        Assert.False((entry with { Unix = new([slot with { Before = [1], BeforeHash = new string('A', 64) }]) }).IsValid);
        var copy = JsonSerializer.Deserialize<Entry>(JsonSerializer.SerializeToUtf8Bytes(entry))!;
        Assert.True(copy.IsValid);
        Assert.Equal(entry.Unix.Slots.Length, copy.Unix!.Slots.Length);
    }

    [Fact]
    public void HistoryTravelsInABackup()
    {
        var folder = Folder();
        Apply(folder); var second = Apply(folder, Other);
        using var zip = new MemoryStream();
        journal.Export(zip); zip.Position = 0;
        var other = new Journal(Path.Combine(root, "restored"));
        Assert.Equal((2, 0), other.Import(zip) is var r ? (r.Added, r.Skipped) : default);
        new UnixEngine(other) { MetadataSupported = _ => false }.Undo(second.Id);
    }

    [Fact]
    public void RecursivePlanSkipsHiddenGeneratedAndLinkedFolders()
    {
        var top = Folder("tree");
        foreach (var sub in new[] { "a/b", ".hidden/x", "node_modules/y", "env" }) Directory.CreateDirectory(Path.Combine(top, sub));
        File.WriteAllText(Path.Combine(top, "env", "pyvenv.cfg"), "");
        Directory.CreateSymbolicLink(Path.Combine(top, "loop"), top);
        var plan = engine.Plan([top], true, default);
        Assert.Equal(["tree", "a", "b"], plan.Select(t => Path.GetFileName(t.Folder)));
        Assert.All(plan, t => Assert.Null(t.Error));
        Assert.ThrowsAny<OperationCanceledException>(() => engine.Plan([top], true, new CancellationToken(true)));
    }

    [Fact]
    public void GitIgnoresTheIconsLocally()
    {
        var repo = Folder("repo");
        Run("git", "init", "-q", repo);
        var folder = Directory.CreateDirectory(Path.Combine(repo, "docs")).FullName;
        File.WriteAllText(Path.Combine(folder, "a.txt"), "a");
        Apply(folder); Apply(folder, Other);
        using var status = Process.Start(new ProcessStartInfo("git", ["-C", repo, "status", "--porcelain", "-uall"]) { RedirectStandardOutput = true })!;
        Assert.Equal("?? docs/a.txt", status.StandardOutput.ReadToEnd().Trim());
        Assert.Equal(1, File.ReadAllLines(Path.Combine(repo, ".git", "info", "exclude")).Count(l => l == UnixGit.Entries[0]));
    }

    [Fact]
    public void AStyledFolderIsCreatedOrNothingIs()
    {
        var parent = Folder("parent");
        var entry = new Engine(journal).CreateStyledFolder(parent, "Nueva", "Test", Ico);
        Assert.True(Directory.Exists(Path.Combine(parent, "Nueva")));
        Assert.Equal(Phase.Applied, entry.State);
        Assert.Throws<IOException>(() => new Engine(journal).CreateStyledFolder(parent, "Nueva", "Test", Ico));
        foreach (var bad in new[] { "a:b", "CON", "x?", "a/b", ".x", "" }) Assert.ThrowsAny<Exception>(() => new Engine(journal).CreateStyledFolder(parent, bad, "Test", Ico));
        Assert.ThrowsAny<Exception>(() => new Engine(journal).CreateStyledFolder(parent, "Otra", "Test", [1, 2, 3]));
        Assert.Single(Directory.GetDirectories(parent));
        engine.BeforeWrite = _ => throw new IOException("Injected");
        Assert.ThrowsAny<IOException>(() => engine.CreateStyledFolder(parent, "Otra", "Test", Ico, ""));
        Assert.Single(Directory.GetDirectories(parent));
    }

    [Fact]
    public void TwoWritersWaitForEachOther()
    {
        var gate = journal.Lock();
        var watch = Stopwatch.StartNew();
        var other = Task.Run(() => { using (new Journal(journal.Root).Lock(5000)) return watch.ElapsedMilliseconds; }, TestContext.Current.CancellationToken);
        Thread.Sleep(300);
        gate.Dispose();
        Assert.InRange(other.GetAwaiter().GetResult(), 250, 4000);
    }

    [Fact]
    public void DesktopMetadataIsWrittenAndRestored()
    {
        // GVfs keeps metadata only for the user's own places, so this one works under the home folder.
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var folder = Path.Combine(home, "cromaleta-test-" + Guid.NewGuid().ToString("N"));
        Assert.SkipUnless(Linux, "GVfs");
        Directory.CreateDirectory(folder);
        try
        {
            Assert.SkipUnless(GvfsMetadata.Supported(folder), "No GVfs in this session");
            var real = new UnixEngine(journal);
            GvfsMetadata.Set(folder, "file:///usr/share/pixmaps/old.png");
            var first = real.Apply(new Job(folder, "Test", Ico), null);
            Assert.Equal(first.Unix!.Slots[0].Name, GvfsMetadata.Get(folder));
            Assert.Equal(Path.Combine(folder, first.Unix.Slots[0].Name), GvfsMetadata.Get(folder, UnixEngine.ThunarIcon));
            var reset = real.Reset(folder, null, null);
            Assert.Null(GvfsMetadata.Get(folder));
            real.Undo(reset.Id); real.Undo(first.Id);
            Assert.Equal("file:///usr/share/pixmaps/old.png", GvfsMetadata.Get(folder));
            Assert.Null(GvfsMetadata.Get(folder, UnixEngine.ThunarIcon));
        }
        finally { Directory.Delete(folder, true); }
    }

    // Findings of the independent audit, 22-12-2026.
    [Fact]
    public void APriorIconMustBeOneOfTheRecordedPlaces()
    {
        var folder = Folder();
        Apply(folder); var second = Apply(folder, Other);
        Assert.True(second.IsValid);
        if (second.PriorIcon != null) Assert.False((second with { PriorIcon = "/tmp/evil" }).IsValid);
        Assert.False((second with { PriorIcon = "../x", PriorHash = new string('A', 64) }).IsValid);
    }

    [Theory]
    [InlineData("link")]
    [InlineData("large")]
    [InlineData("edit")]
    public void WhateverAnotherProgramPutsThereSurvives(string kind)
    {
        Assert.SkipUnless(Linux, ".directory");
        var path = Folder(); var file = Path.Combine(path, ".directory");
        File.WriteAllText(file, "[Desktop Entry]\n");
        var outside = Path.Combine(root, "outside"); File.WriteAllText(outside, "keep");
        using var folder = UnixFolder.Open(path, journal.Root);
        var expected = UnixFolder.Hash(File.ReadAllBytes(file));
        folder.BetweenChecks = () =>
        {
            File.Delete(file);
            if (kind == "link") File.CreateSymbolicLink(file, outside); else File.WriteAllText(file, kind == "large" ? new string('x', 100_000) : "theirs");
        };
        Assert.ThrowsAny<IOException>(() => folder.Replace(".directory", expected, "mine"u8.ToArray(), 0x1A4, DirectoryEntry.Limit));
        Assert.Equal(kind switch { "link" => "keep", "large" => new string('x', 100_000), _ => "theirs" }, File.ReadAllText(file));
        Assert.Equal([".directory"], Directory.GetFileSystemEntries(path).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFileLeftAsideByAPowerCutComesBack(bool replaced)
    {
        Assert.SkipUnless(Linux, ".directory");
        var path = Folder(); var file = Path.Combine(path, ".directory");
        File.WriteAllText(file, "old");
        var hash = UnixFolder.Hash(File.ReadAllBytes(file));
        File.Move(file, Path.Combine(path, ".cm-" + Journal.Hash(".directory"u8)[..32].ToLowerInvariant() + ".bak"));
        if (replaced) File.WriteAllText(file, "new");
        using var folder = UnixFolder.Open(path, journal.Root);
        folder.Recover(".directory", DirectoryEntry.Limit, [hash]);
        Assert.Equal(replaced ? "new" : "old", File.ReadAllText(file));
        Assert.Single(Directory.GetFileSystemEntries(path));
    }

    [Fact]
    public void SwappingWorksWithoutTheAtomicExchange()
    {
        Assert.SkipUnless(Linux, ".directory");
        Native.SimpleFileSystem = true;
        try { ApplyAndUndoGiveBackTheSameFolder(); RestylingKeepsOneIconAndUndoWalksBack(); }
        finally { Native.SimpleFileSystem = false; }
    }

    [Fact]
    public void ALargeEarlierIconIsKeptAndTravels()
    {
        var big = new byte[3_900_000]; new Random(1).NextBytes(big);
        var hash = journal.Archive(big);
        Assert.Equal(big, journal.ReadArchived(hash));
        using var zip = new MemoryStream(); journal.Export(zip); zip.Position = 0;
        var other = new Journal(Path.Combine(root, "other")); other.Import(zip);
        Assert.Equal(big, other.ReadArchived(hash));
        Assert.Throws<InvalidDataException>(() => journal.Archive(new byte[Journal.IconLimit + 1]));
    }

    static string Aside => ".cm-" + Journal.Hash(".directory"u8)[..32].ToLowerInvariant() + ".bak";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANewDesignAfterAPowerCutFindsTheOriginal(bool simple)
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder(); var file = Path.Combine(folder, ".directory");
        File.WriteAllText(file, "[Desktop Entry]\nComment=mine\n");
        // The light goes out between the two renames, and the user styles the folder again instead of undoing.
        bool dark = false;
        engine.BeforeWrite = s =>
        {
            if (s.Name == ".directory" && !dark) { File.Move(file, Path.Combine(folder, Aside)); dark = true; }
            if (dark) throw new IOException("Power cut");   // not even the repair runs
        };
        Assert.ThrowsAny<IOException>(() => Apply(folder));
        engine.BeforeWrite = null;
        Native.SimpleFileSystem = simple;
        try
        {
            var second = Apply(folder, Other);
            Assert.Contains("Comment=mine", File.ReadAllText(file));
            engine.Undo(second.Id);
        }
        finally { Native.SimpleFileSystem = false; }
        Assert.Equal("[Desktop Entry]\nComment=mine\n", File.ReadAllText(file));
        Assert.False(File.Exists(Path.Combine(folder, Aside)));
    }

    [Fact]
    public void AnUnknownFileSetAsideNeverBecomesTheSettings()
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder();
        File.WriteAllText(Path.Combine(folder, Aside), "[Desktop Entry]\nIcon=planted\n");
        var entry = Apply(folder);
        engine.Undo(entry.Id);
        Assert.False(File.Exists(Path.Combine(folder, ".directory")));
        Assert.Equal("[Desktop Entry]\nIcon=planted\n", File.ReadAllText(Assert.Single(Directory.GetFileSystemEntries(folder))));
    }

    [Fact]
    public void AnEditInTheMiddleOfApplyLeavesNothingBehind()
    {
        Assert.SkipUnless(Linux, ".directory");
        var folder = Folder(); var file = Path.Combine(folder, ".directory");
        File.WriteAllText(file, "[Desktop Entry]\n");
        engine.BeforeWrite = s => { if (s.Name == ".directory") { engine.BeforeWrite = null; File.WriteAllText(file, "theirs"); } };
        Assert.Throws<IOException>(() => Apply(folder));
        Assert.Equal("theirs", File.ReadAllText(file));
        Assert.Equal([".directory"], Directory.GetFileSystemEntries(folder).Select(Path.GetFileName));
        Assert.Equal(Phase.Restored, Assert.Single(journal.List()).State);
    }
}
