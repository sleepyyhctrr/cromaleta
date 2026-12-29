using System.IO;
using System.IO.Compression;
using System.Text;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

// What the user is promised: the icon shows, the folder stays as it was, and every change can be taken back.
[Collection("Shell")]
public sealed class TrustTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Cromaleta-test-");
    private readonly Engine engine;
    private readonly string folder, ini;
    private static readonly Lazy<byte[][]> Icons = new(() => EngineTests.Sta(() => Catalog.All.Take(3).Select(Painter.Ico).ToArray()));
    private static byte[] Icon => Icons.Value[0];
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public TrustTests()
    {
        folder = root.CreateSubdirectory("Carpeta").FullName;
        ini = Path.Combine(folder, "desktop.ini");
        engine = new Engine(new Journal(Path.Combine(root.FullName, "journal")));
    }
    public void Dispose()
    {
        foreach (var d in root.EnumerateDirectories("*", SearchOption.AllDirectories)) d.Attributes = FileAttributes.Directory;
        root.Delete(true);
    }

    private const string Mark = "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://example.invalid/a.zip\r\n";
    private static string Text(string path) => Encoding.Unicode.GetString(File.ReadAllBytes(path).AsSpan(2));

    [Fact]
    public void InternetMarkIsReviewedRemovedAndRestored() => EngineTests.Sta(() =>
    {
        var before = "[.ShellClassInfo]\r\nIconResource=\\\\server\\share\\x.dll,3\r\nLocalizedResourceName=@evil.dll,-1\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        File.WriteAllText(ini + ":Zone.Identifier", Mark);
        var original = Painter.Png(ShellIcon.Read(folder));
        Assert.True(engine.Plan([folder], false, Token).Single().FromInternet);
        // It must never report success for an icon that Windows is going to ignore.
        Assert.Throws<IOException>(() => engine.Apply(new(folder, "A", Icon)));
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Empty(engine.History.List(Token));

        var e = engine.Apply(new(folder, "A", Icon, ReplaceUntrusted: true));
        Assert.False(File.Exists(ini + ":Zone.Identifier"));
        Assert.Equal($"[.ShellClassInfo]\r\nIconResource={e.IconName},0\r\n", Text(ini));
        Assert.False(engine.Plan([folder], false, Token).Single().FromInternet);
        Assert.False(Painter.Png(ShellIcon.Read(folder)).SequenceEqual(original));

        engine.Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(Mark, File.ReadAllText(ini + ":Zone.Identifier"));
        Assert.Single(Directory.GetFiles(folder));
        return true;
    });

    [Fact]
    public void ResetPreservesInternetMarkWhenOtherSettingsStay() => EngineTests.Sta(() =>
    {
        var before = "[.ShellClassInfo]\r\nIconResource=\\\\server\\share\\x.dll,3\r\nLocalizedResourceName=@evil.dll,-1\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        File.WriteAllText(ini + ":Zone.Identifier", Mark);

        var e = engine.Reset(folder);
        string after = Text(ini);
        Assert.DoesNotContain("IconResource", after);
        Assert.Contains("LocalizedResourceName=@evil.dll,-1", after);
        Assert.Equal(Mark, File.ReadAllText(ini + ":Zone.Identifier"));

        engine.Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(Mark, File.ReadAllText(ini + ":Zone.Identifier"));
        return true;
    });

    [Fact]
    public void ResetThatRemovesTheFileGivesTheInternetMarkBack()
    {
        var before = "[.ShellClassInfo]\r\nIconResource=x.dll,3\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        File.WriteAllText(ini + ":Zone.Identifier", Mark);
        var e = engine.Reset(folder);
        Assert.False(File.Exists(ini));
        engine.Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(Mark, File.ReadAllText(ini + ":Zone.Identifier"));
        Assert.Single(Directory.GetFiles(folder));
    }

    // A disk that fills up leaves half a file behind.
    private Engine FailingAt(int write)
    {
        int count = 0;
        return new Engine(engine.History)
        {
            WriteFile = (path, data) =>
            {
                if (++count != write) { Journal.WriteNew(path, data); return; }
                Journal.WriteNew(path, data[..(data.Length / 2)]);
                throw new IOException("Disk full");
            }
        };
    }
    private string[] State() => [.. Directory.GetFiles(folder).Order().Select(f => $"{Path.GetFileName(f)} {File.GetAttributes(f)} {Journal.Hash(File.ReadAllBytes(f))}"),
        File.GetAttributes(folder).ToString(), Directory.GetLastWriteTimeUtc(folder).Ticks.ToString(),
        File.Exists(ini + ":Zone.Identifier") ? File.ReadAllText(ini + ":Zone.Identifier") : ""];

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void FailureWhileApplyingLeavesTheFolderAsItWas(int write, bool styled)
    {
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=other.ico,0\r\nInfoTip=Nota\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", Mark);
        if (styled) engine.Apply(new(folder, "A", Icons.Value[0], ReplaceUntrusted: true));
        var before = State();
        Assert.Equal("Disk full", Assert.Throws<IOException>(() => FailingAt(write).Apply(new(folder, "B", Icons.Value[1], ReplaceUntrusted: true))).Message);
        Assert.Equal(before, State());
        Assert.Equal(Phase.Restored, engine.History.List(Token)[0].State);
    }

    [Fact]
    public void FailureWhileResettingLeavesTheFolderAsItWas()
    {
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=other.ico,0\r\nInfoTip=Nota\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", Mark);
        var before = State();
        Assert.Throws<IOException>(() => FailingAt(1).Reset(folder));
        Assert.Equal(before, State());
        Assert.Equal(Phase.Restored, Assert.Single(engine.History.List(Token)).State);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void InterruptedUndoCanBeFinished(int write)
    {
        engine.Apply(new(folder, "A", Icons.Value[0]));
        var before = State();
        var b = engine.Apply(new(folder, "B", Icons.Value[1]));
        Assert.Throws<IOException>(() => FailingAt(write).Undo(b.Id));
        Assert.Equal(b.After, File.ReadAllBytes(ini));
        Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        Assert.Equal(Phase.Restoring, engine.History.List(Token)[0].State);
        engine.Undo(b.Id);
        Assert.Equal(before, State());
    }

    [Fact]
    public void FolderCannotBeExchangedDuringAChange()
    {
        using (FolderLease.Open(folder, engine.History.Root))
        {
            Assert.Throws<IOException>(() => Directory.Move(folder, folder + " 2"));
            Assert.Throws<IOException>(() => Directory.Delete(folder));
            // Another reader, such as the window itself, is not in the way.
            using var other = FolderLease.Open(folder, engine.History.Root);
            File.WriteAllText(Path.Combine(folder, "a.txt"), "a");
        }
        Directory.Move(folder, folder + " 2");
    }

    [Fact]
    public void AnotherProgramsLongValueIsNeverCut()
    {
        var before = Encoding.UTF8.GetBytes("[.ShellClassInfo]\r\nIconResource=x.ico,0\r\nInfoTip=uno\u2028dos\r\n");
        File.WriteAllBytes(ini, before);
        Assert.NotNull(engine.Plan([folder], false, Token).Single().Error);
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "A", Icon)));
        Assert.Throws<InvalidDataException>(() => engine.Reset(folder));
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Empty(engine.History.List(Token));
    }

    [Fact]
    public void EarlierVersionsAcceptAFirstDesignAndRefuseWhatTheyCannotUndo()
    {
        File.WriteAllText(ini, "[ViewState]\r\nMode=4\r\n");
        var a = engine.Apply(new(folder, "A", Icons.Value[0]));
        // The exact bytes 1.2.0 recomputes to validate a record.
        Assert.Equal($"[ViewState]\r\nMode=4\r\n\r\n[.ShellClassInfo]\r\nIconResource={a.IconName},0\r\n", Encoding.Unicode.GetString(a.After.AsSpan(2)));
        var b = engine.Apply(new(folder, "B", Icons.Value[1]));
        Assert.Equal(a.After.Length, b.After.Length);
        Assert.False(b.After.AsSpan().SequenceEqual(DesktopIni.WithIcon(b.Before, b.IconName, 0, true)));
        Assert.Equal(2, new Journal(engine.History.Root).List(Token).Count);
    }

    [Fact]
    public void LocalZoneIsNotAWarning()
    {
        File.WriteAllText(ini, "[ViewState]\r\nMode=4\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=0\r\n");
        Assert.False(engine.Plan([folder], false, Token).Single().FromInternet);
        Assert.Contains("Mode=4", Text(engine.Apply(new(folder, "A", Icon)).Folder + "\\desktop.ini"));
    }

    [Fact]
    public void FolderDateSurvivesApplyResetAndUndo()
    {
        File.WriteAllText(Path.Combine(folder, "a.txt"), "a");
        var date = new DateTime(2019, 5, 4, 3, 2, 1, DateTimeKind.Utc);
        Directory.SetLastWriteTimeUtc(folder, date);
        var a = engine.Apply(new(folder, "A", Icon));
        Assert.InRange(Directory.GetLastWriteTimeUtc(folder), date, date.AddSeconds(1));
        var b = engine.Apply(new(folder, "B", Icon));
        var r = engine.Reset(folder);
        Assert.Equal(date, Directory.GetLastWriteTimeUtc(folder));
        engine.Undo(r.Id);
        Assert.Equal(b.ModifiedAfter, Directory.GetLastWriteTimeUtc(folder).Ticks);
        engine.Undo(b.Id);
        engine.Undo(a.Id);
        Assert.Equal(date, Directory.GetLastWriteTimeUtc(folder));
        // A later change to the contents keeps its own date.
        a = engine.Apply(new(folder, "A", Icon));
        var edited = date.AddDays(9);
        Directory.SetLastWriteTimeUtc(folder, edited);
        r = engine.Reset(folder);
        Assert.InRange(Directory.GetLastWriteTimeUtc(folder), edited.AddTicks(1), edited.AddSeconds(1));
        engine.Undo(r.Id);
        engine.Undo(a.Id);
        Assert.InRange(Directory.GetLastWriteTimeUtc(folder), edited, edited.AddSeconds(1));
    }

    [Fact]
    public void ResetKeepsTheDateOfAChangeMadeBetweenTwoDesigns()
    {
        Directory.SetLastWriteTimeUtc(folder, new DateTime(2019, 5, 4, 3, 2, 1, DateTimeKind.Utc));
        engine.Apply(new(folder, "A", Icon));
        var edited = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        Directory.SetLastWriteTimeUtc(folder, edited);
        engine.Apply(new(folder, "B", Icon));
        engine.Reset(folder);
        Assert.InRange(Directory.GetLastWriteTimeUtc(folder), edited.AddTicks(1), edited.AddSeconds(1));
    }

    [Fact]
    public void ResetDoesNotReuseTheDateOfAForeignIcon()
    {
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=other.ico,0\r\n");
        var date = new DateTime(2019, 5, 4, 3, 2, 1, DateTimeKind.Utc);
        Directory.SetLastWriteTimeUtc(folder, date);
        engine.Apply(new(folder, "A", Icon, ReplaceUntrusted: true));
        engine.Reset(folder);
        Assert.InRange(Directory.GetLastWriteTimeUtc(folder), date.AddTicks(1), date.AddSeconds(1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AnInterruptedUndoOfResetStillRestoresTheDate(int write)
    {
        Directory.SetLastWriteTimeUtc(folder, new DateTime(2019, 5, 4, 3, 2, 1, DateTimeKind.Utc));
        var a = engine.Apply(new(folder, "A", Icon));
        var r = engine.Reset(folder);
        Assert.Throws<IOException>(() => FailingAt(write).Undo(r.Id));
        engine.Undo(r.Id);
        Assert.Equal(a.ModifiedAfter, Directory.GetLastWriteTimeUtc(folder).Ticks);
        Assert.Equal(a.After, File.ReadAllBytes(ini));
    }

    [Fact]
    public void AnOldCodePageIsReadWithThePageOfItsRecord()
    {
        // 0x81 is a letter in the Cyrillic page and half of one in the Japanese page.
        byte[] text = [.. "[.ShellClassInfo]\r\nInfoTip="u8, 0x81, .. "\r\n"u8];
        Assert.False(DesktopIni.HasIcon(text, 1251));
        Assert.Throws<InvalidDataException>(() => DesktopIni.HasIcon(text, 932));
    }

    [Fact]
    public void RestylingKeepsOneIconAndEveryStep()
    {
        var entries = Enumerable.Range(0, 6).Select(i => engine.Apply(new(folder, "S" + i, Icons.Value[i % 3]))).ToArray();
        Assert.Equal([entries[^1].IconName], Directory.GetFiles(folder, "cm-*.ico").Select(Path.GetFileName));
        foreach (var e in entries.Reverse())
        {
            engine.Undo(e.Id);
            Assert.True(Directory.GetFiles(folder, "cm-*.ico").Length <= 1);
            if (e != entries[0])
            {
                var previous = entries[Array.IndexOf(entries, e) - 1];
                Assert.Equal(previous.After, File.ReadAllBytes(ini));
                Assert.Equal(previous.IconHash, Journal.Hash(File.ReadAllBytes(Path.Combine(folder, previous.IconName))));
                Assert.True(File.GetAttributes(Path.Combine(folder, previous.IconName)).HasFlag(FileAttributes.Hidden | FileAttributes.System));
            }
        }
        Assert.Empty(Directory.GetFiles(folder));
        // The icons stay in the history, never in the folder: the time machine needs them to come forward again.
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(engine.History.Root, "icons")));
    }

    [Fact]
    public void UndoAllReturnsToTheOriginalEvenAfterRename()
    {
        var before = "[ViewState]\r\nMode=4\r\n"u8.ToArray();
        File.WriteAllBytes(ini, before);
        engine.Apply(new(folder, "A", Icons.Value[0]));
        engine.Apply(new(folder, "B", Icons.Value[1]));
        var moved = folder + " 2";
        Directory.Move(folder, moved);
        var last = engine.Apply(new(moved, "C", Icons.Value[2]));
        Assert.Single(engine.Current(Token));
        Assert.Equal(3, engine.UndoAll(last.Id));
        Assert.Equal(before, File.ReadAllBytes(Path.Combine(moved, "desktop.ini")));
        Assert.Single(Directory.GetFiles(moved));
    }

    [Fact]
    public void AForeignFileAtThePreviousIconPathBlocksUndo()
    {
        var first = engine.Apply(new(folder, "A", Icons.Value[0]));
        var second = engine.Apply(new(folder, "B", Icons.Value[1]));
        string prior = Path.Combine(folder, first.IconName);
        byte[] foreign = [1, 2, 3];
        File.WriteAllBytes(prior, foreign);

        Assert.Contains("External changes", Assert.Throws<IOException>(() => engine.Undo(second.Id)).Message);
        Assert.Equal(foreign, File.ReadAllBytes(prior));
        Assert.Equal(second.After, File.ReadAllBytes(ini));
        Assert.Equal(Icons.Value[1], File.ReadAllBytes(Path.Combine(folder, second.IconName)));
        Assert.Equal(Phase.Applied, engine.History.Load(second.Id).State);

        File.Delete(prior);
        engine.Undo(second.Id);
        Assert.Equal(first.After, File.ReadAllBytes(ini));
        Assert.Equal(Icons.Value[0], File.ReadAllBytes(prior));
    }

    [Fact]
    public void MissingArchivedIconStopsBeforeWriting()
    {
        engine.Apply(new(folder, "A", Icons.Value[0]));
        var b = engine.Apply(new(folder, "B", Icons.Value[1]));
        foreach (var f in Directory.GetFiles(Path.Combine(engine.History.Root, "icons"))) File.WriteAllBytes(f, [1, 2, 3]);
        Assert.Throws<IOException>(() => engine.Undo(b.Id));
        Assert.Equal(b.After, File.ReadAllBytes(ini));
        Assert.Equal(Phase.Applied, engine.History.List(Token)[0].State);
    }

    [Theory]
    [InlineData("[.ShellClassInfo]\r\nIconFile=other.ico\r\nIconIndex=2\r\n", null)]
    [InlineData("[.ShellClassInfo]\r\nIconResource=other.ico,0\r\nInfoTip=Nota\r\n[ViewState]\r\nMode=4\r\n", "[.ShellClassInfo]\r\nInfoTip=Nota\r\n[ViewState]\r\nMode=4\r\n")]
    public void ResetRemovesAnyIconAndCanBeUndone(string content, string? left)
    {
        var before = Encoding.ASCII.GetBytes(content);
        File.WriteAllBytes(ini, before);
        var attributes = File.GetAttributes(folder);
        var e = engine.Reset(folder);
        if (left == null) Assert.False(File.Exists(ini)); else Assert.Equal(left, Text(ini));
        Assert.False(engine.Plan([folder], false, Token).Single().HasIcon);
        Assert.Empty(engine.PlanManaged(Token));
        Assert.Throws<InvalidOperationException>(() => engine.Reset(folder));
        // Reopen the history to check that the record validates from disk.
        new Engine(new Journal(engine.History.Root)).Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
        Assert.Equal(attributes, File.GetAttributes(folder));
    }

    [Fact]
    public void ResetCleansACopiedFolderWithoutHistory()
    {
        var e = engine.Apply(new(folder, "A", Icon));
        var copy = root.CreateSubdirectory("Copia").FullName;
        foreach (var f in Directory.GetFiles(folder)) File.Copy(f, Path.Combine(copy, Path.GetFileName(f)));
        Assert.Empty(engine.Changes(copy));
        var reset = engine.Reset(copy);
        Assert.Empty(Directory.GetFiles(copy));
        engine.Undo(reset.Id);
        Assert.True(File.Exists(Path.Combine(copy, e.IconName)));
        Assert.Equal(e.After, File.ReadAllBytes(Path.Combine(copy, "desktop.ini")));
    }

    [Fact]
    public void AnsiSettingsAreKept()
    {
        var before = Encoding.Latin1.GetBytes("[.ShellClassInfo]\r\nInfoTip=Mi música y vídeos\r\n");
        File.WriteAllBytes(ini, before);
        Assert.Null(engine.Plan([folder], false, Token).Single().Error);
        var e = engine.Apply(new(folder, "A", Icon));
        Assert.NotEqual(0, e.CodePage);
        if (e.CodePage == 1252) Assert.Contains("InfoTip=Mi música y vídeos", Text(ini));
        new Engine(new Journal(engine.History.Root)).Undo(e.Id);
        Assert.Equal(before, File.ReadAllBytes(ini));
    }

    [Fact]
    public void RecursionSkipsHiddenAndGeneratedFoldersUnlessChosen()
    {
        foreach (var name in new[] { "src", "node_modules/pkg", ".vscode", "env/lib", "secret/in" }) Directory.CreateDirectory(Path.Combine(folder, name));
        File.WriteAllText(Path.Combine(folder, "env", "pyvenv.cfg"), "");
        File.SetAttributes(Path.Combine(folder, "secret"), FileAttributes.Hidden | FileAttributes.Directory);
        Assert.Equal([folder, Path.Combine(folder, "src")], engine.Plan([folder], true, Token).Select(t => t.Folder));
        var chosen = Path.Combine(folder, "node_modules");
        Assert.Null(engine.Plan([chosen], false, Token).Single().Error);
    }

    [Fact]
    public void SimultaneousWritersWaitForEachOther()
    {
        var other = new Engine(new Journal(engine.History.Root));
        var folders = Enumerable.Range(0, 16).Select(i => root.CreateSubdirectory("p" + i).FullName).ToArray();
        Parallel.For(0, folders.Length, i => (i % 2 == 0 ? engine : other).Apply(new(folders[i], "A", Icon)));
        Assert.Equal(16, engine.History.List(Token).Count(e => e.State == Phase.Applied));
    }

    [Fact]
    public void BackupRestoresUndoAfterLosingTheHistory()
    {
        engine.Apply(new(folder, "A", Icons.Value[0]));
        var b = engine.Apply(new(folder, "B", Icons.Value[1]));
        File.WriteAllText(Path.Combine(engine.History.Root, "library.json"), "{}");
        using var zip = new MemoryStream();
        engine.History.Export(zip);
        var fresh = new Engine(new Journal(Path.Combine(root.FullName, "new")));
        zip.Position = 0;
        var result = fresh.History.Import(zip);
        Assert.Equal((2, 0), (result.Added, result.Skipped));
        Assert.Equal("{}"u8.ToArray(), result.Library);
        zip.Position = 0;
        Assert.Equal(0, fresh.History.Import(zip).Added);
        Assert.Equal(2, fresh.UndoAll(b.Id));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void ImportIgnoresUnknownAndInvalidContent()
    {
        using var zip = new MemoryStream();
        using (var archive = new ZipArchive(zip, ZipArchiveMode.Create, true))
            foreach (var (name, text) in new[] { ("../evil.json", "{}"), (Guid.NewGuid().ToString("N") + ".json", "{}"), (Guid.NewGuid().ToString("N") + ".json", "not json"),
                ("icons/" + new string('A', 64) + ".ico", "x"), ("sub/" + Guid.NewGuid().ToString("N") + ".json", "{}") })
                using (var writer = new StreamWriter(archive.CreateEntry(name).Open())) writer.Write(text);
        zip.Position = 0;
        var result = engine.History.Import(zip);
        Assert.Equal((0, 5), (result.Added, result.Skipped));
        Assert.Empty(engine.History.List(Token));
        Assert.False(File.Exists(Path.Combine(root.FullName, "evil.json")));
    }

    [Fact]
    public void StoreHistoryMovesOnceToAFolderThatOutlivesTheApp()
    {
        engine.Apply(new(folder, "A", Icons.Value[0]));
        var b = engine.Apply(new(folder, "B", Icons.Value[1]));
        var target = Directory.CreateDirectory(Journal.PackagedRoot(root.FullName)).FullName;
        Journal.Adopt(engine.History.Root, target);
        var packaged = new Engine(new Journal(target));
        Assert.Equal(2, packaged.UndoAll(b.Id));
        Journal.Adopt(engine.History.Root, target);
        Assert.All(packaged.History.List(Token), e => Assert.Equal(Phase.Restored, e.State));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void LibraryStaysVisibleAndDistinctInExplorer() => EngineTests.Sta(() =>
    {
        static double[] OnWhite(Design d)
        {
            var bytes = new byte[16 * 16 * 4];
            new System.Windows.Media.Imaging.FormatConvertedBitmap(Painter.Draw(d, 16), System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(bytes, 64, 0);
            return [.. Enumerable.Range(0, 256 * 3).Select(i => { double a = bytes[i / 3 * 4 + 3] / 255d; return bytes[i / 3 * 4 + i % 3] * a + 255 * (1 - a); })];
        }
        static double Linear(double v) => (v /= 255) <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
        var all = Catalog.All.Select(d => (d.English, Pixels: OnWhite(d))).ToArray();
        for (int i = 0; i < all.Length; i++)
        {
            var p = all[i].Pixels;
            // The outline is what separates a pale folder from the page, so look at its darkest column edge.
            double darkest = Enumerable.Range(0, 256).Min(n => .0722 * Linear(p[n * 3]) + .7152 * Linear(p[n * 3 + 1]) + .2126 * Linear(p[n * 3 + 2]));
            Assert.True(1.05 / (darkest + .05) >= 1.9, all[i].English);
            for (int j = i + 1; j < all.Length; j++)
            {
                double difference = Math.Sqrt(p.Zip(all[j].Pixels, (a, b) => (a - b) * (a - b)).Average());
                Assert.True(difference >= 23.5, $"{all[i].English} / {all[j].English}: {difference:F1}");
            }
        }
        return true;
    });
}
