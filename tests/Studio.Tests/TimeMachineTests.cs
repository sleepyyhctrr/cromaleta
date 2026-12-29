using System.IO;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

/// <summary>Folders through time, in a temporary directory.</summary>
public sealed class TimeMachineTests : IDisposable
{
    private static readonly Lazy<(byte[] Red, byte[] Blue)> Icons = new(() =>
    {
        (byte[], byte[]) made = default;
        var thread = new Thread(() => made = (Painter.Ico(Catalog.All[0]), Painter.Ico(Catalog.All[1])));
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        return made;
    });
    private readonly string root = Directory.CreateTempSubdirectory("cromaleta-time-").FullName;
    private readonly Engine folders;
    private readonly TimeMachine machine;

    public TimeMachineTests()
    {
        folders = new(new Journal(Path.Combine(root, "history")));
        machine = new(folders);
    }
    public void Dispose()
    {
        foreach (string f in Directory.EnumerateFileSystemEntries(root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(root, true);
    }

    private string Folder(string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;
    // The icon a folder shows, by its content: the name changes each time.
    private static string Look(string folder)
    {
        string ini = Path.Combine(folder, "desktop.ini");
        if (!File.Exists(ini)) return "as before";
        string icon = Assert.Single(Directory.GetFiles(folder, "cm-*.ico", new EnumerationOptions { AttributesToSkip = 0 }));
        Assert.Contains(Path.GetFileName(icon), File.ReadAllText(ini));
        return File.ReadAllBytes(icon).AsSpan().SequenceEqual(Icons.Value.Red) ? "red" : "blue";
    }
    private void Paint(string folder, bool red, Guid batch) => folders.Apply(new(folder, red ? "Red" : "Blue", red ? Icons.Value.Red : Icons.Value.Blue), batch);
    private async Task Go(DateTimeOffset to)
    {
        var arrival = await machine.Go(machine.Plan(to), token: TestContext.Current.CancellationToken);
        Assert.All(arrival.Folders, o => Assert.Null(o.Error));
        Assert.True(machine.Plan(to).Empty);
    }

    [Fact]
    public void WhatWasJustSavedIsNotReadAgainUntilSomebodyChangesIt()
    {
        var id = folders.Apply(new(Folder("a"), "Red", Icons.Value.Red)).Id;
        Entry kept;
        string file = Path.Combine(folders.History.Root, $"{id:N}.json");
        // Nobody can open it now, and nobody has listed it before, so the list can only come from what was saved.
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            kept = Assert.Single(folders.History.List(TestContext.Current.CancellationToken));
        Assert.Equal(id, kept.Id);
        // Both are the same record: another window reads it from the disk.
        var read = Assert.Single(new Journal(folders.History.Root).List(TestContext.Current.CancellationToken));
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(read), System.Text.Json.JsonSerializer.Serialize(kept));
        // The same length and other contents.
        string text = File.ReadAllText(file);
        File.WriteAllText(file, text.Replace("\"Red\"", "\"Rot\""));
        Assert.Equal("Rot", Assert.Single(folders.History.List(TestContext.Current.CancellationToken)).Style);
    }

    [Fact]
    public async Task EveryStopCanBeVisitedInAnyOrderAndTheOriginIsExact()
    {
        string a = Folder("a"), b = Folder("b"), c = Folder("c");
        File.WriteAllText(Path.Combine(c, "mine.txt"), "mine"); Directory.SetLastWriteTimeUtc(c, new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();
        Paint(a, true, first); Paint(b, true, first);
        Paint(a, false, second); Paint(c, false, second);
        (string, string, string) State() => (Look(a), Look(b), Look(c));
        var eras = machine.Eras();
        Assert.Equal([first, second], eras.Select(e => e.Batch));
        Assert.Equal([2, 2], eras.Select(e => e.Folders));
        Assert.Equal(["Red", "Blue"], eras.Select(e => e.Title));
        var states = new Dictionary<DateTimeOffset, (string, string, string)>
        {
            [TimeMachine.Origin] = ("as before", "as before", "as before"),
            [eras[0].Ended] = ("red", "red", "as before"),
            [eras[1].Ended] = ("blue", "red", "blue")
        };
        Assert.Equal(states[eras[1].Ended], State());
        // Nothing is written by looking.
        var trip = machine.Plan(TimeMachine.Origin);
        Assert.Equal(3, trip.Folders.Count);
        Assert.Equal(states[eras[1].Ended], State());
        // Backwards, forwards again and in no order at all.
        foreach (int i in new[] { 0, 2, 1, 0, 1, 2, 0 })
        {
            var to = states.Keys.ElementAt(i);
            await Go(to);
            Assert.Equal(states[to], State());
        }
        Assert.Equal("mine", File.ReadAllText(Path.Combine(c, "mine.txt")));
        Assert.Equal(["mine.txt"], Directory.GetFileSystemEntries(c).Select(Path.GetFileName));
        Assert.Equal(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), Directory.GetLastWriteTimeUtc(c));
        Assert.Equal(FileAttributes.Directory, File.GetAttributes(c));
        // The first stops still tell the same after all those trips.
        Assert.Equal([first, second], machine.Eras().Take(2).Select(e => e.Batch));
    }

    [Fact]
    public async Task TroubleInOneFolderDoesNotStopTheRest()
    {
        string a = Folder("a"), b = Folder("b");
        Paint(a, true, Guid.NewGuid());
        var then = machine.Eras()[^1].Ended;
        Paint(a, false, Guid.NewGuid()); Paint(b, false, Guid.NewGuid());
        await Go(then);
        Assert.Equal(("red", "as before"), (Look(a), Look(b)));
        // Somebody else changes one folder: it is left alone and the other goes.
        Paint(b, false, Guid.NewGuid());
        File.SetAttributes(Path.Combine(a, "desktop.ini"), FileAttributes.Normal);
        File.WriteAllText(Path.Combine(a, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=theirs.ico,0\r\n");
        var arrival = await machine.Go(machine.Plan(TimeMachine.Origin), token: TestContext.Current.CancellationToken);
        Assert.Equal([true, false], arrival.Folders.OrderBy(o => o.Folder).Select(o => o.Error != null));
        Assert.Contains("theirs.ico", File.ReadAllText(Path.Combine(a, "desktop.ini")));
        Assert.Equal("as before", Look(b));
    }

    [Fact]
    public void AFolderTakenBackByAnOlderVersionIsSaidToBeImpossible()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        var then = machine.Eras()[0].Ended;
        folders.Undo(folders.Current(TestContext.Current.CancellationToken)[0].Id);
        Assert.True(machine.Eras()[0].Undone);
        Assert.Equal(FolderMove.Repaint, Assert.Single(machine.Plan(then).Folders).Move);
        foreach (string icon in Directory.GetFiles(Path.Combine(root, "history", "icons"))) File.Delete(icon);
        Assert.Equal(FolderMove.IconLost, Assert.Single(machine.Plan(then).Folders).Move);
    }

    [Fact]
    public async Task PaintingAgainNeverCoversWhatSomebodyElsePut()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        var then = machine.Eras()[0].Ended;
        folders.Undo(folders.Current(TestContext.Current.CancellationToken)[0].Id);
        var planned = machine.Plan(then);
        Assert.Equal(FolderMove.Repaint, Assert.Single(planned.Folders).Move);
        const string theirs = "[.ShellClassInfo]\r\nIconResource=theirs.ico,0\r\n";
        File.WriteAllText(Path.Combine(a, "desktop.ini"), theirs);
        // Neither with a plan from before nor with a new one.
        Assert.NotNull(Assert.Single((await machine.Go(planned, token: TestContext.Current.CancellationToken)).Folders).Error);
        var step = Assert.Single(machine.Plan(then).Folders);
        Assert.Equal((FolderMove.Changed, false), (step.Move, step.Possible));
        Assert.NotNull(Assert.Single((await machine.Go(machine.Plan(then), token: TestContext.Current.CancellationToken)).Folders).Error);
        Assert.Equal(theirs, File.ReadAllText(Path.Combine(a, "desktop.ini")));
    }

    [Fact]
    public async Task PaintingAgainRequiresReviewForTheCurrentInternetFile()
    {
        string folder = Folder("internet");
        string ini = Path.Combine(folder, "desktop.ini");
        string zone = ini + ":Zone.Identifier";
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nInfoTip=First\r\n");
        File.WriteAllText(zone, "[ZoneTransfer]\r\nZoneId=3\r\n");
        var first = folders.Apply(new(folder, "Red", Icons.Value.Red, ReplaceUntrusted: true));
        var then = machine.Eras()[0].Ended;
        folders.Undo(first.Id);

        const string current = "[.ShellClassInfo]\r\nInfoTip=New\r\n";
        File.Delete(zone);
        File.WriteAllText(ini, current);
        var second = folders.Apply(new(folder, "Blue", Icons.Value.Blue));
        folders.Undo(second.Id);

        var plan = machine.Plan(then);
        const string mark = "[ZoneTransfer]\r\nZoneId=4\r\n";
        File.WriteAllText(zone, mark);
        foreach (var trip in new[] { plan, machine.Plan(then) })
        {
            var outcome = Assert.Single((await machine.Go(trip, token: TestContext.Current.CancellationToken)).Folders);
            Assert.Contains("review", outcome.Error!, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(current, File.ReadAllText(ini));
            Assert.Equal(mark, File.ReadAllText(zone));
            Assert.Empty(folders.Current(TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task PaintingAgainNeverLosesAnIconThatSomebodyChanged()
    {
        // The settings are the same. Only the picture they show is now of somebody else.
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        Directory.Move(Path.Combine(root, "history"), Path.Combine(root, "older")); // A design of another history.
        var fresh = new Engine(new Journal(Path.Combine(root, "history")));
        var time = new TimeMachine(fresh);
        var entry = fresh.Apply(new(a, "Blue", Icons.Value.Blue));
        var then = time.Eras()[0].Ended;
        fresh.Undo(entry.Id);
        string icon = Assert.Single(Directory.GetFiles(a, "cm-*.ico", new EnumerationOptions { AttributesToSkip = 0 }));
        var planned = time.Plan(then);
        Assert.Equal(FolderMove.Repaint, Assert.Single(planned.Folders).Move);
        File.SetAttributes(icon, FileAttributes.Normal); File.WriteAllBytes(icon, [1, 2, 3]);
        Assert.NotNull(Assert.Single((await time.Go(planned, token: TestContext.Current.CancellationToken)).Folders).Error);
        Assert.Equal(FolderMove.Changed, Assert.Single(time.Plan(then).Folders).Move);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(icon));
    }

    // The history is on disk: its records can be written as another version or another clock would have.
    private void Rewrite(Guid id, Func<Entry, Entry> change) => folders.History.Save(change(folders.History.Load(id)));

    [Fact]
    public async Task AClockSetBackDoesNotMixTheOrder()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        Rewrite(folders.Current(TestContext.Current.CancellationToken)[0].Id, e => e with { Time = DateTimeOffset.UtcNow.AddDays(30) });
        Paint(a, false, Guid.NewGuid());
        Assert.Equal(["Red", "Blue"], machine.Eras().Select(e => e.Title));
        await Go(machine.Eras()[0].Ended);
        Assert.Equal("red", Look(a));
        await Go(TimeMachine.Origin);
        Assert.Equal("as before", Look(a));
    }

    [Fact]
    public void WhatOlderVersionsTookBackIsStillSeenInItsMoment()
    {
        string a = Folder("a"), b = Folder("b");
        Paint(a, true, Guid.NewGuid());
        var id = folders.Current(TestContext.Current.CancellationToken)[0].Id;
        folders.Undo(id);
        // They kept no date for it, and the first ones no dates at all.
        foreach (var old in new Func<Entry, Entry>[] { e => e with { Undone = null }, e => e with { Undone = null, ModifiedBefore = 0, ModifiedAfter = 0 } })
        {
            Rewrite(id, old);
            var era = Assert.Single(machine.Eras());
            Assert.True(era.Undone);
            Assert.Equal(id, Assert.Single(machine.FoldersAt(era.Ended)).Entry?.Id);
            Assert.Null(Assert.Single(machine.FoldersAt(TimeMachine.Now)).Entry);
        }
        Paint(b, true, Guid.NewGuid());
        Assert.Null(machine.FoldersAt(machine.Eras()[1].Ended).Single(f => f.Folder == a).Entry);
        // A short identity cannot be found any more, and that is said before going.
        Rewrite(folders.Current(TestContext.Current.CancellationToken)[0].Id, e => e with { Identity = "SHORT-ID" });
        Assert.Equal(FolderMove.NotFound, Assert.Single(machine.Plan(TimeMachine.Origin).Folders).Move);
    }

    private Entry Last(string folder) => folders.Changes(folder)[0];
    private string RecordOf(Guid id) => Path.Combine(root, "history", $"{id:N}.json");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AChangeCutShortBeforeItWasWrittenIsNotBlamedOnAnotherProgram(bool painted)
    {
        string a = Folder("a");
        if (painted) Paint(a, true, Guid.NewGuid());
        var before = painted ? File.ReadAllBytes(Path.Combine(a, "desktop.ini")) : null;
        // The power went after the record and before the folder.
        var id = Guid.NewGuid();
        var top = painted ? Last(a) : null;
        string identity;
        using (var lease = FolderLease.Open(a, folders.History.Root)) identity = lease.Identity;
        folders.History.Save(new(id, Guid.NewGuid(), folders.History.NextTime(), a, identity, File.GetAttributes(a), painted ? File.GetAttributes(Path.Combine(a, "desktop.ini")) : 0,
            before, DesktopIni.WithIcon(before, $"cm-{id:N}.ico", extraLine: false), Journal.Hash(Icons.Value.Blue), "Blue",
            PriorIcon: top?.IconName, PriorHash: top == null ? null : folders.History.Archive(Icons.Value.Red), ModifiedBefore: 1));
        Assert.Equal(FolderMove.Undo, Assert.Single(machine.Plan(TimeMachine.Origin).Folders).Move);
        await Go(TimeMachine.Origin);
        Assert.Equal("as before", Look(a));
        Assert.Empty(Directory.GetFileSystemEntries(a));
    }

    [Fact]
    public async Task ACutShortChangeStillRespectsWhatSomebodyElsePut()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        Rewrite(Last(a).Id, e => e with { State = Phase.Pending });
        string ini = Path.Combine(a, "desktop.ini");
        File.SetAttributes(ini, FileAttributes.Normal);
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=theirs.ico,0\r\n");
        var trip = machine.Plan(TimeMachine.Origin);
        Assert.Equal(FolderMove.Changed, Assert.Single(trip.Folders).Move);
        await machine.Go(trip, token: TestContext.Current.CancellationToken);
        Assert.Contains("theirs.ico", File.ReadAllText(ini));
    }

    [Fact]
    public void TwoFoldersThatHadTheSamePathAreToldApart()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        Directory.Move(a, Path.Combine(root, "moved"));
        Paint(Folder("a"), false, Guid.NewGuid());
        var steps = machine.Plan(TimeMachine.Origin).Folders;
        Assert.Equal(2, steps.Count);
        Assert.Equal(machine.FoldersAt(TimeMachine.Now).Select(l => l.Identity).Order(), steps.Select(s => s.Identity).Order());
        Assert.Equal(2, steps.Select(s => s.Identity).Distinct().Count());
        Assert.Single(steps.Select(s => s.Folder).Distinct());
    }

    [Fact]
    public void AnImpossibleDateDoesNotStopLaterChanges()
    {
        string a = Folder("a"), b = Folder("b");
        Paint(a, true, Guid.NewGuid());
        Rewrite(Last(a).Id, e => e with { Time = DateTimeOffset.MaxValue });
        Paint(b, true, Guid.NewGuid());
        folders.Undo(Last(b).Id);
        Assert.Equal(("red", "as before"), (Look(a), Look(b)));
    }

    [Fact]
    public async Task ABackupRepairsADamagedRecordAndKeepsIt()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        using var zip = new MemoryStream();
        folders.History.Export(zip);
        string record = RecordOf(Last(a).Id);
        byte[] half = File.ReadAllBytes(record)[..40];
        File.WriteAllBytes(record, half);
        Assert.Empty(folders.History.List(TestContext.Current.CancellationToken));
        zip.Position = 0;
        var (added, skipped, _) = folders.History.Import(zip);
        Assert.Equal((1, 0), (added, skipped));
        Assert.Equal(half, File.ReadAllBytes(record + ".damaged"));
        await Go(TimeMachine.Origin);
        Assert.Equal("as before", Look(a));
        // One that can be read is never replaced.
        zip.Position = 0;
        Assert.Equal(0, folders.History.Import(zip).Added);
    }

    [Fact]
    public void ADamagedRecordIsNotedOnceAndTheLogHasALimit()
    {
        string log = Path.Combine(root, "history", "errors.log");
        File.WriteAllBytes(RecordOf(Guid.NewGuid()), new byte[300]);
        for (int i = 0; i < 5; i++) Assert.Empty(folders.History.List(TestContext.Current.CancellationToken));
        Assert.Single(File.ReadAllLines(log));
        File.WriteAllBytes(log, new byte[Journal.LogLimit + 1]);
        folders.History.Log(new IOException());
        Assert.True(new FileInfo(log).Length < 200);
        Assert.Equal(Journal.LogLimit + 1, new FileInfo(Path.Combine(root, "history", "errors.old.log")).Length);
    }

    [Fact]
    public async Task ARecordBeingReadByAnotherWindowIsWaitedFor()
    {
        string a = Folder("a");
        Paint(a, true, Guid.NewGuid());
        var id = Last(a).Id;
        var reader = new FileStream(RecordOf(id), FileMode.Open, FileAccess.Read, FileShare.Read);
        var undo = Task.Run(() => folders.Undo(id), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        await reader.DisposeAsync();
        await undo;
        Assert.Equal("as before", Look(a));
    }

    [Fact]
    public void AFileThatCannotBeFinishedLeavesNothingBehind()
    {
        string file = Path.Combine(root, "half.ico");
        Assert.Throws<IOException>(() => Journal.WriteNew(file, stream => { stream.Write([1, 2, 3]); throw new IOException("disk full"); }));
        Assert.False(File.Exists(file));
        // What was already there is not ours to remove.
        File.WriteAllText(file, "mine");
        Assert.Throws<IOException>(() => Journal.WriteNew(file, [1]));
        Assert.Throws<IOException>(() => Journal.Atomic(file, [1], false));
        Assert.Equal("mine", File.ReadAllText(file));
        Assert.Equal([file], Directory.GetFiles(root));
    }
}
