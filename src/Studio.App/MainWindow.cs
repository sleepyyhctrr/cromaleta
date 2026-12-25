using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shell;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.Art;
using Studio.Core;
using System.IO;
using Microsoft.Win32;
using Studio.App.Platform;
using KeyCode = System.Windows.Input.Key;

namespace Studio.App;

internal partial class MainWindow : Window
{
    readonly Workspace vm;
    Design D => vm.Current;
    UiLanguage Lang => vm.Language;
    string L(string es, string en, string? zh = null) => Lang.Tr(es, en, zh);
    string L(Told es, Told en) => Lang.Tr(es, en);
    string L(Told es, Told en, Told zh) => Lang.Tr(es, en, zh);
    string[] Pages => Lang.Labels(["Inicio", "Mis carpetas", "Biblioteca", "Estudio de diseño", "Presets", "Reglas", "Máquina del tiempo", "Ajustes", "Máquina del tiempo", "Ideas", "Vestir todo"], ["Home", "My folders", "Library", "Design studio", "Presets", "Rules", "Time machine", "Settings", "Time machine", "Ideas", "Dress all"]);
    static readonly string[] glyphs = ["\uE80F", "\uE8B7", "\uE8F1", "\uE790", "\uE74E", "\uE945", "\uE81C", "\uE713", "\uE81C", "\uE928", "\uE771"];
    int page = 2, collection = -1;
    bool stars = false;
    string search = "";
    Border rail = new(), hoverRail = new(), center = new(), inspector = new(), superDock = new(), overlay = new(), toast = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(4) };
    readonly DispatcherTimer hoverHide = new() { Interval = TimeSpan.FromMilliseconds(120) };
    ColumnDefinition inspectorColumn = new();
    ScrollViewer? previewScroll;
    GalleryPanel? gallery;
    TextBox? searchBox;
    TextBlock? total;
    Image? dockArt;
    TextBlock? dockTitle, dockDestLabel, dockApplyLabel;
    Button? dockApplyBtn;
    readonly Dictionary<Design, Button> tiles = [];
    readonly Dictionary<Design, Border> marks = [];
    CancellationTokenSource? active;
    bool busy => active != null;
    static readonly string[] Collections = [.. Catalog.All.Select(d => d.Collection).Distinct()
        .OrderBy(c => c == "Tactile" ? 0 : c == "Craft" ? 1 : c == "Elemental" ? 2 : 3)];
    string[] Selected => vm.Folders.Where(vm.Checked.Contains).ToArray();
    bool HasAssignments => vm.Assigned.Count > 0 && vm.Checked.Overlaps(vm.Assigned.Keys);
    TextBlock? railCount;
    Action? syncDockToggle;

    public MainWindow(Workspace model)
    {
        vm = model;
        if (vm.Prefs.StartAtHome) page = 0;
        if (page == 0) WarmHome();
        Title = "Cromaleta";
        // The program already has this icon. Reading all its sizes can wait until there is something to see.
        ContentRendered += (_, _) => Icon ??= App.Logo;
        FontSize = 13;
        MinWidth = 980; MinHeight = 640;
        Width = Math.Min(1376, SystemParameters.WorkArea.Width * .94);
        Height = Math.Min(876, SystemParameters.WorkArea.Height * .94);
        if (SystemParameters.WorkArea.Width < MinWidth || SystemParameters.WorkArea.Height < MinHeight)
        {
            MinWidth = Math.Min(960, SystemParameters.WorkArea.Width);
            MinHeight = Math.Min(600, SystemParameters.WorkArea.Height);
        }
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(5),
            UseAeroCaptionButtons = false,
            CornerRadius = new CornerRadius(0)
        });
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        AllowDrop = true;
        PreviewDragOver += (_, e) => { e.Effects = !busy && (e.Data.GetDataPresent(DataFormats.FileDrop) || HoldsPhoto(e.Data)) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        PreviewDragEnter += (_, e) => ShowLanding(!busy && !overlay.IsVisible && HoldsPhoto(e.Data));
        PreviewDragLeave += (_, e) => { var at = e.GetPosition(this); if (at.X <= 0 || at.Y <= 0 || at.X >= ActualWidth || at.Y >= ActualHeight) ShowLanding(false); };
        Drop += (_, e) =>
        {
            ShowLanding(false);
            if (busy || overlay.IsVisible || TakePhotos(e.Data)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
            if (page == WardrobePage && paths.Length == 1 && Directory.Exists(paths[0])) { _ = LoadWardrobe(paths[0], resetOptions: true); return; }
            if (paths.Length == 1 && File.Exists(paths[0])) Import(paths[0]);
            else AddFolders(paths);
        };
        Closing += (_, e) => { if (busy) { active!.Cancel(); e.Cancel = true; } };
        SystemEvents.UserPreferenceChanged += SystemPreferencesChanged;
        // Closing the window is also leaving the page: what was being edited is kept and its clocks stop.
        Closed += (_, _) => { SystemEvents.UserPreferenceChanged -= SystemPreferencesChanged; leavePage?.Invoke(); leavePage = null; photoTurn++; };
        PreviewKeyDown += Shortcuts;
        StateChanged += (_, _) => { if (Content is Grid grid) grid.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0); };
        SourceInitialized += (_, _) => Frame();
        sharpen.Tick += (_, _) =>
        {
            sharpen.Stop();
            if (InStudio && canvasPreview != null && cancelGesture == null)
                canvasPreview.Source = Painter.Draw(D, StudioResolution);
        };
        timer.Tick += (_, _) => { timer.Stop(); toast.Visibility = Visibility.Collapsed; };
        hoverHide.Tick += (_, _) =>
        {
            hoverHide.Stop();
            if (!rail.IsMouseOver && !hoverRail.IsMouseOver) hoverRail.Visibility = Visibility.Collapsed;
        };
        Design last = D;
        vm.PropertyChanged += (_, _) =>
        {
            bool colorChanged = last.Color != D.Color;
            if (InAtelier && last.Shape != D.Shape && canvasPreview != null && cancelGesture == null)
                Motion.Select(canvasPreview);
            if (colorChanged) RefreshPreviewLight(ColorsEx.Parse(D.Color));
            UpdateSelection();
            var preview = InStudio ? StudioPreview() : Painter.Draw(D, 256);
            if (canvasPreview != null) canvasPreview.Source = preview;
            refreshCanvas?.Invoke();
            refreshStrip?.Invoke();
            foreach (var sample in samples) sample.Source = Painter.Draw(D, (int)sample.Width);
            var previous = inspectorArt?.Source;
            foreach (var (icon, label) in sharedRows)
            {
                icon.Source = preview;
                label.Text = Lang.Title(D);
            }
            UpdateInspector(preview);
            UpdateSuperDock(preview);
            if (previous != null && ghostArt != null && (last.Color != D.Color || last.End != D.End || last.Middle != D.Middle ||
                last.Ink != D.Ink || last.Symbol != D.Symbol || last.Shape != D.Shape || last.Finish != D.Finish ||
                last.Texture != D.Texture || last.Image != D.Image || last.GlyphStyle != D.GlyphStyle))
                Motion.Blend(ghostArt, previous);
            last = D;
            if (page == 0) BuildHome();
        };
        RefreshAll();
        Loaded += (_, _) =>
        {
            if (vm.RecoveryMessage != null) Alert(vm.RecoveryMessage, true);
            // A change that was cut short is offered to be taken back at once.
            if (vm.Engine.History.List().Where(e => e.State is Phase.Pending or Phase.Restoring).ToArray() is { Length: > 0 } halfway)
                Restore([.. halfway.Select(e => e with { Folder = vm.Engine.Locate(e) ?? e.Folder })], L("Un cambio quedó a medias", "A change was cut short", "有更改未完成"));
        };
    }

    Border PreviewLight(double radius)
    {
        var preview = new Border
        {
            IsHitTestVisible = false, CornerRadius = new CornerRadius(radius),
            BorderThickness = new Thickness(1)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(preview, "PreviewLight");
        Appearance.LightPreview(preview, ColorsEx.Parse(D.Color), vm.Prefs.LiveChroma);
        return preview;
    }

    internal void RefreshPreviewLight(Color color)
    {
        if (stageAura != null) Appearance.LightPreview(stageAura, color, vm.Prefs.LiveChroma);
        if (editorAura != null) Appearance.LightPreview(editorAura, color, vm.Prefs.LiveChroma);
    }

    void Frame() => WindowFrame.Apply(this, App.Dark);

    // Windows high contrast can be toggled while the window is open. The saved
    // theme and accent stay untouched; only the system palette is reapplied.
    void SystemPreferencesChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            bool changed = Appearance.SyncHighContrast();
            if (changed && IsLoaded) RefreshAppearance();
        });
    }

    void ToggleStudioFloating() => TogglePreference(vm.Prefs.StudioFloating, value => vm.Prefs.StudioFloating = value);
    void ToggleSuperDock() => TogglePreference(vm.Prefs.SuperDock, value => vm.Prefs.SuperDock = value);
    void ToggleHoverSidebar() => TogglePreference(vm.Prefs.HoverSidebar, value => vm.Prefs.HoverSidebar = value);
    void ToggleLiveChroma() => TogglePreference(vm.Prefs.LiveChroma, value => vm.Prefs.LiveChroma = value);

    void TogglePreference(bool previous, Action<bool> assign)
    {
        SavePreference(previous, !previous, assign);
        RefreshAppearance();
    }

    // What could not be saved is not left changed in memory either.
    void SavePreference(bool previous, bool next, Action<bool> assign)
    {
        assign(next);
        try { vm.Save(); }
        catch { assign(previous); throw; }
    }

    void RefreshAppearance()
    {
        var offset = (center.Child as ScrollViewer)?.VerticalOffset;
        RefreshAll();
        if (offset.HasValue && center.Child is ScrollViewer scroll) scroll.ScrollToVerticalOffset(offset.Value);
    }

    public void RefreshAll()
    {
        closeViewer?.Invoke();
        UiFonts.Dress(this, vm.Language);
        Frame();
        bool floating = vm.Prefs.StudioFloating;
        bool dockMode = vm.Prefs.SuperDock;
        Background = C("Rail");
        Foreground = C("Text");
        var root = new Grid { Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0), Background = Background };
        var shellHost = new Grid();
        var layout = new Grid { Margin = floating ? M(10, 2, 10, 10) : M(0, 2, 10, 10) };
        bool compactHeight = ActualHeight is > 0 and <= 730;
        double railWidth = floating ? 60 : (ActualWidth is > 0 and < 1140 ? 176 : 200);
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(railWidth) });
        layout.ColumnDefinitions.Add(new ColumnDefinition());
        layout.ColumnDefinitions.Add(inspectorColumn = new ColumnDefinition());

        rail = Box(null, floating ? "Panel" : "Rail", 0, floating, floating ? 16 : 0);
        if (!floating) rail.BorderThickness = new Thickness(0);
        else rail.Margin = M(0, 0, 10, 0);

        center = Box(null, BlackCanvas ? "Rail" : "Canvas", 0, false, Orbit ? 16 : 0);
        inspector = Box(null, "Panel", 0, false, Orbit ? 16 : 0);
        rail.BorderThickness = new Thickness(0);
        if (!Orbit)
        {
            rail.Background = C("Rail");
            layout.Margin = M(4, 0, 0, 0);
        }
        Grid.SetColumn(center, 1); Grid.SetColumn(inspector, 2);
        layout.Children.Add(rail); layout.Children.Add(center); layout.Children.Add(inspector);

        // Elevated floating sidebar drawer when hovering over compact rail (zero layout shift on the icon grid!)
        hoverRail = Box(null, "Panel", 0, true, 14);
        hoverRail.HorizontalAlignment = HorizontalAlignment.Left;
        hoverRail.VerticalAlignment = VerticalAlignment.Stretch;
        hoverRail.Margin = M(8, 0, 0, 8);
        hoverRail.Width = 206;
        hoverRail.Visibility = Visibility.Collapsed;
        hoverRail.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 4, Opacity = App.Dark ? 0.45 : 0.16, Color = Colors.Black };
        Panel.SetZIndex(hoverRail, 20);
        if (floating && vm.Prefs.HoverSidebar)
        {
            rail.MouseEnter += (_, _) =>
            {
                hoverHide.Stop();
                if (hoverRail.Visibility != Visibility.Visible)
                {
                    hoverRail.Child = BuildRailContent(false);
                    hoverRail.Width = 64;
                    hoverRail.Visibility = Visibility.Visible;
                    Motion.SlideWidth(hoverRail, 206, 175);
                }
            };
            rail.MouseLeave += (_, _) => { hoverHide.Stop(); hoverHide.Start(); };
            hoverRail.MouseEnter += (_, _) => hoverHide.Stop();
            hoverRail.MouseLeave += (_, _) => { hoverHide.Stop(); hoverHide.Start(); };
        }

        shellHost.Children.Add(layout);
        shellHost.Children.Add(hoverRail);

        // Configurable floating Super Dock at bottom center when SuperDock is enabled
        superDock = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = M(14, 0, 14, 16),
            Visibility = dockMode ? Visibility.Visible : Visibility.Collapsed
        };
        Panel.SetZIndex(superDock, 15);
        shellHost.Children.Add(superDock);

        layout.SizeChanged += (_, _) =>
        {
            if (!vm.Prefs.StudioFloating)
                layout.ColumnDefinitions[0].Width = new GridLength(ActualWidth < 1140 ? 176 : 200);
            LayoutInspector();
            if (overlay.Child is FrameworkElement card && !busy && closeViewer == null) card.MaxHeight = Math.Max(340, ActualHeight - 60);
            bool narrow = ActualHeight <= 730;
            if (compactHeight != narrow) { compactHeight = narrow; BuildRail(); }
            if (inspectorKey != InspectorSignature() && inspector.IsVisible) BuildInspector();
        };
        var body = new DockPanel();
        body.Children.Add(Docked(TitleBar(), Dock.Top));
        body.Children.Add(shellHost);
        root.Children.Add(body);
        // Windows can change its theme halfway through a job. Its progress and its Cancel button stay.
        var working = busy ? overlay.Child : null;
        if (working != null) overlay.Child = null;
        overlay = new Border { Background = new SolidColorBrush(Color.FromArgb(155, 5, 6, 14)), Child = working,
            Visibility = working != null ? Visibility.Visible : Visibility.Collapsed };
        root.Children.Add(overlay);
        toast = Box(null, "Panel", 13, true, 12);
        toast.HorizontalAlignment = HorizontalAlignment.Center;
        toast.VerticalAlignment = VerticalAlignment.Bottom;
        toast.Visibility = Visibility.Collapsed;
        toast.Margin = M(10, 0, 10, dockMode ? 88 : 132);
        toast.MaxWidth = 640;
        toast.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Opacity = App.Dark ? 0.42 : 0.14, Color = Colors.Black };
        root.Children.Add(toast);
        Content = root;
        inspectorKey = null; inspectorArt = null; inspectorUndo = null; inspectorRedo = null; stageAura = null;
        dockArt = null; dockTitle = null; dockDestLabel = null; dockApplyLabel = null; dockApplyBtn = null;
        BuildRail();
        BuildPage();
        BuildInspector();
        BuildSuperDock();
    }

    UIElement TitleBar()
    {
        // Preserve the official Cromaleta 3D brand logo!
        var brand = H(new Image { Source = App.CompactLogo, Width = 30, Height = 30 }, Gap(T("Cromaleta", 14.5, "Text", true), 9));

        // Clean centered command trigger (eliminates redundant sidebar search bar)
        var cmdBtn = B(Split(H(I("\uE721", 13, "Muted"), Gap(T(L("Comandos rápidos…", "Quick commands…"), 12, "Muted"), 7)),
            Gap(Box(T("Ctrl K", 11, "Muted"), "Canvas", 3, true, 5), 8)), Commands, L("Comandos", "Commands") + " · Ctrl K", "Field");
        cmdBtn.Height = 30; cmdBtn.Width = 252; cmdBtn.Padding = M(10, 0, 6, 0); cmdBtn.BorderBrush = C("Line");
        cmdBtn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        cmdBtn.HorizontalAlignment = HorizontalAlignment.Center;

        Button Caption(string glyph, string title, Action run)
        {
            var b = B(I(glyph, 11), run, title);
            b.Width = 36; b.Height = 29; b.Padding = new Thickness(0);
            return b;
        }

        static UIElement VecIcon(string pathData, string color) => new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(pathData),
            Stroke = C(color),
            StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Stretch = Stretch.Uniform,
            Width = 14,
            Height = 14
        };

        // Small browser-style top-right Compact / Studio Floating button + Super Dock + Quick UI popover
        var compactBtn = B(VecIcon("M3,4 H21 V20 H3 Z M9,4 V20", vm.Prefs.StudioFloating ? "Accent" : "Muted"), ToggleStudioFloating,
            L("Modo compacto (Studio Floating) · Ctrl B", "Compact mode (Studio Floating) · Ctrl B"),
            vm.Prefs.StudioFloating ? "ActivePill" : null);
        compactBtn.Width = 30; compactBtn.Height = 28; compactBtn.Padding = new Thickness(0);

        var dockBtn = B("", () => { if (InStudio) ToggleSmartDock(); else ToggleSuperDock(); });
        dockBtn.Width = 30; dockBtn.Height = 28; dockBtn.Padding = new Thickness(0);
        syncDockToggle = () =>
        {
            bool on = InStudio ? vm.Prefs.SmartDock : vm.Prefs.SuperDock;
            string label = InStudio ? L("Dock inteligente", "Smart Dock", "智能工具栏") : L("Super Dock flotante", "Floating Super Dock");
            dockBtn.Content = VecIcon("M3,4 H21 V20 H3 Z M7,16 H17", on ? "Accent" : "Muted");
            dockBtn.Background = on ? C("ActivePill") : Brushes.Transparent;
            dockBtn.BorderBrush = Brushes.Transparent;
            dockBtn.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(dockBtn, label);
        };

        var uiBtn = BuildQuickUiButton();

        var max = Caption("\uE922", L("Maximizar", "Maximize"), ToggleMax);
        void Sync()
        {
            bool maximized = WindowState == WindowState.Maximized;
            max.Content = I(maximized ? "\uE923" : "\uE922", 11);
            string label = maximized ? L("Restaurar ventana", "Restore window") : L("Maximizar", "Maximize");
            max.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(max, label);
        }
        EventHandler state = (_, _) => Sync();
        max.Loaded += (_, _) => { StateChanged += state; Sync(); };
        max.Unloaded += (_, _) => StateChanged -= state;
        var close = Caption("\uE8BB", L("Cerrar", "Close"), Close);
        close.MouseEnter += (_, _) =>
        {
            close.Background = Appearance.IsHighContrast ? C("Accent") : C("#C63448");
            ((TextBlock)close.Content).Foreground = Appearance.IsHighContrast ? C("CtaFg") : Brushes.White;
        };
        close.MouseLeave += (_, _) => { close.Background = Brushes.Transparent; ((TextBlock)close.Content).Foreground = C("Text"); };

        var sep = new Border { Width = 1, Height = 15, Background = C("Line"), Margin = M(6, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
        var controls = H(UpdateBadge(), compactBtn, Gap(dockBtn, 2), Gap(uiBtn, 2), sep,
            Caption("\uE921", L("Minimizar", "Minimize"), () => WindowState = WindowState.Minimized), max, close);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        brand.Children.Add(Gap(LayoutMenu(), 12));
        var leftWrap = Gap(brand, 14); leftWrap.HorizontalAlignment = HorizontalAlignment.Left;
        var rightWrap = Gap(controls, 0, 0, 8); rightWrap.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(leftWrap, 0); Grid.SetColumn(cmdBtn, 1); Grid.SetColumn(rightWrap, 2);
        grid.Children.Add(leftWrap); grid.Children.Add(cmdBtn); grid.Children.Add(rightWrap);

        var border = Box(grid, "Rail", 0, false, 0);
        border.Height = 46;
        border.BorderThickness = M(0, 0, 0, vm.Prefs.StudioFloating ? 0 : 1);
        border.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) ToggleMax(); else if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        return border;
    }

    Button BuildQuickUiButton()
    {
        var btn = B(I("\uE9E9", 13.5, "Muted"), () => { }, L("Ajustes rápidos de UI", "Quick UI settings"));
        btn.Width = 30; btn.Height = 28; btn.Padding = new Thickness(0);
        var popup = new Popup
        {
            PopupAnimation = Motion.Enabled ? PopupAnimation.Fade : PopupAnimation.None,
            PlacementTarget = btn,
            Placement = PlacementMode.Bottom,
            HorizontalOffset = -262,
            VerticalOffset = 6,
            AllowsTransparency = true,
            StaysOpen = false
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(btn, "QuickAppearance");
        btn.Click += (_, _) =>
        {
            var stack = Stack();
            stack.Children.Add(Gap(T(L("Tema y superficie", "Theme & surface"), 12, "Muted", true), 0, 0, 0, 8));
            stack.Children.Add(Gap(ThemePicker(() => popup.IsOpen = false), 0, 0, 0, 10));
            stack.Children.Add(T(L("Color temático", "Accent color"), 12, "Muted", true));
            stack.Children.Add(Gap(AccentPicker(() => popup.IsOpen = false), 0, 5, 0, 8));
            stack.Children.Add(WorkspaceSwitches(() => popup.IsOpen = false));
            var card = Box(stack, "Panel", 14, true, 13);
            card.Width = 318;
            card.Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Opacity = App.Dark ? 0.45 : 0.16, Color = Colors.Black };
            card.PreviewKeyDown += (_, e) => { if (e.Key == KeyCode.Escape) popup.IsOpen = false; };
            popup.Child = card;
            popup.IsOpen = true;
        };
        return btn;
    }

    void ToggleMax() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void RefreshCount()
    {
        if (railCount == null) return;
        railCount.Text = vm.Checked.Count.ToString();
        railCount.Visibility = vm.Checked.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    UIElement BuildRailContent(bool iconOnly)
    {
        var countLabel = Count(vm.Checked.Count);
        countLabel.Visibility = vm.Checked.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!iconOnly) railCount = countLabel;

        var dock = new DockPanel { Margin = iconOnly ? M(6, 10, 6, 10) : M(11, 14, 11, 12) };
        bool narrowRail = !iconOnly && ActualWidth is > 0 and < 1140;
        Button Nav(int index)
        {
            bool on = index == page || index == 1 && page is WardrobePage or RulesPage;
            var iconColor = on ? "Accent" : "Muted";
            var textColor = on ? "Accent" : "Muted";
            object content;
            if (iconOnly)
            {
                content = I(glyphs[index], 16, iconColor);
            }
            else
            {
                var row = H(I(glyphs[index], 16, iconColor), Gap(T(Pages[index], narrowRail ? 13 : 13.5, textColor, on), narrowRail ? 6 : 10));
                content = index == 1 ? Split(row, countLabel) : row;
            }
            var b = B(content, () => { hoverRail.Visibility = Visibility.Collapsed; Navigate(index); }, Pages[index], on ? "ActivePill" : null);
            b.HorizontalContentAlignment = iconOnly ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            b.Height = 38;
            b.Margin = M(0, 1.5, 0, 1.5);
            b.Padding = iconOnly ? new Thickness(0) : narrowRail ? M(5, 4, 2, 4) : M(11, 4, 8, 4);
            return b;
        }
        var nav = Stack();
        foreach (int i in new[] { 0, 1, 2, 3, 4, ImagePage, TimePage })
        {
            if (!iconOnly && (i == 0 || i == 2 || i == TimePage))
                nav.Children.Add(Gap(T(i == 0 ? L("Espacio", "Workspace") : i == 2 ? L("Crear", "Create") : L("Gestión", "Manage"), 11.5, "Quiet", true), 11, i == 0 ? 4 : 15, 0, 5));
            nav.Children.Add(Nav(i));
        }
        var bottom = Stack(Nav(7));
        if (iconOnly)
        {
            var addMini = B(I("\uE8E5", 16, "Accent"), PickFolders, L("Elegir carpetas", "Choose folders"), "Field");
            addMini.Height = 36; addMini.Padding = new Thickness(0); addMini.BorderBrush = C("Line");
            bottom.Children.Insert(0, Gap(addMini, 0, 0, 0, 6));
        }
        else if (ActualHeight > 730 || ActualHeight == 0)
        {
            var prompt = Body(L("Suelta carpetas aquí o elige desde el equipo.", "Drop folders here or browse your computer."));
            prompt.TextAlignment = TextAlignment.Center;
            prompt.FontSize = 12;
            var add = B(Stack(Gap(I("\uE8E5", 17, "Accent"), 0, 1, 0, 7), prompt), PickFolders, L("Elegir carpetas", "Choose folders"), "Field");
            add.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            add.BorderBrush = C("Line"); add.Padding = new Thickness(12);
            bottom.Children.Insert(0, Gap(add, 1, 0, 1, 10));
        }
        dock.Children.Add(Docked(bottom, Dock.Bottom));
        dock.Children.Add(Scroll(nav));
        return dock;
    }

    void BuildRail()
    {
        bool iconOnly = vm.Prefs.StudioFloating;
        rail.Child = BuildRailContent(iconOnly);
        if (hoverRail.Visibility == Visibility.Visible) hoverRail.Child = BuildRailContent(false);
    }

    void BuildSuperDock()
    {
        if (!vm.Prefs.SuperDock) { superDock.Child = null; return; }
        dockArt = Pic(Painter.Draw(D, 128), 34);
        dockTitle = T(Lang.Title(D), 13, "Text", true);
        dockTitle.MaxWidth = 148;
        var swatchBar = H();
        foreach (var hex in Swatches.Take(5))
        {
            var sw = B(Swatch(hex, 16), () => Edit(D with
            {
                Color = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.White, .26)),
                End = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.Black, .20)),
                Middle = null
            }), hex);
            sw.Padding = new Thickness(3);
            swatchBar.Children.Add(sw);
        }
        var compareBtn = Key("\uE740", L("Comparar y ver tamaños", "Compare and view sizes"), Compare);
        dockDestLabel = T("", 12, "Muted", true); dockDestLabel.MaxWidth = 120;
        var destBtn = B(H(I("\uE8B7", 14, "Accent"), Gap(dockDestLabel, 6)),
            () => { if (vm.Checked.Count == 0) PickFolders(); else Navigate(1); }, L("Elegir carpetas", "Choose folders"), "Field");
        destBtn.Height = 33; destBtn.Padding = M(10, 0, 10, 0); destBtn.BorderBrush = C("Line");

        dockApplyBtn = ActionButton("", "\uE73E", () => { if (vm.Checked.Count == 0) PickFolders(); else Apply(false); }, true, out dockApplyLabel);
        dockApplyBtn.Height = 34; dockApplyBtn.Padding = M(14, 0, 14, 0);

        var row = H(dockArt, Gap(dockTitle, 10, 0, 12), swatchBar, Gap(compareBtn, 6, 0, 6), destBtn, Gap(dockApplyBtn, 8));
        var card = Box(row, "Panel", 8, true, 16);
        card.Padding = M(12, 7, 10, 7);
        card.Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 6, Opacity = App.Dark ? 0.50 : 0.16, Color = Colors.Black };
        superDock.Child = card;
        SyncSuperDockDestination();
    }

    void UpdateSuperDock(BitmapSource preview)
    {
        if (dockArt != null) dockArt.Source = preview;
        if (dockTitle != null) dockTitle.Text = Lang.Title(D);
    }

    void SyncSuperDockDestination()
    {
        if (dockDestLabel == null || dockApplyBtn == null || dockApplyLabel == null) return;
        int n = vm.Checked.Count;
        string? single = n == 1 ? vm.Checked.First() : null;
        dockDestLabel.Text = n == 0 ? L("Elegir carpetas", "Choose folders") : single != null ? Path.GetFileName(single) : L($"{n} carpetas", $"{n} folders", $"{n} 个文件夹");
        string action = n == 0
            ? (page == 2 ? L("Elegir carpeta para aplicar", "Choose folder to apply", "选择要应用的文件夹") : L("Aplicar a carpeta", "Apply to folder"))
            : L("Aplicar cambios", "Apply changes");
        dockApplyLabel.Text = action;
        System.Windows.Automation.AutomationProperties.SetName(dockApplyBtn, action);
        dockApplyBtn.ToolTip = action;
    }

    internal void Navigate(int index)
    {
        if (page == 3 && index != 3) { RememberDesign(); LeavePhoto(); }
        page = index;
        search = "";
        if (index == 2) { collection = -1; stars = false; }
        BuildRail(); BuildPage(); RefreshDestination();
        if (page is 2 or 4 && center.Child is DockPanel library) Motion.Enter(library.Children[0], 4);
        else if (center.Child is ScrollViewer { Content: StackPanel { Children.Count: > 0 } content }) Motion.Enter(content.Children[0]);
    }

    /// <summary>The exit code when a page fails in the package test: 100 plus the page, or 200 plus the studio tool.</summary>
    internal int PageTestCode { get; private set; } = 100;
    internal async Task OpenEveryPage()
    {
        async Task Settle()
        {
            UpdateLayout();
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
        }
        for (int i = 0; i < Pages.Length; i++)
        {
            PageTestCode = 100 + i;
            Navigate(i);
            await Settle();
        }
        Navigate(3);
        for (int tool = 0; tool <= PhotoTool; tool++)
        {
            PageTestCode = 200 + tool;
            SelectTool(tool);
            await Settle();
        }
    }

    void LayoutInspector()
    {
        var show = InStudio || (!vm.Prefs.SuperDock && page is not (0 or 7 or >= TimePage) && !InGallery);
        inspector.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        inspector.Margin = InAtelier ? M(0, 6, 12, 12) : new Thickness(0);
        inspector.CornerRadius = new CornerRadius(InAtelier ? 19 : Orbit ? 16 : 0);
        inspector.BorderThickness = new Thickness(InAtelier ? 1 : 0);
        inspectorColumn.Width = new GridLength(!show ? 0 : InStudio ? (ActualWidth is > 0 and < 1140 ? 304 : Orbit ? 314 : 346)
            : ActualWidth is > 0 and < 1140 ? 282 : 318);
        center.Margin = M(0, 0, show && Orbit ? 10 : 0);
        superDock.Visibility = vm.Prefs.SuperDock && page is not (0 or 7 or >= TimePage) && !InStudio ? Visibility.Visible : Visibility.Collapsed;
    }

    void BuildPage()
    {
        leavePage?.Invoke(); leavePage = null;
        LayoutInspector();
        syncDockToggle?.Invoke();
        sharpen.Stop();
        toolsScroll = null;
        refreshCanvas = refreshStrip = cancelGesture = switchCanvasTool = null;
        if (!Atelier && studioTool == SizesTool) studioTool = 0;
        editorAura = null;
        sharedRows.Clear();
        gallery = null; previewScroll = null; highlighted = null; total = null;
        tiles.Clear(); marks.Clear(); pending.Clear(); tileEntries.Clear();
        emptyState = null; emptyTitle = null; searchBox = null; canvasPreview = null; samples.Clear();
        if (page == 0) { BuildHome(); return; }
        if (page == TimePage) { BuildTime(); return; }
        if (page == ImagePage) { BuildImage(); return; }
        if (page == WardrobePage) { BuildWardrobe(); return; }
        if (InStudio) { inspectorKey = null; BuildCanvas(); return; }
        if (page == 2 || page == 4) { BuildLibrary(); return; }
        var body = Stack();
        var heading = T(Pages[page], 26, "Text", true);
        if (page == 7) body.MaxWidth = 806;
        FrameworkElement head = page is 7 or RulesPage ? heading
            : Split(heading, HeadAction(I(glyphs[RulesPage], 15, "Muted"), Pages[RulesPage], Pages[RulesPage], "OpenRules", () => Navigate(RulesPage)));
        body.Children.Add(Gap(head, 0, 0, 0, 12));
        switch (page)
        {
            case 1: FolderPage(body); break;
            case RulesPage: Rules(body); break;
            case 7: Settings(body); break;
        }
        var scroll = Scroll(Gap(body, 24, 20, 24, vm.Prefs.SuperDock ? 116 : 26));
        if (pending.Count > 0) WatchThumbnails(scroll);
        center.Child = scroll;
    }

    public void Alert(string message, bool error = false)
    {
        var t = Body(message); t.Foreground = C("Text");
        toast.Child = Split(Gap(I(error ? "\uE7BA" : "\uE73E", 17, error ? "Danger" : "Good"), 0, 0, 10), t, Dock.Left);
        AutomationProperties.SetName(toast, message);
        toast.Visibility = Visibility.Visible; Motion.Enter(toast, 9); timer.Stop(); timer.Interval = TimeSpan.FromSeconds(error ? 8 : 3); timer.Start();
        Appearance.Announce(toast, error);
    }
    void Modal(string title, UIElement body, Action? ok = null, string? yes = null, double width = 465)
    {
        var close = Key("\uE8BB", L("Cerrar", "Close"), CloseModal);
        var dock = new DockPanel { LastChildFill = true };
        dock.Children.Add(Docked(Gap(Split(T(title, 19, "Text", true), close), 0, 0, 0, 13), Dock.Top));
        if (ok != null)
        {
            var buttons = H(B(L("Cancelar", "Cancel"), CloseModal), Gap(ActionButton(yes ?? L("Aceptar", "OK"), "\uE73E", ok, true), 9));
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            dock.Children.Add(Docked(Gap(buttons, 0, 18), Dock.Bottom));
        }
        dock.Children.Add(Scroll(body));
        var card = Box(dock, "Panel", 21, true, 16); card.Width = width; card.MaxHeight = Math.Max(360, ActualHeight - 88);
        card.VerticalAlignment = VerticalAlignment.Center; card.HorizontalAlignment = HorizontalAlignment.Center;
        card.Effect = new DropShadowEffect { BlurRadius = 32, ShadowDepth = 8, Opacity = App.Dark ? 0.55 : 0.18, Color = Colors.Black };
        overlay.Child = card; overlay.Visibility = Visibility.Visible; KeyboardNavigation.SetTabNavigation(card, KeyboardNavigationMode.Cycle);
        Motion.Enter(card, 7); close.Focus();
    }
    void CloseModal()
    {
        if (overlay.Child is not UIElement card || !card.IsEnabled) return;
        card.IsHitTestVisible = false;
        Motion.Leave(card, () => { if (overlay.Child == card) Dismiss(); });
    }
    void Dismiss() { overlay.Visibility = Visibility.Collapsed; overlay.Child = null; Focus(); }

    void Shortcuts(object sender, KeyEventArgs e)
    {
        if (HandleStudioKey(e) || ImageOpen && ImageKey(e) || PhotoKey(e)) { e.Handled = true; return; }
        if (e.Key == KeyCode.Escape)
        {
            if (busy) active!.Cancel(); else CloseModal();
            return;
        }
        if (busy || overlay.IsVisible || Keyboard.Modifiers != ModifierKeys.Control) return;
        if (Keyboard.FocusedElement is TextBox && e.Key is KeyCode.Z or KeyCode.Y) return;
        switch (e.Key)
        {
            case KeyCode.K: Commands(); break;
            case KeyCode.N: OpenNewStyledFolder(); break;
            case KeyCode.B: ToggleStudioFloating(); break;
            case KeyCode.O: PickFolders(); break;
            case KeyCode.S: SavePreset(); break;
            case KeyCode.I: Import(); break;
            case KeyCode.F: Navigate(2); searchBox?.Focus(); break;
            case KeyCode.Z: Step(false); break;
            case KeyCode.Y: Step(true); break;
            case KeyCode.P: Compare(); break;
            case KeyCode.Q: OpenQuickPaint(); break;
            case KeyCode.D when StickersOpen: DuplicateSticker(); break;
            case KeyCode.Enter: Apply(false); break;
            default: return;
        }
        e.Handled = true;
    }
    void Step(bool next)
    {
        vm.Step(next);
        if (page == 3) RebuildEditor();
    }
    void Commands()
    {
        var input = Field("", L("Buscar una acción", "Find a command"));
        var rows = Stack();
        var items = Pages.Select((label, i) => (label, "", (Action)(() => Navigate(i)))).Where((_, i) => i != 6).ToList();
        items.AddRange([(L("Nueva carpeta con diseño","New styled folder"),"Ctrl N",()=>OpenNewStyledFolder()),
            (L("Modo compacto (Studio Floating)","Compact mode (Studio Floating)"),"Ctrl B",ToggleStudioFloating),
            (L("Super Dock flotante","Floating Super Dock"),"",ToggleSuperDock),
            (L("Croma vivo","Living chroma"),"",ToggleLiveChroma),
            (L("Elegir carpetas","Choose folders"),"Ctrl O",PickFolders),(L("Importar imagen","Import image"),"Ctrl I",()=>Import()),
            (L("Guardar preset","Save preset"),"Ctrl S",SavePreset),(L("Vista previa / Explorer","Preview / Explorer"),"Ctrl P",Compare),
            (Lang.Text("Quick Paint"),"Ctrl Q",OpenQuickPaint),(L("Rueda y paletas","Wheel & palettes"),"",Palettes),
            (L("Cambiar tema global","Change global theme"),"",GlobalTheme),(L("Mis iconos","My icons"),"",OpenPersonal),(L("Auto-carátulas","Auto-covers"),"",AutoCovers),
            (L("Aplicar","Apply"),"Ctrl ↵",()=>Apply(false)),
            (L("Deshacer edición","Undo edit"),"Ctrl Z",()=>Step(false)),(L("Rehacer edición","Redo edit"),"Ctrl Y",()=>Step(true))]);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var (label, hint, act) in items.Where(i => i.Item1.Contains(input.Text, StringComparison.CurrentCultureIgnoreCase)))
            {
                var b = B(Split(T(label), T(hint, 12, "Muted")), () => { Dismiss(); act(); }, label);
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch; rows.Children.Add(b);
            }
        }
        input.TextChanged += (_, _) => Filter();
        input.KeyDown += (_, e) => { if (e.Key == KeyCode.Enter && rows.Children.Count > 0) ((Button)rows.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        Filter(); Modal(L("Comandos", "Commands"), Stack(Gap(input, 0, 0, 0, 10), rows)); input.Focus();
    }
    internal void OpenNewStyledFolder(string? parentDir = null)
    {
        if (parentDir == null)
        {
            if (Selected.Length == 1 && Directory.Exists(Selected[0])) parentDir = Selected[0];
            else
            {
                var dialog = new OpenFolderDialog { Title = L("¿Dónde quieres crear la nueva carpeta?", "Where should the new folder be created?") };
                if (dialog.ShowDialog(this) != true) return;
                parentDir = dialog.FolderName;
            }
        }
        var win = new NewFolderWindow(vm, parentDir, created =>
        {
            Alert(L("Carpeta creada · ", "Folder created · ") + Path.GetFileName(created));
        }, null, false) { Owner = this };
        win.ShowDialog();
    }

    void OpenQuickPaint()
    {
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        var quick = new QuickWindow(vm, Selected[0], null, false) { Owner = this };
        quick.ShowDialog();
    }
}
