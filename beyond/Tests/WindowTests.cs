using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Design = Studio.Art.Design;
using Studio.App;
using Studio.Art;
using Studio.Core;
using System.Reflection;
using System.Windows.Media;

namespace Studio.BeyondTests;

// The real window with real input events, without a screen.
public sealed class WindowTests : IDisposable
{
    static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(Entry));
    public static class Entry
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App.App>().UseSkia().UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithCromaletaFonts();
    }
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-tests-").FullName;
    public void Dispose() => Directory.Delete(root, true);

    static object? Call(object target, string method, params object?[] args) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(target, args);
    static object? Get(object target, string field) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target);
    static void Pump(int ms = 60)
    {
        var dispatcher = Avalonia.Threading.Dispatcher.UIThread;
        var frame = new Avalonia.Threading.DispatcherFrame();
        _ = Task.Delay(ms).ContinueWith(_ => dispatcher.Post(() => frame.Continue = false), TaskScheduler.Default);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        dispatcher.PushFrame(frame);
    }

    Task InWindow(Action<MainWindow, Workspace> test) => Session.Dispatch(() =>
    {
        var space = new Workspace(new Journal(Path.Combine(root, "state")));
        space.Prefs.Language = UiLanguage.English; space.Prefs.MotionMode = 2; space.Prefs.AutoUpdates = false; Motion.Mode = 2;
        App.App.Theme(1, 6);
        var window = new MainWindow(space) { Width = 1376, Height = 876 };
        window.Show(); Pump(150);
        try { test(window, space); } finally { window.Close(); }
    }, TestContext.Current.CancellationToken);
    static void WaitFor(Func<bool> done, Func<string>? details = null)
    {
        long end = Environment.TickCount64 + 8000;
        while (!done() && Environment.TickCount64 < end) Pump(20);
        Assert.True(done(), details?.Invoke());
    }

    static T Find<T>(Visual root, Func<T, bool> match) where T : Visual => root.GetVisualDescendants().OfType<T>().First(match);
    static Point Middle(Window window, Control c) => c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value;
    static void Click(Window window, Control c, int times = 1)
    {
        var p = Middle(window, c);
        window.MouseMove(p);
        for (int i = 0; i < times; i++) { window.MouseDown(p, MouseButton.Left); window.MouseUp(p, MouseButton.Left); }
        Pump();
    }

    [Fact]
    public Task SearchSelectAndShortcuts() => InWindow((window, space) =>
    {
        window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control); Pump();
        Assert.Equal(2, Get(window, "page"));
        var box = (TextBox)Get(window, "searchBox")!;
        Assert.True(box.IsFocused);
        window.KeyTextInput("camera"); Pump(120);
        var tiles = (System.Collections.IDictionary)Get(window, "tiles")!;
        var shown = tiles.Keys.Cast<Design>().Where(d => ((Button)tiles[d]!).IsEffectivelyVisible).ToArray();
        Assert.InRange(shown.Length, 1, 12);
        Click(window, (Button)tiles[shown[0]]!);
        Assert.Equal(shown[0], space.Current);
        window.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.Control); Pump();
        var overlay = (Border)Get(window, "overlay")!;
        Assert.True(overlay.IsVisible);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None); Pump();
        Assert.False(overlay.IsVisible);
        window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control); Pump();
    });

    [Fact]
    public Task ACheckBoxShowsItsMark() => InWindow((window, space) =>
    {
        window.AddFolders([Directory.CreateDirectory(Path.Combine(root, "Documents")).FullName]); Pump(400);
        var box = Find<CheckBox>(window, c => c.IsEffectivelyVisible && c.GetVisualDescendants().Any(v => v.Name == "check"));
        var mark = Find<Control>(box, c => c.Name == "check");
        box.IsChecked = false; Pump();
        Assert.False(mark.IsVisible);
        box.IsChecked = true; Pump();
        Assert.True(mark.IsVisible);
        Assert.True(mark.Bounds.Width > 4);
    });

    [Fact]
    public Task ASliderDragIsOneUndoStep() => InWindow((window, space) =>
    {
        Call(window, "Navigate", 3); Pump(150);
        var before = space.Current;
        var slider = window.GetVisualDescendants().OfType<Slider>().First(s => s.IsEffectivelyVisible && s.Bounds.Width > 80);
        var thumb = Find<Avalonia.Controls.Primitives.Thumb>(slider, _ => true);
        var from = Middle(window, thumb); double step = from.X > Middle(window, slider).X ? -6 : 6;
        window.MouseMove(from); window.MouseDown(from, MouseButton.Left);
        for (int i = 1; i <= 8; i++) { window.MouseMove(from + new Point(step * i, 0)); Pump(20); }
        window.MouseUp(from + new Point(step * 8, 0), MouseButton.Left); Pump();
        Assert.NotEqual(before.Color, space.Current.Color);
        space.Step(false);
        Assert.Equal(before, space.Current);
    });

    [Fact]
    public Task EveryPageOpensInEveryLayoutAndLanguage() => InWindow((window, space) =>
    {
        foreach (int layout in new[] { 1, 2, 3 })
            foreach (var language in Enum.GetValues<UiLanguage>())
            {
                space.Prefs.WorkspaceLayout = layout; space.Prefs.Language = language; space.Prefs.StudioFloating = layout > 1;
                window.RefreshAll();
                foreach (var page in new[] { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10 }) { window.Navigate(page); Pump(10); }
                window.ChooseWay(MainWindow.Way.Family); Pump(15);
                window.ChooseWay(MainWindow.Way.Rings); Pump(15);
                window.Navigate(3);
                foreach (int tool in Enumerable.Range(0, 8).Where(tool => layout == 1 || tool != 6))
                {
                    Call(window, "SelectTool", tool); Pump(10);
                }
            }
    });

    [Fact]
    public Task LiveLightRendersAndReturnsToRest() => InWindow((window, space) =>
    {
        space.Edit(space.Current with { Matter = Enum.GetValues<Studio.Lumen.Matter>()[0] }, false);
        window.Navigate(3);
        var light = Assert.IsType<LiveLight>(window.liveLight);
        light.Aim(new(.5f, -.3f), deliberate: true);
        WaitFor(() => light.Frames > 0 && light.Resting);
        int tilted = light.Frames;
        light.Aim(System.Numerics.Vector2.Zero, deliberate: true);
        WaitFor(() => light.Frames > tilted && light.Resting);
    });

    [Fact]
    public Task TheFolderShelfRecyclesTilesAndExposesSelection() => InWindow((window, _) =>
    {
        var order = Enumerable.Range(0, 240).Select(i => Path.Combine(root, $"Folder {i:000}")).ToArray();
        var chosen = new HashSet<string>();
        var shelf = new FolderShelf(order, chosen, Brushes.Transparent, tile => tile.Title.Text = Path.GetFileName(tile.Path));
        window.Content = shelf;
        shelf.Show(); Pump(100);
        Assert.InRange(shelf.Seen.Count, 1, order.Length - 1);
        var peer = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(shelf)!;
        var provider = Assert.IsAssignableFrom<Avalonia.Automation.Provider.ISelectionProvider>(peer);
        Assert.True(provider.CanSelectMultiple);
        var firstTile = shelf.Seen[0];
        var firstPeer = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(firstTile)!;
        var first = Assert.IsAssignableFrom<Avalonia.Automation.Provider.ISelectionItemProvider>(firstPeer);
        Assert.Same(provider, first.SelectionContainer);
        first.Select();
        Assert.True(first.IsSelected);
        Assert.Equal(order[0], Assert.Single(chosen));
        Assert.Same(firstPeer, Assert.Single(provider.GetSelection()));
        shelf.Offset = 4000; Pump(100);
        Assert.InRange(shelf.Seen.Count, 1, order.Length - 1);
        Assert.DoesNotContain(shelf.Seen, tile => tile.Index == 0);
        Assert.Empty(provider.GetSelection());
        Assert.Equal(order[0], Assert.Single(chosen));
    });

    [Fact]
    public Task WardrobeReadsAndSortsNumberedFolders() => InWindow((window, _) =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix engine");
        Directory.CreateDirectory(Path.Combine(root, "Photos", "Trip 10"));
        Directory.CreateDirectory(Path.Combine(root, "Photos", "Trip 2"));

        window.Navigate(MainWindow.WardrobePage);
        var reading = window.LoadWardrobe(Path.Combine(root, "Photos"), resetOptions: true);
        WaitFor(() => reading.IsCompleted && window.WardrobeReady);
        var pieces = Assert.IsAssignableFrom<IReadOnlyList<WardrobePiece>>(Get(window, "wardrobePieces"));
        Assert.Equal(["Trip 2", "Trip 10"], pieces.Select(piece => piece.Name));
        Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b =>
            b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "WardrobeTile-0");
    });

    [Fact]
    public Task FoldersAreReviewedAppliedAndRestoredFromTheWindow() => InWindow((window, space) =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix engine");
        var folder = Directory.CreateDirectory(Path.Combine(root, "Fotos")).FullName;
        window.AddFolders([folder]); Pump(400);
        Assert.Single(space.Checked);
        typeof(MainWindow).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).First(m => m.Name == "Apply").Invoke(window, [false, .. Enumerable.Repeat(Type.Missing, typeof(MainWindow).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).First(m => m.Name == "Apply").GetParameters().Length - 1)]); Pump(900);
        var overlay = (Border)Get(window, "overlay")!;
        Assert.True(overlay.IsVisible);
        Assert.Empty(Directory.GetFileSystemEntries(folder));      // nothing before the confirmation
        bool HasBothPictures() => overlay.GetVisualDescendants().OfType<Border>().Any(tile =>
            Avalonia.Automation.AutomationProperties.GetAutomationId(tile) == "Pair" &&
            tile.GetVisualDescendants().OfType<Image>().Count(image => image.Source != null && image.IsEffectivelyVisible) == 2);
        WaitFor(HasBothPictures);
        var confirm = overlay.GetVisualDescendants().OfType<Button>().Last(b => b.IsEffectivelyVisible && b.IsEnabled);
        Click(window, confirm); Pump(1500);
        Assert.NotEmpty(Directory.GetFileSystemEntries(folder));
        Assert.Single(space.Engine.History.List());
        WaitFor(HasBothPictures);
        Button Action(string id) => Find<Button>(window, b => b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetAutomationId(b) == id);
        Click(window, Action("ResultTime"));
        WaitFor(() => window.TimeReady);
        Click(window, Action("TimeOrigin"));
        WaitFor(() => window.GetVisualDescendants().OfType<Button>().Any(b => b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetAutomationId(b) == "TimeGo"),
            () => $"Moment: {((Slider)Get(window, "timeLamp")!).Value}. Ready: {window.TimeReady}. Trip: {Get(window, "trip")}. Screen: {((TextBlock)Get(window, "timeWords")!).Text}");
        Click(window, Action("TimeGo"));
        Assert.NotEmpty(Directory.GetFileSystemEntries(folder));  // selecting a moment and asking leaves it intact
        Assert.Equal(Middle(window, Action("TimeCancel")).Y, Middle(window, Action("TimeGo")).Y, precision: 3);
        Click(window, Action("TimeGo"));
        WaitFor(() => !window.Working && Directory.GetFileSystemEntries(folder).Length == 0);
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    });

    [Fact]
    public Task TheSmallWindowsOpenAndCheckTheirFolder() => InWindow((window, space) =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "Quick")).FullName;
        var quick = new QuickWindow(space, folder);
        quick.Show(); Pump(1200);
        Assert.True(quick.IsVisible && quick.Bounds.Width > 200);
        quick.Close();
        var create = new NewFolderWindow(space, folder);
        create.Show(); Pump(500);
        Assert.True(create.IsVisible);
        create.Close(); Pump();
    });

    [Fact]
    public Task TheCommandListTakesTheKeyboard() => InWindow((window, space) =>
    {
        window.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.Control); Pump();
        window.KeyTextInput("settings"); Pump(120);
        Assert.True(System.Windows.Input.Keyboard.FocusedElement is TextBox { Text: "settings" }, System.Windows.Input.Keyboard.FocusedElement + " " + (System.Windows.Input.Keyboard.FocusedElement as TextBox)?.Text);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None); Pump(120);
        Assert.Equal(7, Get(window, "page"));
    });
}
