using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using KeyCode = System.Windows.Input.Key;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>«Vestir todo»: pick a folder and see all its subfolders dressed together in one visual family.
/// Built on the same Scene / Inspect / Foot pattern as Time Machine and Ideas.</summary>
internal partial class MainWindow
{
    internal const int WardrobePage = 10;

    internal bool WardrobeOpen => page == WardrobePage;
    internal bool WardrobeReady { get; private set; }
    internal bool WardrobeFullyRendered => WardrobeReady && wardrobeStripPending == 0 && wardrobeTilePending == 0;
    internal int WardrobeStyleIndex => wardrobeStyleIndex;
    internal int WardrobePieceCount => wardrobePieces.Count;
    internal int WardrobeActiveCount => wardrobeFittings.Count(f => f.Design != null);
    internal Guid? WardrobeLastBatch => wardrobeLastBatch;
    internal IReadOnlyList<Fitting> WardrobeFittings => wardrobeFittings;
    internal string? WardrobeSelectedPath => wardrobeSelected;
    internal bool WardrobeAsking => wardrobeAsking;

    string? wardrobeRoot;
    int wardrobeDepth = 1;
    int wardrobeStyleIndex;
    int wardrobeGlobalVariant;
    bool wardrobeRestyle;
    bool wardrobeMore;
    bool wardrobeAsking;
    bool wardrobeReading;
    string? wardrobeSelected;
    Guid? wardrobeLastBatch;
    string? wardrobeLastSaid;
    IReadOnlyList<WardrobePiece> wardrobePieces = [];
    IReadOnlyList<Fitting> wardrobeFittings = [];
    readonly Dictionary<string, int> wardrobeVariants = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> wardrobeWithout = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<Design, BitmapSource> wardrobeArt = new(SameDesign.Instance);
    BitmapSource? wardrobeBareIcon;
    int wardrobeTurn;
    int wardrobeRenderTurn;
    CancellationTokenSource? wardrobeReadCts;
    CancellationTokenSource? wardrobeRenderCts;
    CancellationTokenSource? wardrobeStripCts;
    int wardrobeStripPending;
    int wardrobeTilePending;
    bool wardrobeAnimateNextSwap;

    ScrollViewer? wardrobeScroll;
    Canvas? wardrobeCanvas;
    Border? wardrobeDropBorder;
    Grid? wardrobeEmptyHost;
    StackPanel? wardrobeStrip;
    TextBlock wardrobeHeadTitle = new(), wardrobeHeadSub = new(), wardrobeWords = new();
    StackPanel wardrobeBody = new();
    FootButtons wardrobeButtons = new();
    Button? wardrobeShuffleBtn;
    Button? wardrobePickBtn;

    // Virtualized tile pool
    readonly Dictionary<int, WardrobeTile> wardrobeActiveTiles = [];
    readonly Stack<WardrobeTile> wardrobePool = [];
    int wardrobeCols = 5;
    const double Edge = 8;
    double wardrobeTileW = 132, wardrobeTileH = 122, wardrobeArtSize = 74, wardrobePadX = 24;

    sealed class WardrobeTile
    {
        internal Button Button = null!;
        internal Grid ArtBox = null!;
        internal Image Now = null!;
        internal Image Before = null!;
        internal TextBlock Name = null!;
        internal Border DepthDot = null!;
        internal int Index = -1;
        internal Design? DrawnDesign;
        /// <summary>Its picture is still being drawn.</summary>
        internal bool Waiting;
    }

    static readonly FolderInput[] StylePreviewInputs =
    [
        new("Trabajo", "Trabajo"),
        new("Fotos", "Fotos"),
        new("Viajes", "Viajes"),
    ];

    internal void OpenWardrobe(string? folder = null)
    {
        if (busy) return;
        if (folder != null && Directory.Exists(folder))
            wardrobeRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        Navigate(WardrobePage);
    }

    string StyleName(FolderStyle style) => style.Id switch
    {
        "objetos" => L("Objetos", "Objects", "物件"),
        "archivo" => L("Archivo", "Archive", "档案"),
        "cristal" => L("Cristal", "Glass", "玻璃"),
        "porcelana" => L("Porcelana", "Porcelain", "瓷器"),
        "cuero" => L("Cuero", "Leather", "皮革"),
        "madera" => L("Madera", "Wood", "木纹"),
        _ => style.Id
    };

