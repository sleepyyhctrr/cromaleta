using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Studio.App;
using Studio.App.Platform;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

/// <summary>One test for each defect of the audit of December 2026.</summary>
public sealed class AuditTests : IDisposable
{
    readonly string temp = Directory.CreateTempSubdirectory("Cromaleta-audit-").FullName;
    static CancellationToken Token => TestContext.Current.CancellationToken;
    public void Dispose()
    {
        foreach (var d in Directory.EnumerateFileSystemEntries(temp, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })) File.SetAttributes(d, FileAttributes.Normal);
        Directory.Delete(temp, true);
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData(@"C:\a\b", @"\\?\C:\a\b")]
    [InlineData(@"\\server\share\data", @"\\?\UNC\server\share\data")]
    [InlineData(@"\\?\C:\a", @"\\?\C:\a")]
    public void LongPathsKnowNetworkShares(string path, string expected) => Assert.Equal(expected, FolderLease.LongPath(path));

    [Fact]
    public void ManagedIconIsReadInTheCodePageOfTheRecord()
    {
        string own = $"cm-{Guid.NewGuid():N}.ico";
        // "Café" in the Western page. In the Japanese one, é takes the end of the line with it and means nothing.
        byte[] ini = [.. Encoding.Latin1.GetBytes($"[.ShellClassInfo]\r\nInfoTip=Café\r\nIconResource={own},0\r\n")];
        Assert.Equal(own, DesktopIni.ManagedIcon(ini, 1252));
        Assert.Throws<InvalidDataException>(() => DesktopIni.ManagedIcon(ini, 932));
    }

    [Fact]
    public void AFolderThatCannotBeReadDoesNotHideTheOthers()
    {
        var closed = Directory.CreateDirectory(Path.Combine(temp, "a-closed"));
        foreach (var name in new[] { "b", "c", "d" })
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(temp, name)).FullName, "file.txt"), "12345");
        var security = closed.GetAccessControl();
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        security.AddAccessRule(rule); closed.SetAccessControl(security);
        try
        {
            var story = FolderStory.Read(temp, Token);
            Assert.Equal(3, story.Files);
            Assert.False(story.Complete);
        }
        finally { security.RemoveAccessRule(rule); closed.SetAccessControl(security); }
    }

    [Fact]
    public void LocationRulesNeedAWholePath()
    {
        var inside = Path.Combine(temp, "Proyectos", "App");
        bool Hit(string place, string folder) => new Rule(MatchKind.Location, place, new Design()).Validate().Matches(folder, 0);
        Assert.True(Hit(Path.Combine(temp, "Proyectos"), inside));
        Assert.True(Hit(Path.Combine(temp, "Proyectos") + "\\", inside.Replace('\\', '/')));
        Assert.True(Hit(Path.GetPathRoot(temp)!, inside));
        Assert.False(Hit(Path.Combine(temp, "Proy"), inside));
        // Accepted, as before, so that a library with one of these still opens. It just matches nothing.
        Assert.False(Hit(".", Path.Combine(Environment.CurrentDirectory, "x")));
    }

    [Theory]
    [InlineData("CON.dark", "Cromaleta CON.dark")]
    [InlineData("nul", "Cromaleta nul")]
    [InlineData("lpt1 .x", "Cromaleta lpt1 .x")]
    [InlineData("cm-mine", "Cromaleta cm-mine")]
    [InlineData("Console", "Console")]
    [InlineData("Común", "Común")]
    public void ExportedNamesAreFree(string name, string expected) => Assert.Equal(expected, MainWindow.FileNameOf(new Design { Name = name }));

    [Fact]
    public void PicturesAskedForWhileOthersArriveAreNotLost()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var home = Dispatcher.CurrentDispatcher;
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(home));
                var pictures = new FolderPictures(home, temp, _ => { });
                bool arrived = false;
                var frame = new DispatcherFrame();
                pictures.Arrived += () => { arrived = true; frame.Continue = false; };
                pictures.Now(temp);     // on its way
                pictures.Forget();      // something was written
                pictures.Now(temp);     // the page asks again
                var limit = new DispatcherTimer(TimeSpan.FromSeconds(15), DispatcherPriority.Normal, (_, _) => frame.Continue = false, home);
                Dispatcher.PushFrame(frame);
                limit.Stop();
                Assert.True(arrived);
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        Assert.Null(failure);
    }

    [Fact]
    public void PopupsFitScreensLeftOfTheMainOne()
    {
        var place = WindowFrame.PopupPosition(new Rect(-1920, 0, 1920, 1040), new Size(448, 650), new Point(-100, 1000), 48);
        Assert.Equal(-460, place.X);
        Assert.Equal(378, place.Y);
    }

    static readonly Lazy<(byte[] Red, byte[] Blue)> Icons = new(() => EngineTests.Sta(() =>
        (Painter.Ico(new Design { Color = "#D03030" }), Painter.Ico(new Design { Color = "#3060D0" }))));
    static EnumerationOptions Everything => new() { AttributesToSkip = 0 };
    (Engine Engine, string Folder, string Ini) Place()
    {
        var folder = Directory.CreateDirectory(Path.Combine(temp, "Carpeta")).FullName;
        return (new(new Journal(Path.Combine(temp, "history"))), folder, Path.Combine(folder, "desktop.ini"));
    }

    [Fact]
    public void AnIconMarkedReadOnlyIsStillTakenAway()
    {
        var (engine, folder, _) = Place();
        var first = engine.Apply(new(folder, "Red", Icons.Value.Red));
        File.SetAttributes(Path.Combine(folder, first.IconName), FileAttributes.ReadOnly | FileAttributes.Hidden);
        // Restyling moves the first icon away and undoing takes the second one: neither may leave anything behind.
        var second = engine.Apply(new(folder, "Blue", Icons.Value.Blue));
        Assert.Equal(2, Directory.GetFiles(folder, "*", Everything).Length);
        File.SetAttributes(Path.Combine(folder, second.IconName), FileAttributes.ReadOnly | FileAttributes.Hidden);
        engine.Undo(second.Id);
        Assert.Equal(2, Directory.GetFiles(folder, "*", Everything).Length);
        engine.Undo(first.Id);
        Assert.Empty(Directory.GetFiles(folder, "*", Everything));
        Assert.All(engine.History.List(Token), e => Assert.Equal(Phase.Restored, e.State));
    }

    [Fact]
    public void ProtectedSettingsStopAnUndoBeforeItStarts()
    {
        var (engine, folder, ini) = Place();
        var change = engine.Apply(new(folder, "Red", Icons.Value.Red));
        var marks = File.GetAttributes(ini);
        File.SetAttributes(ini, marks | FileAttributes.ReadOnly);
        Assert.Throws<UnauthorizedAccessException>(() => engine.Undo(change.Id));
        Assert.Equal(Phase.Applied, engine.History.List(Token).Single().State);
        Assert.Equal(2, Directory.GetFiles(folder, "*", Everything).Length);
        File.SetAttributes(ini, marks);
        engine.Undo(change.Id);
        Assert.Empty(Directory.GetFiles(folder, "*", Everything));
    }

    /// <summary>The same drawings with only the sizes that Cromaleta wrote until 1.2.</summary>
    static byte[] SevenSizes(byte[] ico)
    {
        var kept = Enumerable.Range(0, BitConverter.ToUInt16(ico, 4)).Select(i => 6 + i * 16).Where(e => ico[e] is 16 or 24 or 32 or 48 or 64 or 128 or 0).ToArray();
        byte[] head = [0, 0, 1, 0, (byte)kept.Length, 0], body = [];
        foreach (int e in kept)
        {
            head = [.. head, .. ico[e..(e + 12)], .. BitConverter.GetBytes(6 + kept.Length * 16 + body.Length)];
            body = [.. body, .. ico.AsSpan(BitConverter.ToInt32(ico, e + 12), BitConverter.ToInt32(ico, e + 8))];
        }
        return [.. head, .. body];
    }

    [Fact]
    public async Task TheTimeMachineGoesBackToIconsOfOlderVersions()
    {
        var (engine, folder, _) = Place();
        byte[] old = SevenSizes(Icons.Value.Red);
        Assert.Equal(7, old[4]);
        var change = engine.Apply(new(folder, "Old", old));
        engine.Undo(change.Id);
        await GoBackTo(engine, change);
        Assert.Equal(old, File.ReadAllBytes(Directory.GetFiles(folder, "cm-*.ico", Everything).Single()));
        // Any other number of sizes is still refused.
        byte[] odd = [.. old]; odd[4] = 6;
        Assert.Throws<InvalidDataException>(() => engine.Apply(new(folder, "Odd", odd)));
    }

    [Fact]
    public async Task TheTimeMachineAsksAgainForSettingsFromInternet()
    {
        var (engine, folder, ini) = Place();
        byte[] settings = Encoding.ASCII.GetBytes("[.ShellClassInfo]\r\nInfoTip=Hola\r\n");
        File.WriteAllBytes(ini, settings);
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");
        var change = engine.Apply(new(folder, "Red", Icons.Value.Red, ReplaceUntrusted: true));
        engine.Undo(change.Id);
        Assert.True(File.Exists(ini + ":Zone.Identifier"));

        // The consent was for that one change. A trip has no way to show the warning, so it leaves the folder as it is.
        var machine = new TimeMachine(engine);
        var arrival = await machine.Go(machine.Plan(change.Time), token: Token);
        Assert.All(arrival.Folders, o => Assert.NotNull(o.Error));
        Assert.Equal(settings, File.ReadAllBytes(ini));
        Assert.Contains("ZoneId=3", File.ReadAllText(ini + ":Zone.Identifier"));

        // Other settings that arrive later were never accepted, and they are not touched.
        File.WriteAllText(ini, "[.ShellClassInfo]\r\nInfoTip=Otro\r\n");
        File.WriteAllText(ini + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");
        Assert.All(new TimeMachine(engine).Plan(change.Time).Folders, f => Assert.False(f.Possible));
    }

    static async Task GoBackTo(Engine engine, Entry change)
    {
        var machine = new TimeMachine(engine);
        var trip = machine.Plan(change.Time);
        Assert.Equal(FolderMove.Repaint, Assert.Single(trip.Folders).Move);
        var arrival = await machine.Go(trip, token: Token);
        Assert.All(arrival.Folders, o => Assert.Null(o.Error));
    }
}
