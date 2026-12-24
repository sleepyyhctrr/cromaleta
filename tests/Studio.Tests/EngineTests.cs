using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.ExceptionServices;
using Studio.Art;
using Xunit;
using System.Windows.Media.Imaging;

namespace Studio.Core.Tests;

[Collection("Shell")]
public sealed class EngineTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("Cromaleta-test-").FullName;
    private readonly Engine engine;
    private readonly string folder;
    private readonly byte[] icon = Sample.Value;
    private static readonly Lazy<byte[]> Sample = new(() => Sta(() => Painter.Ico(Catalog.All[0])));
    internal static T Sta<T>(Func<T> action)
    {
        T? result = default;
        Exception? error = null;
        Thread thread = new(() => { try { result = action(); } catch (Exception e) { error = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        return result!;
    }

    public EngineTests()
    {
        folder = Directory.CreateDirectory(Path.Combine(root, "Diseño 雪")).FullName;
        engine = new Engine(new Journal(Path.Combine(root, "journal")));
    }
    public void Dispose()
    {
        if (!Path.GetFullPath(root).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-test-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException();
        Directory.Delete(root, true);
        GC.SuppressFinalize(this);
    }

    // Independent of Explorer's thumbnail provider, including on headless runners.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RefreshHoldsTransactionAndRestoresShellFlags(bool success)
    {
        var ini = Path.Combine(folder, "desktop.ini");
        var before = "[ViewState]\r\nFolderType=Videos\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        var original = File.GetAttributes(folder);
        var originalIni = File.GetAttributes(ini);
        var calls = 0;
        var guarded = new Engine(engine.History)
        {
            RefreshIcon = (path, name) =>
            {
                calls++;
                Assert.Equal(folder, path);
                var pending = Assert.Single(engine.History.List(TestContext.Current.CancellationToken));
                Assert.Equal(Phase.Pending, pending.State);
                Assert.Equal(pending.IconName, name);
                Assert.Equal(pending.After, File.ReadAllBytes(ini));
                Assert.Throws<IOException>(() => { using var other = engine.History.Lock(); });
                Assert.ThrowsAny<IOException>(() => File.Move(ini, ini + ".renamed"));
                File.SetAttributes(ini, FileAttributes.Normal);
                File.SetAttributes(folder, original);
                return success;
            }
        };
        var entry = guarded.Apply(new(folder, "Test", icon));
        Assert.Equal(1, calls);
        Assert.Equal(entry.After, File.ReadAllBytes(ini));
        Assert.Equal(originalIni | FileAttributes.Hidden | FileAttributes.System, File.GetAttributes(ini));
        Assert.Equal(original | FileAttributes.ReadOnly, File.GetAttributes(folder));
        engine.Undo(entry.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(originalIni, File.GetAttributes(ini));
        Assert.Equal(original, File.GetAttributes(folder));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ConcurrentIniEditDuringRefreshIsPreservedForReview(bool success)
    {
        string ini = Path.Combine(folder, "desktop.ini");
        byte[] before = "[ViewState]\nMode=1\n"u8.ToArray();
        byte[] external = "[ViewState]\nMode=2\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        var guarded = new Engine(engine.History)
        {
            RefreshIcon = (_, _) =>
            {
                using var writer = new FileStream(ini, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
                writer.Write(external);
                writer.SetLength(external.Length);
                return success;
            }
        };
        var error = Assert.Throws<IOException>(() => guarded.Apply(new(folder, "Test", icon)));
        var pending = Assert.Single(engine.History.List(TestContext.Current.CancellationToken));
        Assert.Contains(pending.Id.ToString(), error.Message);
        Assert.Equal(Phase.Pending, pending.State);
        Assert.Equal(before, pending.Before);
        Assert.Equal(external, File.ReadAllBytes(ini));
        Assert.Throws<IOException>(() => engine.Undo(pending.Id));
        Assert.Equal(external, File.ReadAllBytes(ini));
        // Simulate resolving the conflict manually, then recover the pending operation.
        File.SetAttributes(ini, FileAttributes.Normal);
        File.WriteAllBytes(ini, pending.After);
        engine.Undo(pending.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.False(File.Exists(Path.Combine(folder, pending.IconName)));
    }

    [Fact]
    public async Task OnlyTheRecordsOfTheBatchCountAsUnfinished()
    {
        var token = TestContext.Current.CancellationToken;
        string ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(ini, "[ViewState]\nMode=1\n");
        Guid mine = Guid.NewGuid();
        var guarded = new Engine(engine.History) { RefreshIcon = (_, _) =>
        {
            using var writer = new FileStream(ini, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            writer.Write("[ViewState]\nMode=2\n"u8);
            writer.SetLength(19);
            return true;
        } };
        var outcome = Assert.Single(await guarded.ApplyAsync([new(folder, "Test", icon)], null, token, mine));
        Assert.NotNull(outcome.Error);
        var open = Assert.Single(engine.Unfinished(mine));
        Assert.Equal((mine, Phase.Pending), (open.Batch, open.State));
        Assert.Empty(engine.Unfinished(Guid.NewGuid()));
        File.SetAttributes(ini, FileAttributes.Normal);
        File.WriteAllBytes(ini, open.After);
        engine.Undo(open.Id);
        Assert.Empty(engine.Unfinished(mine));
        Assert.Equal("[ViewState]\nMode=1\n", File.ReadAllText(ini));
    }

    [Fact]
    public void ExactUndoInReverseOrder()
    {
        string ini = Path.Combine(folder, "desktop.ini");
        byte[] before = Encoding.UTF8.GetBytes("; keep me\n[.ShellClassInfo]\nIconFile=über.ico\nIconIndex=13\nLocalizedResourceName=Git\n[ViewState]\nMode=4\n");
        File.WriteAllBytes(ini, before);
        File.SetAttributes(ini, FileAttributes.Hidden);
        var original = File.GetAttributes(folder);
        var e = engine.Apply(new(folder, "A", icon));
        var f = engine.Apply(new(folder, "B", icon));
        Assert.Throws<IOException>(() => engine.Undo(e.Id));
        engine.Undo(f.Id);
        Assert.Equal(e.After, File.ReadAllBytes(ini));
        engine.Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(FileAttributes.Hidden, File.GetAttributes(ini));
        Assert.Equal(original, File.GetAttributes(folder));
        Assert.Single(Directory.GetFiles(folder));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExternalChangesBlockUndo(bool changeIni)
    {
        var e = engine.Apply(new(folder, "A", icon));
        string path = Path.Combine(folder, changeIni ? "desktop.ini" : e.IconName);
        using (var stream = new FileStream(path, FileMode.Append)) stream.WriteByte(80);
        var content = File.ReadAllBytes(path);
        Assert.Throws<IOException>(() => engine.Undo(e.Id));
        Assert.Equal(content, File.ReadAllBytes(path));
        Assert.Equal(Phase.Applied, engine.History.List(TestContext.Current.CancellationToken).Single().State);
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Write)) stream.SetLength(content.Length - 1);
        engine.Undo(e.Id);
    }

    [Fact]
    public void ShellIconReflectsApplyAndUndoImmediately() => Sta(() =>
    {
        var before = Painter.Png(ShellIcon.Read(folder));
        var e = engine.Apply(new(folder, "A", icon));
        var applied = Painter.Png(ShellIcon.Read(folder));
        Assert.False(applied.SequenceEqual(before));
        engine.Undo(e.Id);
        Assert.True(Painter.Png(ShellIcon.Read(folder)).SequenceEqual(before));
        return true;
    });

    [Fact]
    public void RenamedFolderKeepsUndoAndReplacementIsLeftUntouched()
    {
        var e = engine.Apply(new(folder, "A", icon));
        Assert.Equal(folder, engine.Locate(e));
        var moved = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "otra")).FullName, "Movida 雪");
        Directory.Move(folder, moved);
        // A different folder created at the old path has another identity and must never receive the old undo.
        var replacement = Directory.CreateDirectory(folder).FullName;
        Assert.False(engine.CanRestoreAtOriginalLocation(e));
        Assert.Equal(moved, engine.Locate(e));
        Assert.Equal(e.Id, Assert.Single(engine.Changes(moved)).Id);
        Assert.Empty(engine.Changes(replacement));
        Assert.Equal(moved, Assert.Single(engine.PlanManaged(TestContext.Current.CancellationToken)).Folder);
        engine.Undo(e.Id);
        Assert.Empty(Directory.EnumerateFileSystemEntries(replacement));
        Assert.Empty(Directory.EnumerateFileSystemEntries(moved));
    }

    [Fact]
    public void DeletedFolderCannotBeLocated()
    {
        var e = engine.Apply(new(folder, "A", icon));
        File.SetAttributes(folder, FileAttributes.Directory);
        Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        Assert.Null(engine.Locate(e));
        Assert.Throws<IOException>(() => engine.Undo(e.Id));
        Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
    }

    [Fact]
    public void InterruptedAfterIni()
    {
        var e = engine.Apply(new(folder, "A", icon));
        File.WriteAllBytes(Path.Combine(engine.History.Root, $"{e.Id:N}.json"), JsonSerializer.SerializeToUtf8Bytes(e with { State = Phase.Pending }));
        var reopened = new Engine(new Journal(engine.History.Root));
        reopened.Undo(e.Id);
        Assert.Empty(Directory.GetFiles(folder));
        Assert.Equal(Phase.Restored, reopened.History.List(TestContext.Current.CancellationToken).Single().State);
    }

    [Fact]
    public void JunctionCannotEscapeRoot()
    {
        var link = Path.Combine(root, "link");
        var p = new System.Diagnostics.ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true };
        p.ArgumentList.Add("/d"); p.ArgumentList.Add("/c"); p.ArgumentList.Add("mklink"); p.ArgumentList.Add("/J"); p.ArgumentList.Add(link); p.ArgumentList.Add(folder);
        using var proc = System.Diagnostics.Process.Start(p)!;
        proc.WaitForExit();
        Assert.Equal(0, proc.ExitCode);
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "child"));
            Assert.Throws<IOException>(() => engine.Apply(new(Path.Combine(link, "child"), "A", icon)));
            Assert.NotNull(engine.Plan([link], true, TestContext.Current.CancellationToken).Single().Error);
            Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
        }
        finally { Directory.Delete(link); }
    }

    [Fact]
    public void LongPaths()
    {
        var target = folder;
        for (int i = 0; i < 5; i++) target = Path.Combine(target, new string('é', 62));
        Directory.CreateDirectory(target);
        var e = engine.Apply(new(target, "A", icon));
        Assert.True(File.Exists(Path.Combine(target, e.IconName)));
        engine.Undo(e.Id);
        Assert.Empty(Directory.GetFiles(target));
    }

    [Fact]
    public void MalformedAndReadOnlyLeaveNoTraces()
    {
        var ini = Path.Combine(folder, "desktop.ini");
        File.WriteAllBytes(ini, [255, 254, 1]);
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "A", icon)));
        File.WriteAllBytes(ini, [65]);
        File.SetAttributes(ini, FileAttributes.ReadOnly);
        try { Assert.Throws<UnauthorizedAccessException>(() => engine.Apply(new(folder, "A", icon))); }
        finally { File.SetAttributes(ini, FileAttributes.Normal); }
        Assert.Single(Directory.GetFiles(folder));
        Assert.Empty(engine.History.List(TestContext.Current.CancellationToken));
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "A", [1, 2])));
    }

    [Fact]
    public void GitRepositoriesGetLocalExcludeWithoutTouchingGitignore()
    {
        var parent = Directory.CreateDirectory(Path.Combine(root, "Proyectos")).FullName;
        var plain = Directory.CreateDirectory(Path.Combine(parent, "Notas")).FullName;
        var repo = Directory.CreateDirectory(Path.Combine(parent, "Repo")).FullName;
        var gitDir = Directory.CreateDirectory(Path.Combine(repo, ".git")).FullName;
        var infoDir = Directory.CreateDirectory(Path.Combine(gitDir, "info")).FullName;
        var excludeFile = Path.Combine(infoDir, "exclude");
        File.WriteAllText(excludeFile, "# keep\n*.log\n");
        var gitignore = Path.Combine(repo, ".gitignore");
        File.WriteAllText(gitignore, "node_modules\n");
        var src = Directory.CreateDirectory(Path.Combine(repo, "src")).FullName;

        // Recursive planning includes repositories and their folders, but still skips the internal .git directory.
        var list = engine.Plan([parent], true, TestContext.Current.CancellationToken);
        Assert.Equal(4, list.Count);
        Assert.All(list, t => Assert.Null(t.Error));
        Assert.DoesNotContain(list, t => t.Folder.Equals(Path.Combine(repo, ".git"), StringComparison.OrdinalIgnoreCase));

        Assert.True(list.Single(t => t.Folder == src).InGitRepository);
        Assert.False(list.Single(t => t.Folder == plain).InGitRepository);
        var entry = engine.Apply(new(src, "A", icon));
        Assert.True(File.Exists(Path.Combine(src, entry.IconName)));
        var exclude = File.ReadAllText(excludeFile);
        Assert.Contains("# keep", exclude);
        Assert.Contains("*.log", exclude);
        Assert.Contains("desktop.ini", exclude);
        Assert.Contains("cm-*.ico", exclude);
        Assert.Equal("node_modules\n", File.ReadAllText(gitignore));

        // Applying again inside the same repo is idempotent and keeps the original owner content.
        var repoEntry = engine.Apply(new(repo, "B", icon));
        var lines = File.ReadAllText(excludeFile).Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).ToArray();
        Assert.Equal(1, lines.Count(l => l == "desktop.ini"));
        Assert.Equal(1, lines.Count(l => l == "cm-*.ico"));
        Assert.Equal("node_modules\n", File.ReadAllText(gitignore));

        // Linked worktrees resolve .git file -> gitdir -> commondir for the shared local exclude.
        var common = Directory.CreateDirectory(Path.Combine(root, "main", ".git")).FullName;
        Directory.CreateDirectory(Path.Combine(common, "info"));
        var worktreeGit = Directory.CreateDirectory(Path.Combine(common, "worktrees", "demo")).FullName;
        File.WriteAllText(Path.Combine(worktreeGit, "commondir"), "../..");
        var worktree = Directory.CreateDirectory(Path.Combine(parent, "Worktree")).FullName;
        File.WriteAllText(Path.Combine(worktree, ".git"), $"gitdir: {worktreeGit}\n");
        File.WriteAllText(Path.Combine(worktreeGit, "gitdir"), Path.Combine(worktree, ".git") + "\n");
        var worktreeEntry = engine.Apply(new(worktree, "A", icon));
        var commonExclude = File.ReadAllText(Path.Combine(common, "info", "exclude"));
        Assert.Contains("desktop.ini", commonExclude);
        Assert.Contains("cm-*.ico", commonExclude);
        engine.Undo(worktreeEntry.Id);
        engine.Undo(repoEntry.Id);
        engine.Undo(entry.Id);
    }

    [Fact]
    public void GitInfoJunctionCannotRedirectExclusions()
    {
        var git = Directory.CreateDirectory(Path.Combine(folder, ".git")).FullName;
        var link = Path.Combine(git, "info");
        var outside = Directory.CreateDirectory(Path.Combine(root, "unrelated")).FullName;
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true };
        foreach (var arg in new[] { "/d", "/c", "mklink", "/J", link, outside }) start.ArgumentList.Add(arg);
        using var proc = System.Diagnostics.Process.Start(start)!;
        proc.WaitForExit();
        Assert.Equal(0, proc.ExitCode);
        try
        {
            var entry = engine.Apply(new(folder, "A", icon));
            engine.Undo(entry.Id);
            Assert.Empty(Directory.GetFileSystemEntries(outside));
        }
        finally { Directory.Delete(link); }
    }

    [Fact]
    public void GitPointerWithoutBacklinkCannotChangeAnotherRepository()
    {
        var git = Directory.CreateDirectory(Path.Combine(root, "other", ".git")).FullName;
        var admin = Directory.CreateDirectory(Path.Combine(git, "worktrees", "sample")).FullName;
        File.WriteAllText(Path.Combine(admin, "commondir"), "../..");
        File.WriteAllText(Path.Combine(folder, ".git"), $"gitdir: {admin}\n");
        var entry = engine.Apply(new(folder, "A", icon));
        Assert.False(Directory.Exists(Path.Combine(git, "info")));
        engine.Undo(entry.Id);
    }

    [Fact]
    public void GitExcludePreservesLinkedOrUnknownMetadata()
    {
        var info = Directory.CreateDirectory(Path.Combine(folder, ".git", "info")).FullName;
        string exclude = Path.Combine(info, "exclude");
        string other = Path.Combine(root, "external");
        File.WriteAllText(other, "original");
        Assert.True(CreateHardLinkW(exclude, other, 0));
        engine.Undo(engine.Apply(new(folder, "A", icon)).Id);
        Assert.Equal("original", File.ReadAllText(other));
        File.Delete(exclude);
        byte[] binary = [0xFF, 0xFE, 1, 0];
        File.WriteAllBytes(exclude, binary);
        engine.Undo(engine.Apply(new(folder, "A", icon)).Id);
        Assert.Equal(binary, File.ReadAllBytes(exclude));
    }

    [Fact]
    public async Task RecursiveBatchAndCancelledBatch()
    {
        var child = Directory.CreateDirectory(Path.Combine(folder, "test")).FullName;
        var list = engine.Plan([folder, child], true, TestContext.Current.CancellationToken);
        Assert.Equal(2, list.Count);
        Job[] jobs = [new(folder, "A", icon), new(Path.Combine(folder, "missing"), "B", icon), new(child, "C", icon)];
        var results = await engine.ApplyAsync(jobs, null, CancellationToken.None);
        Assert.Equal(2, results.Count(r => r.Error == null));
        Assert.NotNull(results[1].Error);
        Assert.Equal(results[0].Record!.Batch, results[2].Record!.Batch);
        foreach (var e in engine.History.List(TestContext.Current.CancellationToken)) engine.Undo(e.Id);
        using var src = new CancellationTokenSource();
        var stopped = await engine.ApplyAsync(jobs, new Cancel(src), src.Token);
        Assert.Single(stopped);
        engine.Undo(stopped[0].Record!.Id);
        Assert.Empty(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
    }
    private sealed class Cancel(CancellationTokenSource src) : IProgress<ProgressInfo>
    {
        public void Report(ProgressInfo info) => src.Cancel();
    }

    [Fact]
    public void InvalidPathsRejected()
    {
        foreach (string target in new[] { Path.GetPathRoot(root)!, @"\\server\share", @"..\bad", folder + ":stream", engine.History.Root, Environment.SystemDirectory })
            Assert.NotNull(engine.Plan([target], false, TestContext.Current.CancellationToken).Single().Error);
    }

    [Fact]
    public void WriteLockedIniIsLeftAlone()
    {
        string path = Path.Combine(folder, "desktop.ini");
        File.WriteAllText(path, "[.ShellClassInfo]\r\nIconResource=keep.ico,0");
        var before = File.ReadAllBytes(path);
        Assert.True(engine.Plan([folder], false, TestContext.Current.CancellationToken).Single().HasIcon);
        using (var blocker = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.NotNull(engine.Plan([folder], false, TestContext.Current.CancellationToken).Single().Error);
            Assert.Throws<System.ComponentModel.Win32Exception>(() => engine.Apply(new Job(folder, "A", icon)));
        }
        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(folder));
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool CreateHardLinkW(string link, string target, nint reserved);

    [Fact]
    public void HardLinkedMetadataIsRejected()
    {
        string path = Path.Combine(folder, "desktop.ini");
        string outside = Path.Combine(root, "other.ini");
        File.WriteAllText(outside, "[Other]\r\nIconFile=alone.ico");
        Assert.False(DesktopIni.HasIcon(File.ReadAllBytes(outside)));
        Assert.True(CreateHardLinkW(path, outside, 0));
        Assert.Throws<InvalidDataException>(() => engine.Apply(new Job(folder, "A", icon)));
        Assert.Equal("[Other]\r\nIconFile=alone.ico", File.ReadAllText(outside));
        Assert.Empty(engine.History.List(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void PortableMarkerSwitchesDefaultDataRoot()
    {
        var appDir = Directory.CreateDirectory(Path.Combine(root, "portable-app")).FullName;
        var localApp = Path.Combine(root, "local-app");
        Assert.False(Journal.IsPortableDirectory(appDir));
        Assert.Equal(Path.Combine(localApp, "Cromaleta"), Journal.ResolveDefaultRoot(appDir, localApp));
        File.WriteAllText(Path.Combine(appDir, Journal.PortableMarker), "");
        Assert.True(Journal.IsPortableDirectory(appDir));
        var resolved = Journal.ResolveDefaultRoot(appDir, localApp);
        Assert.Equal(Path.Combine(appDir, "data"), resolved);
        var portableJournal = new Journal(resolved);
        Assert.True(Directory.Exists(portableJournal.Root));
    }

    [Fact]
    public void JournalCacheTracksUpdatesAndTampering()
    {
        var e = engine.Apply(new(folder, "A", icon));
        Assert.Equal(Phase.Applied, engine.History.List(TestContext.Current.CancellationToken).Single().State);
        Assert.Equal(Phase.Applied, engine.History.List(TestContext.Current.CancellationToken).Single().State);
        string record = Path.Combine(engine.History.Root, $"{e.Id:N}.json");
        File.WriteAllBytes(record, JsonSerializer.SerializeToUtf8Bytes(e with { After = [0xFF, 0xFE, 65, 0] }));
        Assert.Empty(engine.History.List(TestContext.Current.CancellationToken));
        File.WriteAllBytes(record, JsonSerializer.SerializeToUtf8Bytes(e));
        Assert.Equal(Phase.Applied, engine.History.List(TestContext.Current.CancellationToken).Single().State);
        engine.Undo(e.Id);
        Assert.Equal(Phase.Restored, engine.History.List(TestContext.Current.CancellationToken).Single().State);
        File.Delete(record);
        Assert.Empty(engine.History.List(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void FramesAndCatalog() => Sta(() =>
    {
        Assert.True(Catalog.All.Count >= 60);
        var hashes = Catalog.All.Select(d => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(d.Validate(), 96))))).ToHashSet();
        Assert.Equal(Catalog.All.Count, hashes.Count);
        using var s = new MemoryStream(icon);
        var frames = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        Assert.Equal(Painter.Sizes.ToArray(), frames.Select(f => f.PixelWidth).Order().ToArray());
        return true;
    });

    [Theory]
    [InlineData("<script/>")]
    [InlineData("<path d='M1,1L2,2' onload='x'/>")]
    [InlineData("<image href='file:///x'/>")]
    [InlineData("<rect fill='url(http://example.invalid/x)'/>")]
    public void ActiveSvgRejected(string part)
    {
        var path = Path.Combine(root, "test.svg");
        File.WriteAllText(path, $"<svg>{part}</svg>");
        Assert.Throws<InvalidDataException>(() => SafeImage.Import(path));
    }
}

