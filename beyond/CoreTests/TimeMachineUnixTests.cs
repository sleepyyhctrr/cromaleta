using Studio.Art;
using Studio.Core;
using Studio.Core.Unix;

namespace Studio.CoreTests;

public sealed class TimeMachineUnixTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-time-unix-").FullName;
    readonly Journal journal;
    readonly Engine folders;
    readonly TimeMachine machine;
    static readonly byte[] FirstIco = Painter.Ico(Catalog.All[0]);
    static readonly byte[] SecondIco = Painter.Ico(Catalog.All[1]);
    static readonly byte[] FirstPng = UnixEngine.Pictures(FirstIco)[256];
    static readonly byte[] SecondPng = UnixEngine.Pictures(SecondIco)[256];

    public TimeMachineUnixTests()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix time machine");
        journal = new Journal(Path.Combine(root, "history"));
        folders = new Engine(journal);
        machine = new TimeMachine(folders);
    }

    public void Dispose()
    {
        try { Directory.Delete(root, true); } catch (DirectoryNotFoundException) { }
    }

    string Folder(string name = "folder") => Directory.CreateDirectory(Path.Combine(root, "work", name)).FullName;

    static string Snapshot(string folder)
    {
        if (OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        var lines = new List<string>();
        foreach (var f in Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal))
            lines.Add($"{Path.GetFileName(f)} {File.GetUnixFileMode(f)} {Convert.ToHexString(File.ReadAllBytes(f))}");
        return string.Join("\n", lines) + "\n" + Directory.GetLastWriteTimeUtc(folder).Ticks + " " + File.GetUnixFileMode(folder);
    }

    static string Look(string folder)
    {
        if (!OperatingSystem.IsLinux()) return Directory.GetFileSystemEntries(folder).Length == 0 ? "clean" : "styled";
        var dirFile = Path.Combine(folder, ".directory");
        if (!File.Exists(dirFile)) return "clean";
        var pngs = Directory.GetFiles(folder, ".cm-*.png");
        if (pngs.Length == 0) return "other";
        var png = Assert.Single(pngs);
        Assert.Contains(Path.GetFileName(png), File.ReadAllText(dirFile));
        var bytes = File.ReadAllBytes(png);
        if (bytes.AsSpan().SequenceEqual(FirstPng)) return "first";
        if (bytes.AsSpan().SequenceEqual(SecondPng)) return "second";
        return "other";
    }

    async Task Go(DateTimeOffset to)
    {
        var arrival = await machine.Go(machine.Plan(to), token: TestContext.Current.CancellationToken);
        Assert.All(arrival.Folders, o => Assert.Null(o.Error));
        Assert.True(machine.Plan(to).Empty);
    }

    [Fact]
    public async Task ApplyTwoDesignsTravelBackUndoTripAndRestoreOrigin()
    {
        var folder = Folder("album");
        File.WriteAllText(Path.Combine(folder, "notes.txt"), "keep me");
        var originalDate = new DateTime(2020, 5, 4, 3, 2, 1, DateTimeKind.Utc);
        Directory.SetLastWriteTimeUtc(folder, originalDate);
        var clean = Snapshot(folder);

        Guid batch1 = Guid.NewGuid(), batch2 = Guid.NewGuid();
        var e1 = folders.Apply(new Job(folder, "First", FirstIco), batch1);
        var era1 = machine.Eras().Single(e => e.Batch == batch1).Ended;
        Assert.Equal("first", Look(folder));
        Assert.Equal(FirstIco, machine.IconOf(e1));

        var e2 = folders.Apply(new Job(folder, "Second", SecondIco), batch2);
        var era2 = machine.Eras().Single(e => e.Batch == batch2).Ended;
        Assert.Equal("second", Look(folder));
        Assert.Equal(SecondIco, machine.IconOf(e2));

        // Travel back to the first design.
        var backTrip = machine.Plan(era1);
        Assert.Equal(FolderMove.Undo, Assert.Single(backTrip.Folders).Move);
        await Go(era1);
        Assert.Equal("first", Look(folder));

        // Undo the trip (go forward to the second design again).
        var forwardTrip = machine.Plan(era2);
        Assert.Equal(FolderMove.Repaint, Assert.Single(forwardTrip.Folders).Move);
        await Go(era2);
        Assert.Equal("second", Look(folder));

        // Travel all the way back to origin and verify exact restoration.
        await Go(TimeMachine.Origin);
        Assert.Equal(clean, Snapshot(folder));

        // From clean origin, repainting the first design still works.
        var fromOrigin = machine.Plan(era1);
        Assert.Equal(FolderMove.Repaint, Assert.Single(fromOrigin.Folders).Move);
        await Go(era1);
        Assert.Equal("first", Look(folder));
    }

    [Fact]
    public async Task ExternalChangeToDirectoryBlocksTripWithoutWriting()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var a = Folder("a");
        var b = Folder("b");
        Guid batch1 = Guid.NewGuid(), batch2 = Guid.NewGuid();
        folders.Apply(new Job(a, "First", FirstIco), batch1);
        folders.Apply(new Job(b, "First", FirstIco), batch1);
        var era1 = machine.Eras().Single(e => e.Batch == batch1).Ended;
        folders.Apply(new Job(a, "Second", SecondIco), batch2);
        folders.Apply(new Job(b, "Second", SecondIco), batch2);

        // Another program edits folder a's .directory.
        var dirA = Path.Combine(a, ".directory");
        const string external = "[Desktop Entry]\nIcon=folder-green\nComment=external\n";
        File.WriteAllText(dirA, external);
        var snapshotA = Snapshot(a);

        var plan = machine.Plan(era1);
        var stepA = plan.Folders.Single(s => Path.GetFileName(s.Folder) == "a");
        var stepB = plan.Folders.Single(s => Path.GetFileName(s.Folder) == "b");
        Assert.Equal((FolderMove.Changed, false), (stepA.Move, stepA.Possible));
        Assert.Equal((FolderMove.Undo, true), (stepB.Move, stepB.Possible));

        var arrival = await machine.Go(plan, token: TestContext.Current.CancellationToken);
        var outA = arrival.Folders.Single(o => Path.GetFileName(o.Folder) == "a");
        var outB = arrival.Folders.Single(o => Path.GetFileName(o.Folder) == "b");
        Assert.NotNull(outA.Error);
        Assert.Null(outB.Error);
        // Nothing was written to folder a; folder b moved cleanly.
        Assert.Equal(snapshotA, Snapshot(a));
        Assert.Equal(external, File.ReadAllText(dirA));
        Assert.Equal("first", Look(b));
    }

    [Fact]
    public async Task ExternalChangeToIconFileBlocksBothPlannedAndFreshTrips()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var folder = Folder("tampered-icon");
        folders.Apply(new Job(folder, "First", FirstIco), Guid.NewGuid());
        var era1 = machine.Eras()[0].Ended;
        folders.Apply(new Job(folder, "Second", SecondIco), Guid.NewGuid());
        var era2 = machine.Eras()[1].Ended;
        await Go(era1);

        // Plan a repaint to era2 before any tampering.
        var planned = machine.Plan(era2);
        Assert.Equal(FolderMove.Repaint, Assert.Single(planned.Folders).Move);

        // Another program alters the PNG icon directly while leaving .directory intact.
        var iconFile = Assert.Single(Directory.GetFiles(folder, ".cm-*.png"));
        File.WriteAllBytes(iconFile, [9, 8, 7, 6]);
        var before = Snapshot(folder);

        // Neither the pre-planned trip nor a fresh plan writes anything.
        Assert.NotNull(Assert.Single((await machine.Go(planned, token: TestContext.Current.CancellationToken)).Folders).Error);
        Assert.Equal(before, Snapshot(folder));

        var fresh = machine.Plan(era2);
        Assert.Equal(FolderMove.Changed, Assert.Single(fresh.Folders).Move);
        Assert.NotNull(Assert.Single((await machine.Go(fresh, token: TestContext.Current.CancellationToken)).Folders).Error);
        Assert.Equal(before, Snapshot(folder));
        Assert.Equal(new byte[] { 9, 8, 7, 6 }, File.ReadAllBytes(iconFile));
    }

    [Fact]
    public async Task ExternalDirectoryAfterUndoBlocksRepaintWithoutWriting()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var folder = Folder("clean-then-foreign");
        var entry = folders.Apply(new Job(folder, "First", FirstIco), Guid.NewGuid());
        var era1 = machine.Eras()[0].Ended;
        folders.Undo(entry.Id);

        var planned = machine.Plan(era1);
        Assert.Equal(FolderMove.Repaint, Assert.Single(planned.Folders).Move);

        // Another program adds its own .directory to the clean folder.
        var foreign = Path.Combine(folder, ".directory");
        const string theirs = "[Desktop Entry]\nIcon=folder-violet\n";
        File.WriteAllText(foreign, theirs);
        var before = Snapshot(folder);

        Assert.NotNull(Assert.Single((await machine.Go(planned, token: TestContext.Current.CancellationToken)).Folders).Error);
        Assert.Equal(before, Snapshot(folder));

        var fresh = machine.Plan(era1);
        Assert.Equal(FolderMove.Changed, Assert.Single(fresh.Folders).Move);
        Assert.Equal(before, Snapshot(folder));
    }

    [Fact]
    public async Task ResetAndRenamedFolderWorkThroughTimeMachine()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var folder = Folder("before-rename");
        var applied = folders.Apply(new Job(folder, "First", FirstIco), Guid.NewGuid());
        var eraApplied = machine.Eras()[^1].Ended;
        var reset = folders.Reset(folder);
        var eraReset = machine.Eras()[^1].Ended;
        Assert.Null(machine.IconOf(reset));
        Assert.Equal("clean", Look(folder));

        if (applied.Identity.StartsWith("u1-", StringComparison.Ordinal))
        {
            var renamed = Path.Combine(root, "work", "after-rename");
            Directory.Move(folder, renamed);
            folder = renamed;
        }

        await Go(eraApplied);
        Assert.Equal("first", Look(folder));
        await Go(eraReset);
        Assert.Equal("clean", Look(folder));
    }

    [Fact]
    public void DirectoryPermissionsAndExtendedAttributesSurviveApplyAndUndo()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Linux extended attributes");
        var folder = Folder();
        var file = Path.Combine(folder, ".directory");
        File.WriteAllText(file, "[Desktop Entry]\nComment=mine\n");
        using (var handle = File.OpenHandle(file))
        {
            Native.SetMode(handle, 0x1A0);
            Native.SetAttribute(handle, "user.audit_fixture", [0, 42, 255]);
        }

        var applied = folders.Apply(new(folder, "First", FirstIco));
        void Check()
        {
            using var handle = File.OpenHandle(file);
            Assert.Equal(new byte[] { 0, 42, 255 }, Native.GetAttribute(handle, "user.audit_fixture", 64));
            Assert.Equal(0x1A0, Native.Inspect(handle).Permissions);
        }
        Check();

        using (var handle = File.OpenHandle(file)) Native.SetAttribute(handle, "user.audit_fixture", [1]);
        var changed = Snapshot(folder);
        Assert.Throws<IOException>(() => folders.Undo(applied.Id));
        Assert.Equal(changed, Snapshot(folder));
        using (var handle = File.OpenHandle(file))
        {
            Assert.Equal(new byte[] { 1 }, Native.GetAttribute(handle, "user.audit_fixture", 64));
            Native.SetAttribute(handle, "user.audit_fixture", [0, 42, 255]);
        }

        folders.Undo(applied.Id);
        Check();
        Assert.Equal("[Desktop Entry]\nComment=mine\n", File.ReadAllText(file));
    }

    [Fact]
    public void UnrepresentablePermissionsRefuseApply()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Linux file modes");
        var folder = Folder();
        var file = Path.Combine(folder, ".directory");
        File.WriteAllText(file, "[Desktop Entry]\nComment=mine\n");
        using (var handle = File.OpenHandle(file)) Native.SetMode(handle, 0x9A4);
        var before = Snapshot(folder);
        Assert.NotNull(Assert.Single(folders.Plan([folder], false, TestContext.Current.CancellationToken)).Error);
        Assert.Throws<InvalidDataException>(() => folders.Apply(new(folder, "First", FirstIco)));
        Assert.Empty(journal.List(TestContext.Current.CancellationToken));
        Assert.Equal(before, Snapshot(folder));
    }

    static byte[] FullDirectory()
    {
        const string prefix = "[Desktop Entry]\n#";
        return System.Text.Encoding.UTF8.GetBytes(prefix + new string('a', DirectoryEntry.Limit - prefix.Length));
    }

    [Fact]
    public void OversizedDirectoryResultIsRejectedBeforeWriting()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var folder = Folder();
        File.WriteAllBytes(Path.Combine(folder, ".directory"), FullDirectory());
        var before = Snapshot(folder);

        Assert.NotNull(Assert.Single(folders.Plan([folder], false, TestContext.Current.CancellationToken)).Error);
        Assert.Throws<InvalidDataException>(() => folders.Apply(new(folder, "First", FirstIco)));
        Assert.Empty(journal.List(TestContext.Current.CancellationToken));
        Assert.Equal(before, Snapshot(folder));
    }

    [Fact]
    public async Task UndoRecoversOversizedDirectoryWrittenByAnEarlierVersion()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), ".directory");
        var folder = Folder();
        var original = FullDirectory();
        var applied = folders.Apply(new(folder, "First", FirstIco));
        var png = Assert.Single(Directory.GetFiles(folder, ".cm-*.png"));
        var file = Path.Combine(folder, ".directory");
        var legacy = System.Text.Encoding.UTF8.GetBytes($"[Desktop Entry]\nIcon=./{Path.GetFileName(png)}\n#" +
            new string('a', DirectoryEntry.Limit - "[Desktop Entry]\n#".Length));
        File.WriteAllBytes(file, legacy);
        var slots = applied.Unix!.Slots.Select(s => s.Name == DirectoryEntry.Name
            ? s with { Before = original, BeforeHash = Journal.Hash(original), AfterHash = Journal.Hash(legacy), Mode = 0x1A4, FileMetadata = null }
            : s with { Mode = 0 }).ToArray();
        journal.Save(applied with { Unix = new(slots) });

        await Go(TimeMachine.Origin);
        Assert.Equal(original, File.ReadAllBytes(file));
        Assert.False(File.Exists(png));
    }

    [Fact]
    public void BackupSkipsEachMalformedUnixRecordAndContinues()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Linux journal slots");
        Entry Paint(string name) => folders.Apply(new(Folder(name), "First", FirstIco));
        var wrongPhase = Paint("phase") with { State = (Phase)99 };
        var withoutName = Paint("name");
        var wrongIcon = Paint("icon");
        var wrongIdentity = Paint("identity") with { Identity = "not-a-folder-identity" };
        var wrongPrior = Paint("prior");
        var valid = Paint("valid");

        static Entry Edit(Entry entry, Func<UnixSlot, UnixSlot> edit) => entry with
        {
            Unix = new(entry.Unix!.Slots.Select(s => s.Name == DirectoryEntry.Name ? s : edit(s)).ToArray())
        };
        withoutName = Edit(withoutName, s => s with { Name = null! });
        wrongIcon = Edit(wrongIcon, s => s with { Name = $".cm-{Guid.NewGuid():N}.png" });
        wrongPrior = Edit(wrongPrior, s => s with { AfterHash = null, BeforeHash = s.AfterHash });

        using var buffer = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            foreach (var record in new[] { wrongPhase, withoutName, wrongIcon, wrongIdentity, wrongPrior, valid })
            {
                using var output = zip.CreateEntry($"{record.Id:N}.json").Open();
                System.Text.Json.JsonSerializer.Serialize(output, record);
            }
        }
        buffer.Position = 0;
        var restored = new Journal(Path.Combine(root, "import"));
        Assert.Equal((1, 5, null), restored.Import(buffer));
        Assert.Equal(valid.Id, Assert.Single(restored.List(TestContext.Current.CancellationToken)).Id);
        new Engine(restored).Undo(valid.Id);
        Assert.Empty(Directory.GetFileSystemEntries(valid.Folder));
    }

    [Fact]
    public void RepairedThunarMetadataCanBeUndoneAfterMoving()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "GVfs metadata");
        var folder = Folder();
        var moved = Path.Combine(Path.GetDirectoryName(folder)!, "moved");
        var metadata = new Dictionary<(string Path, string Name), string>();
        bool refreshing = false, holdsJournal = false;
        int repairs = 0;
        var engine = new UnixEngine(journal)
        {
            MetadataSupported = _ => true,
            ReadMetadata = (path, name) => metadata.GetValueOrDefault((path, name)),
            SetMetadata = (path, value, name) =>
            {
                if (refreshing)
                {
                    repairs++;
                    try { using var other = journal.Lock(); }
                    catch (IOException) { holdsJournal = true; }
                }
                if (value == null) metadata.Remove((path, name));
                else metadata[(path, name)] = value;
            }
        };
        metadata[(folder, UnixEngine.ThunarIcon)] = "icon-before";
        var entry = engine.Apply(new(folder, "First", FirstIco), null);
        Assert.SkipUnless(entry.Identity.StartsWith("u1-", StringComparison.Ordinal), "requires an inode identity that survives moving");
        Directory.Move(folder, moved);

        refreshing = true;
        var repaired = Assert.Single(Directory.GetFiles(moved, ".cm-*.png"));
        var png = File.ReadAllBytes(repaired);
        File.WriteAllBytes(repaired, [1]);
        engine.RefreshMetadata();
        Assert.Equal(0, repairs);
        File.WriteAllBytes(repaired, png);
        engine.RefreshMetadata();
        refreshing = false;
        Assert.Equal(repaired, metadata[(moved, UnixEngine.ThunarIcon)]);

        metadata[(moved, UnixEngine.ThunarIcon)] = repaired + ".foreign";
        Assert.Throws<IOException>(() => engine.Undo(entry.Id));
        Assert.Equal(repaired + ".foreign", metadata[(moved, UnixEngine.ThunarIcon)]);
        metadata[(moved, UnixEngine.ThunarIcon)] = repaired;
        engine.Undo(entry.Id);
        Assert.Equal("icon-before", metadata[(moved, UnixEngine.ThunarIcon)]);
        Assert.False(metadata.ContainsKey((moved, GvfsMetadata.Icon)));
        Assert.Empty(Directory.GetFileSystemEntries(moved));
        refreshing = true;
        engine.RefreshMetadata();
        Assert.True(holdsJournal);
        Assert.Equal(2, repairs);
        Assert.Equal("icon-before", metadata[(moved, UnixEngine.ThunarIcon)]);
    }

    [Fact]
    public void MissingArchivedIconIsReportedAsIconLost()
    {
        var folder = Folder("lost-icon");
        var entry = folders.Apply(new Job(folder, "First", FirstIco), Guid.NewGuid());
        var era1 = machine.Eras()[0].Ended;
        folders.Undo(entry.Id);

        foreach (var file in Directory.GetFiles(Path.Combine(journal.Root, "icons")))
            File.Delete(file);

        Assert.Null(machine.IconOf(entry));
        Assert.Equal(FolderMove.IconLost, Assert.Single(machine.Plan(era1).Folders).Move);
    }
}
