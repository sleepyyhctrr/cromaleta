using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

[Collection("Shell")]
public sealed class FolderPicturesTests
{
    [Fact]
    public void AFolderThatChangesWhileItIsReadIsReadAgain() => With((pictures, root, settle) =>
    {
        string folder = Directory.CreateDirectory(Path.Combine(root, "one")).FullName;
        pictures.Now(folder);
        // The first look is on its way, and its answer comes through this thread.
        pictures.Forget();
        settle();
        Assert.True(pictures.Has(folder));
    });

    [Fact]
    public void ADesignThatArrivesLateIsAskedForAgain() => With((pictures, _, settle) =>
    {
        int told = 0;
        pictures.Arrived += () => { told++; pictures.Of(Catalog.All[0]); };
        Assert.Null(pictures.Of(Catalog.All[0]));
        pictures.Forget();
        settle();
        Assert.True(told > 0);
        Assert.NotNull(pictures.Of(Catalog.All[0]));
    });

    [Fact]
    public void AFolderThatLeavesWhileItIsReadDoesNotComeBack() => With((pictures, root, settle) =>
    {
        string stays = Directory.CreateDirectory(Path.Combine(root, "stays")).FullName, leaves = Directory.CreateDirectory(Path.Combine(root, "leaves")).FullName;
        pictures.Now(stays); pictures.Now(leaves);
        pictures.Drop([leaves]);
        settle();
        Assert.True(pictures.Has(stays));
        Assert.False(pictures.Has(leaves));
    });

    [Fact]
    public void AnotherSizeIsReadAgainAndServesMeanwhile() => With((pictures, root, settle) =>
    {
        string folder = Directory.CreateDirectory(Path.Combine(root, "one")).FullName;
        pictures.Side = 128;
        pictures.Now(folder); settle();
        Assert.Equal(128, pictures.Now(folder)!.PixelWidth);
        pictures.Side = 256;
        Assert.Equal(128, pictures.Now(folder)!.PixelWidth);
        settle();
        Assert.True(pictures.Now(folder)!.PixelWidth > 128);
    });

    [Fact]
    public void ManyFoldersKeepOnlyTheLastPictures() => With((pictures, root, settle) =>
    {
        // They do not exist, so nothing is written: what is counted is what is kept.
        string[] folders = [.. Enumerable.Range(0, 1500).Select(i => Path.Combine(root, "gone " + i))];
        foreach (string folder in folders) pictures.Now(folder);
        settle();
        Assert.InRange(pictures.Known, 1, FolderPictures.Kept);
    });

    [Fact]
    public void ReadingLeavesNoWindowClassesBehind() => With((pictures, root, settle) =>
    {
        string[] folders = [.. Enumerable.Range(0, 200).Select(i => Directory.CreateDirectory(Path.Combine(root, "f" + i)).FullName)];
        int before = WindowClasses();
        Assert.True(before > 0, "The dispatcher of this test has a class, so not seeing it means that they are not being counted");
        foreach (string folder in folders) pictures.Now(folder);
        settle();
        Assert.InRange(WindowClasses() - before, int.MinValue, 5);
    });

    static void With(Action<FolderPictures, string, Action> test) => EngineTests.Sta(() =>
    {
        string root = Directory.CreateTempSubdirectory("cromaleta-pictures-").FullName;
        var previous = SynchronizationContext.Current;
        var home = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(home));
        try
        {
            var pictures = new FolderPictures(home, root, _ => { });
            test(pictures, root, () =>
            {
                long end = Environment.TickCount64 + 60_000;
                while (!pictures.Settled)
                {
                    Assert.True(Environment.TickCount64 < end, "Pictures never settle");
                    home.Invoke(() => { }, DispatcherPriority.Background);
                    Thread.Sleep(1);
                }
            });
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
            home.InvokeShutdown();
            Directory.Delete(root, true);
        }
        return true;
    });

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClipboardFormatNameW(uint format, StringBuilder name, int room);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetClassInfoExW(nint module, string name, ref WindowClass found);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern nint GetModuleHandleW(string? name);
    [StructLayout(LayoutKind.Sequential)]
    struct WindowClass { public int Size, Style; public nint Procedure; public int ClassExtra, WindowExtra; public nint Module, Icon, Cursor, Brush, Menu, Name, SmallIcon; }

    // The classes of windows share their table of names with the formats of the clipboard. Each dispatcher registers one.
    // That table is of the whole session, and Verify.ps1 runs this program several times at once: only those of this process count.
    static int WindowClasses()
    {
        string mine = $"HwndWrapper[{AppDomain.CurrentDomain.FriendlyName}";
        var name = new StringBuilder(256);
        int found = 0;
        nint module = GetModuleHandleW(null);
        var info = new WindowClass { Size = Marshal.SizeOf<WindowClass>() };
        for (uint atom = 0xC000; atom <= 0xFFFF; atom++)
            if (GetClipboardFormatNameW(atom, name.Clear(), name.Capacity) > 0 && name.ToString() is var full && full.StartsWith(mine, StringComparison.Ordinal) && GetClassInfoExW(module, full, ref info)) found++;
        return found;
    }
}