    void BuildWardrobe()
    {
        wardrobePickBtn = HeadAction(I("\uE8E5", 15, "Muted"), L("Cambiar carpeta", "Change folder", "更换文件夹"), L("Cambiar carpeta", "Change folder", "更换文件夹"), "WardrobePick", PickWardrobeFolder);
        wardrobePickBtn.ToolTip = L("Elegir otra carpeta", "Choose another folder", "选择其他文件夹");
        wardrobeShuffleBtn = HeadAction(I("\uE72C", 14, "Muted"), L("Otra propuesta", "Another set", "换一套"), L("Pedir otra propuesta para todas", "Try another proposal for all", "为全部换一套方案"), "WardrobeShuffle", ShuffleWardrobeAll);
        wardrobeShuffleBtn.ToolTip = L("Pedir otra propuesta para todas las carpetas", "Try another proposal for all folders", "为所有文件夹换一套方案");

        wardrobeHeadTitle = T("", 21, "Text", true);
        wardrobeHeadSub = T("", 12.5, "Muted");
        AutomationProperties.SetAutomationId(wardrobeHeadTitle, "WardrobeTitle");
        AutomationProperties.SetAutomationId(wardrobeHeadSub, "WardrobeSub");
        Spoken(wardrobeHeadTitle);

        wardrobeBody = Stack();
        wardrobeWords = Words("WardrobeWords");
        wardrobeButtons = new();

        var ground = new Border
        {
            Background = Appearance.IsHighContrast ? C("Canvas") : Pattern(),
            CornerRadius = new(Desk.Round),
            BorderBrush = C("Line"),
            BorderThickness = new(Appearance.IsHighContrast ? 2 : 0)
        };
        wardrobeDropBorder = new Border
        {
            CornerRadius = new(Desk.Round),
            BorderBrush = C("Accent"),
            BorderThickness = new(2),
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };

        // The folders of the last visit belong to a page that is no longer there.
        wardrobeActiveTiles.Clear(); wardrobePool.Clear();
        wardrobeCanvas = new Canvas { Background = Brushes.Transparent, ClipToBounds = true };
        KeyboardNavigation.SetTabNavigation(wardrobeCanvas, KeyboardNavigationMode.Once);
        wardrobeCanvas.PreviewKeyDown += (_, e) =>
        {
            int at = wardrobeActiveTiles.Values.FirstOrDefault(t => t.Button.IsKeyboardFocused)?.Index ?? -1;
            int to = at < 0 ? -1 : e.Key switch { KeyCode.Left => at - 1, KeyCode.Right => at + 1, KeyCode.Up => at - wardrobeCols, KeyCode.Down => at + wardrobeCols, KeyCode.Home => 0, KeyCode.End => wardrobePieces.Count - 1, _ => -1 };
            if (to < 0 || to >= wardrobePieces.Count || to == at) return;
            e.Handled = true;
            double top = Edge + to / wardrobeCols * wardrobeTileH;
            if (top < wardrobeScroll!.VerticalOffset) wardrobeScroll.ScrollToVerticalOffset(top - Edge);
            else if (top + wardrobeTileH > wardrobeScroll.VerticalOffset + wardrobeScroll.ViewportHeight) wardrobeScroll.ScrollToVerticalOffset(top + wardrobeTileH + Edge - wardrobeScroll.ViewportHeight);
            wardrobeScroll.UpdateLayout(); UpdateVisibleWardrobeTiles(false);
            if (wardrobeActiveTiles.TryGetValue(to, out var tile)) tile.Button.Focus();
        };
        wardrobeScroll = new ScrollViewer
        {
            Content = wardrobeCanvas,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Background = Brushes.Transparent,
            Margin = M(0, 6, 4, 6),
            Padding = new(0)
        };
        wardrobeScroll.ScrollChanged += (_, _) => UpdateVisibleWardrobeTiles(false);
        wardrobeScroll.SizeChanged += (_, _) => { LayoutWardrobeGrid(); UpdateVisibleWardrobeTiles(false); };

        wardrobeEmptyHost = new Grid { Visibility = Visibility.Collapsed };

        var stage = new Grid { Children = { ground, wardrobeScroll, wardrobeEmptyHost, wardrobeDropBorder }, Background = Brushes.Transparent };
        AutomationProperties.SetAutomationId(stage, "WardrobeStage");
        AutomationProperties.SetName(stage, L("Vista previa de carpetas", "Folder preview", "文件夹预览"));

        // The styles are as large as the window allows, also when it changes.
        var stripWrap = new Grid();
        bool? small = null;
        void PutStrip()
        {
            bool now = ActualWidth is > 0 and < 1140;
            if (small == now) return;
            small = now;
            bool held = wardrobeStrip?.IsKeyboardFocusWithin == true;
            wardrobeStrip = BuildWardrobeStrip();
            var shelf = Shelf(wardrobeStrip, _ => { });
            shelf.HorizontalAlignment = HorizontalAlignment.Center;
            stripWrap.Height = now ? 78 : 94;
            stripWrap.Children.Clear(); stripWrap.Children.Add(shelf);
            if (held) wardrobeStrip.Children[wardrobeStyleIndex].Focus();
        }
        PutStrip();
        stripWrap.SizeChanged += (_, _) => Dispatcher.BeginInvoke(PutStrip);

        var scene = Scene(H(wardrobePickBtn, Gap(wardrobeShuffleBtn, 4)), stage, stripWrap,
            Inspect(Stack(wardrobeHeadTitle, Gap(wardrobeHeadSub, 0, 3)), Gap(wardrobeBody, 9, 0, 9, 9), Foot(wardrobeWords, wardrobeButtons)));

        scene.Background = Brushes.Transparent;
        scene.AllowDrop = true;
        scene.DragEnter += (_, _) => { if (!busy) wardrobeDropBorder.Visibility = Visibility.Visible; };
        scene.DragLeave += (_, e) =>
        {
            var at = e.GetPosition(scene);
            if (at.X <= 0 || at.Y <= 0 || at.X >= scene.ActualWidth || at.Y >= scene.ActualHeight)
                wardrobeDropBorder.Visibility = Visibility.Collapsed;
        };
        scene.Drop += (_, e) =>
        {
            wardrobeDropBorder.Visibility = Visibility.Collapsed;
            if (busy || overlay.IsVisible || e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
            if (Directory.Exists(paths[0]))
            {
                e.Handled = true;
                _ = LoadWardrobe(paths[0], resetOptions: true);
            }
        };

        center.Child = scene;
        leavePage = () =>
        {
            wardrobeTurn++;
            wardrobeRenderTurn++;
            wardrobeReadCts?.Cancel();
            wardrobeRenderCts?.Cancel();
            wardrobeStripCts?.Cancel();
        };

        if (wardrobeRoot != null && Directory.Exists(wardrobeRoot))
            _ = LoadWardrobe(wardrobeRoot, resetOptions: wardrobePieces.Count == 0);
        else
        {
            // What was read of a folder that is gone cannot be dressed.
            (wardrobePieces, wardrobeFittings, wardrobeReading, wardrobeAsking) = ([], [], false, false);
            ShowWardrobeEmpty(noFolder: true);
        }
    }

    StackPanel BuildWardrobeStrip()
    {
        var strip = Walk(H());
        strip.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetAutomationId(strip, "WardrobeStyles");
        var stylePreviews = new List<(Image Img, Design Design)>();
        for (int i = 0; i < FolderStyle.All.Count; i++)
        {
            int idx = i;
            var style = FolderStyle.All[i];
            bool selected = i == wardrobeStyleIndex;
            string name = StyleName(style);

            // As large as the window allows: this is what is chosen.
            double side = ActualWidth is > 0 and < 1140 ? 29 : 42;
            var trio = new Grid { Width = Math.Round(side * 2.6), Height = Math.Round(side * 1.38), IsHitTestVisible = false };
            for (int k = 0; k < 3; k++)
            {
                var input = StylePreviewInputs[k];
                var d = Outfit.Dress(input, style).Design;
                var img = new Image { Width = side, Height = side, Stretch = Stretch.Uniform, Source = wardrobeArt.GetValueOrDefault(d) };
                double ox = (k - 1) * Math.Round(side * .66);
                double oy = k == 1 ? -2 : 2;
                img.RenderTransform = new TranslateTransform(ox, oy);
                Panel.SetZIndex(img, k == 1 ? 2 : 1);
                trio.Children.Add(img);
                if (img.Source == null) stylePreviews.Add((img, d));
            }

            var label = T(name, 11.5, selected ? "Accent" : "Muted");
            label.TextAlignment = TextAlignment.Center;
            var btn = B(Stack(trio, label), () => SelectWardrobeStyle(idx), name);
            btn.Padding = M(4, 3, 4, 3);
            btn.Height = trio.Height + 28;
            btn.Margin = M(1, 0, 1, 0);
            btn.TabIndex = selected ? 0 : 1;
            btn.ToolTip = null;
            btn.Background = selected ? C("Tint") : Brushes.Transparent;
            btn.BorderBrush = selected ? C("Accent") : Brushes.Transparent;
            btn.BorderThickness = new(selected ? 1.5 : 1);
            AutomationProperties.SetAutomationId(btn, "WardrobeStyle-" + style.Id);
            AutomationProperties.SetItemStatus(btn, selected ? L("Elegido", "Selected", "已选") : "");
            strip.Children.Add(btn);
        }

        if (stylePreviews.Count > 0)
        {
            wardrobeStripCts?.Cancel();
            var cts = wardrobeStripCts = new();
            var token = cts.Token;
            wardrobeStripPending = stylePreviews.Count;
            _ = Task.Run(() =>
            {
                Parallel.ForEach(stylePreviews, new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) }, item =>
                {
                    var bmp = wardrobeArt.GetOrAdd(item.Design, static x => Painter.Draw(x, 96));
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (token.IsCancellationRequested || !ReferenceEquals(cts, wardrobeStripCts)) return;
                        item.Img.Source = bmp;
                        wardrobeStripPending--;
                    });
                });
            }, token).ContinueWith(_ =>
            {
                if (token.IsCancellationRequested) Dispatcher.BeginInvoke(() => { if (ReferenceEquals(cts, wardrobeStripCts)) wardrobeStripPending = 0; });
            }, TaskScheduler.Default);
        }
        else wardrobeStripPending = 0;

        return strip;
    }

    void UpdateWardrobeStripSelection()
    {
        if (wardrobeStrip == null) return;
        for (int i = 0; i < wardrobeStrip.Children.Count && i < FolderStyle.All.Count; i++)
        {
            if (wardrobeStrip.Children[i] is not Button btn) continue;
            bool on = i == wardrobeStyleIndex;
            btn.TabIndex = on ? 0 : 1;
            btn.Background = on ? C("Tint") : Brushes.Transparent;
            btn.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            btn.BorderThickness = new(on ? 1.5 : 1);
            if (btn.Content is StackPanel { Children: [_, TextBlock label] }) label.Foreground = C(on ? "Accent" : "Muted");
            AutomationProperties.SetItemStatus(btn, on ? L("Elegido", "Selected", "已选") : "");
        }
    }

    void PickWardrobeFolder()
    {
        if (busy) return;
        var dialog = new OpenFolderDialog { Title = L("Elige una carpeta", "Choose a folder", "选择一个文件夹") };
        if (dialog.ShowDialog(this) == true)
            _ = LoadWardrobe(dialog.FolderName, resetOptions: true);
    }

    internal async Task LoadWardrobe(string folder, bool resetOptions = false)
    {
        if (busy) return;
        wardrobeReadCts?.Cancel();
        var cts = wardrobeReadCts = new();
        var token = cts.Token;
        int turn = ++wardrobeTurn;

        wardrobeRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (resetOptions)
        {
            wardrobeVariants.Clear();
            wardrobeWithout.Clear();
            wardrobeGlobalVariant = 0;
            wardrobeRestyle = false;
            wardrobeSelected = null;
            wardrobeLastBatch = null;
            wardrobeLastSaid = null;
        }
        wardrobeAsking = false;
        wardrobeReading = true;
        WardrobeReady = false;
        wardrobeHeadTitle.Text = Path.GetFileName(wardrobeRoot) is { Length: > 0 } n ? n : wardrobeRoot;
        wardrobeHeadTitle.ToolTip = wardrobeRoot;
        wardrobeHeadSub.Text = L("Leyendo carpetas…", "Reading folders…", "正在读取文件夹…");
        wardrobeWords.Text = "";
        wardrobeButtons.Clear();
        wardrobeEmptyHost!.Visibility = Visibility.Collapsed;
        wardrobeScroll!.Visibility = Visibility.Visible;

        int depth = wardrobeDepth;
        try
        {
            var (pieces, more) = await Task.Run(() =>
            {
                wardrobeBareIcon ??= Bare();
                return Wardrobe.Read(vm, wardrobeRoot, depth, token);
            }, token);

            if (turn != wardrobeTurn || !WardrobeOpen || busy) return;

            wardrobePieces = pieces;
            wardrobeMore = more;
            wardrobeReading = false;
            if (wardrobeSelected != null && !pieces.Any(p => p.Input.RelativePath.Equals(wardrobeSelected, StringComparison.OrdinalIgnoreCase)))
                wardrobeSelected = null;

            if (pieces.Count == 0)
            {
                ClearWardrobeTiles();
                RecomputeWardrobeFittings(animate: false);
                ShowWardrobeEmpty(noFolder: false);
                WardrobeReady = true;
                return;
            }

            wardrobeEmptyHost.Visibility = Visibility.Collapsed;
            wardrobeScroll.Visibility = Visibility.Visible;
            RecomputeWardrobeFittings(animate: false);
            LayoutWardrobeGrid();
            UpdateVisibleWardrobeTiles(forceRedraw: true);
            WardrobeReady = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            if (turn != wardrobeTurn || !WardrobeOpen) return;
            wardrobeReading = false;
            wardrobePieces = [];
            ClearWardrobeTiles();
            wardrobeHeadSub.Text = "";
            wardrobeWords.Text = vm.Language.Friendly(ex);
            ShowWardrobeEmpty(noFolder: false, error: vm.Language.Friendly(ex));
            WardrobeReady = true;
        }
    }

    internal void SelectWardrobeStyle(int index)
    {
        if (busy || index < 0 || index >= FolderStyle.All.Count) return;
        if (wardrobeStyleIndex == index) return;
        wardrobeStyleIndex = index;
        wardrobeAsking = false;
        wardrobeLastSaid = null;
        UpdateWardrobeStripSelection();
        RecomputeWardrobeFittings(animate: true);
        UpdateVisibleWardrobeTiles(forceRedraw: true);
        RefreshWardrobeInspector();
    }

    internal void ShuffleWardrobeAll()
    {
        if (busy || wardrobePieces.Count == 0) return;
        wardrobeGlobalVariant++;
        wardrobeVariants.Clear();
        foreach (var p in wardrobePieces)
            if (p.State == PieceState.Free)
                wardrobeVariants[p.Input.RelativePath] = wardrobeGlobalVariant;
        wardrobeAsking = false;
        wardrobeLastSaid = null;
        RecomputeWardrobeFittings(animate: true);
        UpdateVisibleWardrobeTiles(forceRedraw: true);
        RefreshWardrobeInspector();
    }

    internal void ShuffleWardrobeOne(string relPath)
    {
        if (busy) return;
        wardrobeVariants[relPath] = wardrobeVariants.GetValueOrDefault(relPath, wardrobeGlobalVariant) + 1;
        wardrobeAsking = false;
        wardrobeLastSaid = null;
        RecomputeWardrobeFittings(animate: false);
        UpdateVisibleWardrobeTiles(forceRedraw: true, onlyRelPath: relPath);
        RefreshWardrobeInspector();
    }

    internal void ToggleWardrobeExclude(string relPath)
    {
        if (busy) return;
        if (!wardrobeWithout.Remove(relPath)) wardrobeWithout.Add(relPath);
        wardrobeAsking = false;
        wardrobeLastSaid = null;
        RecomputeWardrobeFittings(animate: false);
        UpdateVisibleWardrobeTiles(forceRedraw: true, onlyRelPath: relPath);
        RefreshWardrobeInspector();
    }

    internal void SetWardrobeRestyle(bool on)
    {
        if (busy || wardrobeRestyle == on) return;
        wardrobeRestyle = on;
        wardrobeAsking = false;
        wardrobeLastSaid = null;
        RecomputeWardrobeFittings(animate: true);
        UpdateVisibleWardrobeTiles(forceRedraw: true);
        RefreshWardrobeInspector();
    }

    internal void SetWardrobeDepth(int depth)
    {
        depth = Math.Clamp(depth, 1, 2);
        if (busy || wardrobeDepth == depth) return;
        wardrobeDepth = depth;
        if (wardrobeRoot != null && Directory.Exists(wardrobeRoot))
            _ = LoadWardrobe(wardrobeRoot, resetOptions: false);
        else
            RefreshWardrobeInspector();
    }

    void RecomputeWardrobeFittings(bool animate)
    {
        var style = FolderStyle.All[wardrobeStyleIndex];
        Dictionary<string, int>? variants = null;
        if (wardrobeGlobalVariant > 0 || wardrobeVariants.Count > 0)
        {
            variants = new(StringComparer.OrdinalIgnoreCase);
            foreach (var p in wardrobePieces)
                variants[p.Input.RelativePath] = wardrobeVariants.TryGetValue(p.Input.RelativePath, out int v) ? v : wardrobeGlobalVariant;
        }
        // The ones that are seen keep their picture. The rest are drawn again if they come back.
        if (wardrobeArt.Count > 900) wardrobeArt.Clear();
        wardrobeFittings = Wardrobe.Propose(wardrobePieces, style, variants, wardrobeRestyle, wardrobeWithout);
        if (animate && Motion.Enabled) wardrobeAnimateNextSwap = true;
        RefreshWardrobeInspector();
    }

    void ShowWardrobeEmpty(bool noFolder, string? error = null)
    {
        if (wardrobeEmptyHost == null) return;
        wardrobeScroll!.Visibility = Visibility.Collapsed;
        wardrobeEmptyHost.Children.Clear();
        string msg = error ?? (noFolder
            ? L("Elige una carpeta para ver sus subcarpetas vestidas.", "Choose a folder to see its subfolders dressed.", "选择一个文件夹，预览其子文件夹换装后的效果。")
            : L("Esta carpeta no tiene subcarpetas.", "This folder has no subfolders.", "此文件夹没有子文件夹。"));
        var txt = T(msg, 14, "Muted");
        txt.TextAlignment = TextAlignment.Center;
        txt.TextWrapping = TextWrapping.Wrap;
        txt.MaxWidth = 360;
        var btn = SideButton(L("Elegir carpeta", "Choose folder", "选择文件夹"), "WardrobeEmptyPick", PickWardrobeFolder, 38);
        btn.HorizontalAlignment = HorizontalAlignment.Center;
        var stack = Stack(Gap(I("\uE8B7", 28, "Quiet"), 0, 0, 0, 12), txt, Gap(btn, 0, 16, 0, 0));
        stack.HorizontalAlignment = HorizontalAlignment.Center;
        stack.VerticalAlignment = VerticalAlignment.Center;
        wardrobeEmptyHost.Children.Add(stack);
        wardrobeEmptyHost.Visibility = Visibility.Visible;
        if (noFolder)
        {
            wardrobeHeadTitle.Text = Pages[WardrobePage];
            wardrobeHeadSub.Text = "";
            WardrobeReady = true;
        }
        else
        {
            wardrobeHeadTitle.Text = Path.GetFileName(wardrobeRoot!) is { Length: > 0 } n ? n : wardrobeRoot!;
            wardrobeHeadSub.Text = L("Sin subcarpetas", "No subfolders", "无子文件夹");
        }
        RefreshWardrobeInspector();
    }

    void ClearWardrobeTiles()
    {
        if (wardrobeCanvas == null) return;
        foreach (var tile in wardrobeActiveTiles.Values)
        {
            tile.Button.Visibility = Visibility.Collapsed;
            tile.Index = -1;
            tile.DrawnDesign = null;
            tile.Waiting = false;
            wardrobePool.Push(tile);
        }
        wardrobeActiveTiles.Clear();
        wardrobeCanvas.Height = 0;
    }

    void LayoutWardrobeGrid()
    {
        if (wardrobeScroll == null || wardrobeCanvas == null || wardrobePieces.Count == 0) return;
        double wide = wardrobeScroll.ViewportWidth;
        if (wide < 80) wide = wardrobeScroll.ActualWidth;
        if (wide < 80) return;

        double usable = Math.Max(120, wide - wardrobePadX * 2);
        // Whether there is something to scroll or not, the folders stay in the same columns.
        double whole = wardrobeScroll.ActualWidth;
        wardrobeCols = whole < 570 ? 3 : whole < 750 ? 4 : whole < 870 ? 5 : 6;
        wardrobeTileW = Math.Floor(usable / wardrobeCols);
        wardrobeArtSize = Math.Clamp(Math.Round(wardrobeTileW * 0.52), 52, 82);
        wardrobeTileH = wardrobeArtSize + 44;

        int rows = (wardrobePieces.Count + wardrobeCols - 1) / wardrobeCols;
        wardrobeCanvas.Width = wide;
        wardrobeCanvas.Height = Edge * 2 + rows * wardrobeTileH;
    }

    WardrobeTile RentTile()
    {
        if (wardrobePool.Count > 0)
        {
            var recycled = wardrobePool.Pop();
            recycled.Button.Visibility = Visibility.Visible;
            return recycled;
        }
        var now = new Image { Stretch = Stretch.Uniform, RenderTransformOrigin = new(0.5, 0.5) };
        var before = new Image { Stretch = Stretch.Uniform, RenderTransformOrigin = new(0.5, 0.5), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var depthDot = new Border { Width = 4, Height = 4, CornerRadius = new(2), VerticalAlignment = VerticalAlignment.Center, Margin = M(0, 5, 4, 0), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var artBox = new Grid { Children = { now, before } };
        var name = new TextBlock { FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = M(0, 5, 0, 0), Foreground = C("Text"), VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { depthDot, name } };
        var content = new StackPanel { Children = { artBox, nameRow }, HorizontalAlignment = HorizontalAlignment.Stretch };
        var tile = new WardrobeTile { ArtBox = artBox, Now = now, Before = before, Name = name, DepthDot = depthDot };
        var btn = B(content, () =>
        {
            if (tile.Index >= 0 && tile.Index < wardrobePieces.Count)
                SelectWardrobeTile(tile.Index);
        }, "");
        btn.Padding = M(6, 5, 6, 4);
        btn.Background = Brushes.Transparent;
        btn.BorderBrush = Brushes.Transparent;
        btn.BorderThickness = new(1);
        btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        tile.Button = btn;
        wardrobeCanvas!.Children.Add(btn);
        return tile;
    }

    void SelectWardrobeTile(int index)
    {
        if (busy || index < 0 || index >= wardrobePieces.Count) return;
        var piece = wardrobePieces[index];
        wardrobeSelected = piece.Input.RelativePath;
        UpdateVisibleWardrobeTiles(forceRedraw: false);
        RefreshWardrobeInspector();
    }

    void UpdateVisibleWardrobeTiles(bool forceRedraw, string? onlyRelPath = null)
    {
        if (wardrobeScroll == null || wardrobeCanvas == null || wardrobePieces.Count == 0) return;
        double viewTop = wardrobeScroll.VerticalOffset;
        double viewH = wardrobeScroll.ViewportHeight > 0 ? wardrobeScroll.ViewportHeight : 600;
        int firstRow = Math.Max(0, (int)Math.Floor((viewTop - Edge) / wardrobeTileH) - 1);
        int lastRow = Math.Min((wardrobePieces.Count - 1) / wardrobeCols, (int)Math.Ceiling((viewTop + viewH - Edge) / wardrobeTileH) + 1);
        int first = firstRow * wardrobeCols;
        int last = Math.Min(wardrobePieces.Count - 1, (lastRow + 1) * wardrobeCols - 1);

        // Return scrolled-out tiles to pool
        foreach (int key in wardrobeActiveTiles.Keys.Where(k => k < first || k > last).ToArray())
        {
            var gone = wardrobeActiveTiles[key];
            gone.Button.Visibility = Visibility.Collapsed;
            gone.Index = -1;
            gone.DrawnDesign = null;
            gone.Waiting = false;
            wardrobePool.Push(gone);
            wardrobeActiveTiles.Remove(key);
        }

        var toRender = new List<(int Index, WardrobeTile Tile, Design Design, int Order)>();
        bool anyNew = false;
        bool animate = wardrobeAnimateNextSwap;
        wardrobeAnimateNextSwap = false;
        double startLeft = Math.Max(wardrobePadX, Math.Round((wardrobeCanvas.Width - wardrobeCols * wardrobeTileW) / 2));

        int order = 0;
        for (int i = first; i <= last; i++)
        {
            if (i >= wardrobeFittings.Count) break;
            var fitting = wardrobeFittings[i];
            var piece = fitting.Piece;
            bool isNew = false;
            if (!wardrobeActiveTiles.TryGetValue(i, out var tile))
            {
                tile = RentTile();
                wardrobeActiveTiles[i] = tile;
                isNew = true;
            }
            tile.Index = i;

            int r = i / wardrobeCols, c = i % wardrobeCols;
            double x = Math.Round(startLeft + c * wardrobeTileW);
            double y = Math.Round(Edge + r * wardrobeTileH);
            tile.Button.Width = wardrobeTileW - 6;
            tile.Button.Height = wardrobeTileH - 6;
            Canvas.SetLeft(tile.Button, x + 3);
            Canvas.SetTop(tile.Button, y + 3);
            tile.ArtBox.Width = tile.ArtBox.Height = wardrobeArtSize;

            bool isSelected = wardrobeSelected != null && piece.Input.RelativePath.Equals(wardrobeSelected, StringComparison.OrdinalIgnoreCase);
            bool excluded = wardrobeWithout.Contains(piece.Input.RelativePath);
            bool dim = piece.State is PieceState.Strange or PieceState.Blocked || excluded;

            tile.Name.Text = piece.Name;
            tile.Name.Foreground = C(dim ? "Muted" : "Text");
            tile.Name.FontWeight = isSelected || Appearance.IsHighContrast && fitting.Design != null ? FontWeights.SemiBold : FontWeights.Normal;
            tile.Button.Opacity = Appearance.IsHighContrast ? 1 : dim ? 0.56 : 1;
            tile.Button.Background = isSelected ? C("Tint") : Brushes.Transparent;
            tile.Button.BorderBrush = isSelected ? C("Accent") : Brushes.Transparent;
            tile.Button.BorderThickness = new(isSelected ? 1.5 : 1);
            tile.Button.ToolTip = piece.Input.Depth > 0 ? piece.Input.RelativePath : piece.Name;
            if (piece.State == PieceState.Blocked && piece.Target.Error != null)
                tile.Button.ToolTip = piece.Name + " — " + vm.Language.Error(piece.Target.Error);
            else if (piece.State == PieceState.Strange)
                tile.Button.ToolTip = piece.Name + " — " + L("Icono ajeno", "Custom icon", "外部图标");
            else if (piece.State == PieceState.Ours && !wardrobeRestyle)
                tile.Button.ToolTip = piece.Name + " — " + L("Ya vestida", "Already dressed", "已换装");

            // Subtle hierarchy dot & scale for depth > 0 so subfolders read as children without a tree
            tile.DepthDot.Background = C("Quiet");
            tile.DepthDot.Visibility = piece.Input.Depth > 0 ? Visibility.Visible : Visibility.Collapsed;
            double artSide = piece.Input.Depth > 0 ? Math.Round(wardrobeArtSize * 0.88) : wardrobeArtSize;
            tile.ArtBox.Width = tile.ArtBox.Height = artSide;
            tile.ArtBox.Margin = piece.Input.Depth > 0 ? M(0, Math.Round((wardrobeArtSize - artSide) / 2), 0, Math.Round((wardrobeArtSize - artSide) / 2)) : new(0);

            AutomationProperties.SetAutomationId(tile.Button, "WardrobeTile-" + i);
            AutomationProperties.SetName(tile.Button, piece.Name + (piece.Input.Depth > 0 ? ", " + L("subcarpeta", "subfolder", "子文件夹") : ""));
            AutomationProperties.SetItemStatus(tile.Button, piece.State switch
            {
                PieceState.Ours => L("Ya vestida", "Already dressed", "已换装"),
                PieceState.Strange => L("Icono ajeno", "Custom icon", "外部图标"),
                PieceState.Blocked => L("Bloqueada", "Blocked", "不可更改"),
                _ => excluded ? L("Dejada como está", "Left as is", "保持原样") : ""
            });

            var shownDesign = fitting.Design ?? piece.Own;
            bool skipRedraw = onlyRelPath != null && !piece.Input.RelativePath.Equals(onlyRelPath, StringComparison.OrdinalIgnoreCase);

            if (shownDesign == null)
            {
                tile.DrawnDesign = null;
                tile.Waiting = false;
                tile.Now.Source = wardrobeBareIcon;
            }
            else if (wardrobeArt.TryGetValue(shownDesign, out var cached))
            {
                if (!ReferenceEquals(tile.Now.Source, cached))
                {
                    if (tile.Now.Source != null && Motion.Enabled && (animate || forceRedraw))
                        Motion.Blend(tile.Before, tile.Now.Source);
                    tile.Now.Source = cached;
                    if (animate && Motion.Enabled) PulseTile(tile.Now, order++);
                }
                tile.DrawnDesign = shownDesign;
                tile.Waiting = false;
            }
            else if (tile.Waiting || !skipRedraw && (isNew || forceRedraw || !SameDesign.Instance.Equals(tile.DrawnDesign, shownDesign)))
            {
                // A new batch stops the one before, so the ones that were waiting go in it.
                anyNew |= !tile.Waiting || forceRedraw || !SameDesign.Instance.Equals(tile.DrawnDesign, shownDesign);
                // A tile that comes back must not show the folder it was before.
                if (isNew || tile.Now.Source == null) tile.Now.Source = wardrobeBareIcon;
                tile.DrawnDesign = shownDesign;
                tile.Waiting = true;
                toRender.Add((i, tile, shownDesign, order++));
            }
        }

        if (anyNew)
            RenderWardrobeBatch(toRender, animate);
    }

    static void PulseTile(FrameworkElement el, int order)
    {
        if (!Motion.Enabled) return;
        var scale = new ScaleTransform(0.92, 0.92);
        el.RenderTransform = scale;
        var delay = TimeSpan.FromMilliseconds(Math.Min(order * 14, 180));
        var dur = TimeSpan.FromMilliseconds(180);
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.92, 1.0, dur) { BeginTime = delay, EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.92, 1.0, dur) { BeginTime = delay, EasingFunction = ease });
    }

    void RenderWardrobeBatch(List<(int Index, WardrobeTile Tile, Design Design, int Order)> items, bool animate)
    {
        wardrobeRenderCts?.Cancel();
        var cts = wardrobeRenderCts = new();
        var token = cts.Token;
        int rTurn = ++wardrobeRenderTurn;
        int wTurn = wardrobeTurn;
        wardrobeTilePending = items.Count;

        _ = Task.Run(() =>
        {
            Parallel.ForEach(items, new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) }, item =>
            {
                var bmp = wardrobeArt.GetOrAdd(item.Design, static d => Painter.Draw(d, 128));
                Dispatcher.BeginInvoke(() =>
                {
                    if (!token.IsCancellationRequested && rTurn == wardrobeRenderTurn && wTurn == wardrobeTurn && WardrobeOpen &&
                        item.Tile.Index == item.Index && SameDesign.Instance.Equals(item.Tile.DrawnDesign, item.Design))
                    {
                        item.Tile.Waiting = false;
                        if (item.Tile.Now.Source != null && Motion.Enabled && item.Tile.Now.Source != wardrobeBareIcon)
                            Motion.Blend(item.Tile.Before, item.Tile.Now.Source);
                        item.Tile.Now.Source = bmp;
                        if (animate && Motion.Enabled) PulseTile(item.Tile.Now, item.Order);
                    }
                    if (rTurn == wardrobeRenderTurn) Interlocked.Decrement(ref wardrobeTilePending);
                });
            });
        }, token).ContinueWith(t =>
        {
            if (rTurn == wardrobeRenderTurn && token.IsCancellationRequested) Interlocked.Exchange(ref wardrobeTilePending, 0);
            if (t.Exception?.InnerException is { } ex and not OperationCanceledException)
                vm.Engine.History.Log(ex);
        }, TaskScheduler.Default);
    }

    void RefreshWardrobeInspector()
    {
        if (!WardrobeOpen) return;
        int total = wardrobePieces.Count;
        int active = wardrobeFittings.Count(f => f.Design != null);
        int oursCount = wardrobePieces.Count(p => p.State == PieceState.Ours);
        int strangeCount = wardrobePieces.Count(p => p.State == PieceState.Strange);
        int blockedCount = wardrobePieces.Count(p => p.State == PieceState.Blocked);

        if (wardrobeRoot != null && !wardrobeReading)
        {
            wardrobeHeadTitle.Text = Path.GetFileName(wardrobeRoot) is { Length: > 0 } n ? n : wardrobeRoot;
            wardrobeHeadSub.Text = total == 0
                ? L("Sin subcarpetas", "No subfolders", "无子文件夹")
                : (total == 1 ? L("1 carpeta", "1 folder", "1 个文件夹") : L($"{total} carpetas", $"{total} folders", $"{total} 个文件夹"))
                  + (wardrobeMore ? L(" (primeras 400)", " (first 400)", "（前 400 个）") : "");
        }

        if (wardrobeShuffleBtn != null) wardrobeShuffleBtn.IsEnabled = total > 0 && !busy;

        wardrobeBody.Children.Clear();
        if (total > 0)
        {
            wardrobeBody.Children.Add(SwitchRow(
                L("Incluir subcarpetas", "Include subfolders", "包含子文件夹"),
                "WardrobeDepth",
                L("Incluye también un segundo nivel de carpetas", "Also includes a second level of folders", "同时包含第二层子文件夹"),
                null,
                wardrobeDepth == 2,
                !busy,
                null,
                box => SetWardrobeDepth(box.IsChecked == true ? 2 : 1)));

            if (oursCount > 0)
            {
                wardrobeBody.Children.Add(SwitchRow(
                    L("También las que ya vestí", "Also the ones I dressed", "同时修改已换装的"),
                    "WardrobeRestyle",
                    L("Pasa al estilo nuevo conservando forma, stickers, texto y foto", "Switches to the new style keeping shape, stickers, text and photo", "切换到新样式，同时保留造型、贴纸、文字和照片"),
                    null,
                    wardrobeRestyle,
                    !busy,
                    null,
                    box => SetWardrobeRestyle(box.IsChecked == true)));
            }

            if (strangeCount > 0 || blockedCount > 0)
            {
                var parts = new List<string>();
                if (strangeCount > 0) parts.Add(strangeCount == 1 ? L("1 con icono ajeno", "1 custom icon", "1 个外部图标") : L($"{strangeCount} con icono ajeno", $"{strangeCount} custom icons", $"{strangeCount} 个外部图标"));
                if (blockedCount > 0) parts.Add(blockedCount == 1 ? L("1 no disponible", "1 unavailable", "1 个不可更改") : L($"{blockedCount} no disponibles", $"{blockedCount} unavailable", $"{blockedCount} 个不可更改"));
                var info = T(string.Join(" · ", parts), 12, "Muted");
                info.TextWrapping = TextWrapping.Wrap;
                AutomationProperties.SetAutomationId(info, "WardrobeSkippedInfo");
                wardrobeBody.Children.Add(Gap(info, 9, 8, 9, 0));
            }

            // Selected folder contextual section (no box border, just a quiet hairline separator)
            if (wardrobeSelected != null && wardrobeFittings.FirstOrDefault(f => f.Piece.Input.RelativePath.Equals(wardrobeSelected, StringComparison.OrdinalIgnoreCase)) is { } sel)
            {
                var line = new Border { Height = 1, Background = C("Line"), Margin = M(0, 14, 0, 12) };
                wardrobeBody.Children.Add(line);
                var sTitle = T(sel.Piece.Name, 15, "Text", true);
                sTitle.TextTrimming = TextTrimming.CharacterEllipsis;
                sTitle.ToolTip = sel.Piece.Input.RelativePath;
                AutomationProperties.SetAutomationId(sTitle, "WardrobeSelName");
                wardrobeBody.Children.Add(Gap(sTitle, 9, 0, 9, 4));

                if (sel.Piece.State == PieceState.Strange)
                {
                    wardrobeBody.Children.Add(Gap(T(L("Icono ajeno · no se toca", "Custom icon · untouched", "外部图标 · 保持不变"), 12, "Muted"), 9, 2, 9, 0));
                }
                else if (sel.Piece.State == PieceState.Blocked)
                {
                    string reason = sel.Piece.Target.Error != null ? (vm.Language.Error(sel.Piece.Target.Error) ?? sel.Piece.Target.Error) : L("No disponible", "Unavailable", "不可更改");
                    var rt = T(reason, 12, "Muted"); rt.TextWrapping = TextWrapping.Wrap;
                    wardrobeBody.Children.Add(Gap(rt, 9, 2, 9, 0));
                }
                else
                {
                    bool excluded = wardrobeWithout.Contains(sel.Piece.Input.RelativePath);
                    bool canExclude = sel.Piece.State == PieceState.Free || (sel.Piece.State == PieceState.Ours && wardrobeRestyle);
                    if (canExclude)
                    {
                        wardrobeBody.Children.Add(SwitchRow(
                            L("Dejar como está", "Leave as is", "保持原样"),
                            "WardrobeExclude",
                            L("No cambia esta carpeta al aplicar", "Skips this folder when applying", "应用时跳过此文件夹"),
                            null,
                            excluded,
                            !busy,
                            null,
                            _ => ToggleWardrobeExclude(sel.Piece.Input.RelativePath)));
                    }

                    else wardrobeBody.Children.Add(Gap(T(L("Ya la vestiste tú", "You dressed it already", "你已装扮过"), 12, "Muted"), 9, 2, 9, 0));

                    var row = H();
                    if (sel.Piece.State == PieceState.Free && !excluded)
                    {
                        var altBtn = SideButton(L("Otra propuesta", "Another", "换一个"), "WardrobeAltOne", () => ShuffleWardrobeOne(sel.Piece.Input.RelativePath), 34);
                        altBtn.Margin = M(0, 0, 8, 0);
                        row.Children.Add(altBtn);
                    }
                    var openDesign = sel.Design ?? sel.Piece.Own;
                    if (openDesign != null)
                    {
                        var studioBtn = SideButton(L("Al Estudio", "To Studio", "去工作室"), "WardrobeToStudio", () =>
                        {
                            vm.Edit(openDesign);
                            Navigate(3);
                        }, 34);
                        row.Children.Add(studioBtn);
                    }
                    if (row.Children.Count > 0) wardrobeBody.Children.Add(Gap(row, 9, 10, 9, 0));
                }
            }
        }

        // Foot words & buttons
        wardrobeButtons.Clear();
        wardrobeWords.Text = wardrobeLastSaid ?? "";

        // What has been put can be taken off for as long as nothing else is being decided.
        if (wardrobeLastBatch is { } batch && !wardrobeAsking)
        {
            var undoBtn = SideButton(L("Devolverlas", "Put them back", "全部还原"), "WardrobeUndo", () => _ = UndoWardrobeBatch(batch));
            wardrobeButtons.Children.Add(undoBtn);
        }

        // While another folder is read, what is known is still of the one before.
        if (active == 0 || wardrobeReading) return;

        string verb = active == 1 ? L("Vestir 1 carpeta", "Dress 1 folder", "装扮 1 个文件夹") : L($"Vestir {active} carpetas", $"Dress {active} folders", $"装扮 {active} 个文件夹");

        if (wardrobeAsking)
        {
            wardrobeWords.Text = active == 1
                ? L("¿Seguro? Se vestirá 1 carpeta. Podrás devolverla exacta.", "Are you sure? 1 folder will be dressed. You can put it back exactly.", "确定吗？将装扮 1 个文件夹，之后可精确还原。")
                : L($"¿Seguro? Se vestirán {active} carpetas. Podrás devolverlas exactas.", $"Are you sure? {active} folders will be dressed. You can put them back exactly.", $"确定吗？将装扮 {active} 个文件夹，之后可精确还原。");
            var no = SideButton(L("Cancelar", "Cancel", "取消"), "WardrobeCancel", () => { wardrobeAsking = false; RefreshWardrobeInspector(); wardrobeButtons.Main?.Focus(); });
            var yes = GoButton(L("Sí, vestir", "Yes, dress", "确定装扮"), "WardrobeGo", () => _ = ApplyWardrobe());
            wardrobeButtons.Children.Add(no);
            wardrobeButtons.Children.Add(yes);
            wardrobeButtons.Main = yes;
            no.Focus();
            return;
        }

        var go = GoButton(verb, "WardrobeGo", () => { wardrobeAsking = true; wardrobeLastSaid = null; RefreshWardrobeInspector(); });
        go.ToolTip = L("Aplica este estilo a las carpetas mostradas", "Applies this style to the shown folders", "将此样式应用到显示的文件夹");
        wardrobeButtons.Children.Add(go);
        wardrobeButtons.Main = go;
    }

    async Task ApplyWardrobe()
    {
        if (busy || wardrobeReading || wardrobeFittings.Count == 0 || wardrobeRoot == null) return;
        var fittings = wardrobeFittings.ToArray();
        string root = wardrobeRoot;
        wardrobeAsking = false;
        var token = Begin(L("Vistiendo carpetas…", "Dressing folders…", "正在装扮文件夹…"), out var bar);
        WardrobeReady = false;
        string said;
        Guid? batch = null;
        try
        {
            var (madeBatch, done) = await Wardrobe.Put(vm, fittings, new Progress<ProgressInfo>(p =>
            {
                bar.IsIndeterminate = false;
                bar.Maximum = Math.Max(1, p.Count);
                bar.Value = p.Done;
            }), token);
            int ok = done.Count(o => o.Error == null);
            // One left halfway can be put back too.
            if (ok > 0 || vm.Engine.Unfinished(madeBatch).Count > 0) batch = madeBatch;
            var bad = done.Where(o => o.Error != null).ToArray();
            said = token.IsCancellationRequested
                ? ok == 0 ? L("Cancelado. No se ha cambiado nada.", "Cancelled. Nothing has changed.", "已取消，未做任何更改。") : ok == 1 ? L("Cancelado con 1 carpeta vestida.", "Cancelled with 1 folder dressed.", "已取消，已装扮 1 个文件夹。") : L($"Cancelado con {ok} carpetas vestidas.", $"Cancelled with {ok} folders dressed.", $"已取消，已装扮 {ok} 个文件夹。")
                : bad.Length > 0
                    ? (ok == 1 ? L("1 carpeta vestida. ", "1 folder dressed. ", "已装扮 1 个文件夹。") : L($"{ok} carpetas vestidas. ", $"{ok} folders dressed. ", $"已装扮 {ok} 个文件夹。")) + L("No se ha podido con ", "Not possible with ", "未能更改：")
                      + string.Join(" · ", bad.Take(3).Select(b => $"{Path.GetFileName(b.Folder)}: {vm.Language.Error(b.Error)}"))
                    : ok == 1
                        ? L("Hecho. 1 carpeta vestida.", "Done. 1 folder dressed.", "完成，已装扮 1 个文件夹。")
                        : L($"Hecho. {ok} carpetas vestidas.", $"Done. {ok} folders dressed.", $"完成，已装扮 {ok} 个文件夹。");
        }
        catch (OperationCanceledException)
        {
            said = L("Cancelado.", "Cancelled.", "已取消。");
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            said = vm.Language.Friendly(ex);
        }
        finally { End(); }

        if (!WardrobeOpen) return;
        // If nothing was put, the way back is still that of the last time.
        if (batch != null) wardrobeLastBatch = batch;
        wardrobeLastSaid = said;
        await LoadWardrobe(root, resetOptions: false);
        wardrobeLastSaid = said;
        RefreshWardrobeInspector();
    }

    async Task UndoWardrobeBatch(Guid batch)
    {
        if (busy || wardrobeRoot == null) return;
        string root = wardrobeRoot;
        var token = Begin(L("Devolviendo carpetas…", "Putting folders back…", "正在还原文件夹…"), out _);
        WardrobeReady = false;
        string said;
        bool back = false;
        try
        {
            var errors = await Task.Run(() => Wardrobe.TakeOff(vm, batch, token));
            back = errors.Count == 0 && !token.IsCancellationRequested;
            said = token.IsCancellationRequested ? L("Has parado. Las que faltan se pueden devolver.", "You stopped. The rest can still be put back.", "已停止，其余仍可还原。")
                : errors.Count == 0
                ? L("Devueltas como estaban.", "Put back as they were.", "已全部还原。")
                : L("No se ha podido con ", "Not possible with ", "未能还原：")
                  + string.Join(" · ", errors.Take(3).Select(e => $"{Path.GetFileName(e.Folder)}: {vm.Language.Error(e.Error)}"));
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            said = vm.Language.Friendly(ex);
        }
        finally { End(); }

        if (!WardrobeOpen) return;
        if (back) wardrobeLastBatch = null;
        wardrobeLastSaid = said;
        await LoadWardrobe(root, resetOptions: false);
        wardrobeLastSaid = said;
        RefreshWardrobeInspector();
    }
}
