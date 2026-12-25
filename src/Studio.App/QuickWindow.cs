using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Studio.App.Platform;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

internal sealed class QuickWindow : Window
{
    private readonly Workspace vm;
    private readonly string folder;
    private readonly Action<string>? openStudio;
    private readonly List<Design> palette = [];
    private readonly Dictionary<Design, Button> tileButtons = [];
    private Design selected;
    private Target? validatedTarget;
    private Image afterPreview = null!;
    private StackPanel iconsPanel = null!;
    private UniformGrid grid = null!;
    private TextBlock styleLabel = null!, statusLabel = null!;
    private Button applyButton = null!, undoButton = null!;
    private bool busy, closed, leaving, userPicked;
    private Design? coverStyle;
    private BitmapSource? beforeBitmap;
    private sealed record QuickInfo(BitmapSource? Before, Design? Cover);

    private UiLanguage Lang => vm.Language;
    private string L(string es, string en, string? zh = null) => Lang.Tr(es, en, zh);
    private string L(Told es, Told en) => Lang.Tr(es, en);
    private string L(Told es, Told en, Told zh) => Lang.Tr(es, en, zh);
    private static Brush C(string key) => App.BrushFor(key);

    public QuickWindow(Workspace workspace, string targetFolder, Action<string>? onOpenStudio = null, bool positionAtCursor = true)
    {
        vm = workspace;
        folder = targetFolder;
        openStudio = onOpenStudio;
        selected = vm.Current;

        Title = Lang.Text("Cromaleta · Quick Paint");
        Icon = App.Logo;
        UiFonts.Dress(this, vm.Language);
        FontSize = 13;
        Width = 408;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = positionAtCursor ? WindowStartupLocation.Manual : WindowStartupLocation.CenterScreen;
        Background = C("Panel");
        Foreground = C("Text");
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);

        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(0),
            UseAeroCaptionButtons = false,
            CornerRadius = new CornerRadius(12)
        });

        SourceInitialized += (_, _) => WindowFrame.Apply(this, App.Dark);
        // The process ends with its last window, and would leave the folder half done. It closes when the work is over.
        Closing += (_, e) => { if (busy) { leaving = true; e.Cancel = true; } };
        Closed += (_, _) => closed = true;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            else if (e.Key == Key.Enter && PopupKeys.Confirms(e.IsRepeat, Keyboard.FocusedElement, applyButton, b => tileButtons.TryGetValue(selected, out var tile) && tile == b))
            {
                if (!e.IsRepeat && !busy && applyButton.IsEnabled) ApplyNow();
                e.Handled = true;
            }
        };

        BuildPalette();
        BuildUi(positionAtCursor);
        Loaded += async (_, _) => await LoadAsync();
    }

    // A favorite is stored with MainWindow.FavKey ("id:" + English for tactile sets,
    // raw symbol otherwise). Both the library and Quick Paint must use that same key.
    internal static List<Design> ComposePalette(IEnumerable<Design> presets, IEnumerable<string> favorites,
        Design? cover, IEnumerable<Design> catalog)
    {
        var result = new List<Design>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(Design d)
        {
            if (result.Count >= 12) return;
            string key = $"{d.Name}|{d.Symbol}|{d.Color}|{d.End}|{d.CoverArt}";
            if (seen.Add(key)) result.Add(d);
        }
        if (cover != null) Add(cover);
        foreach (var preset in presets) Add(preset);
        var all = catalog as Design[] ?? catalog.ToArray();
        foreach (string favorite in favorites)
        {
            var match = all.FirstOrDefault(d => string.Equals(MainWindow.FavKey(d), favorite, StringComparison.OrdinalIgnoreCase));
            if (match != null) Add(match);
        }
        foreach (var item in all) Add(item);
        return result;
    }

    internal IReadOnlyList<Design> Palette => palette;

    private void BuildPalette()
    {
        palette.Clear();
        palette.AddRange(ComposePalette(vm.Prefs.Presets, vm.Prefs.Favorites, coverStyle, Catalog.All));
        if (!userPicked && palette.Count > 0) selected = palette[0];
    }

    private void BuildUi(bool positionAtCursor)
    {
        string displayName = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        if (string.IsNullOrWhiteSpace(displayName)) displayName = folder;

        var root = new Border
        {
            Background = C("Panel"),
            BorderBrush = C("Line"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16)
        };
        var body = new StackPanel();

        // Header (draggable)
        var closeBtn = IconButton("\uE8BB", L("Cerrar", "Close", "关闭"), Close);
        var titleStack = new StackPanel();
        titleStack.Children.Add(new TextBlock { Text = Lang.Text("Quick Paint"), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = C("Accent") });
        titleStack.Children.Add(new TextBlock { Text = displayName, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = C("Text"), TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = folder });
        var head = new DockPanel { Background = Brushes.Transparent };
        DockPanel.SetDock(closeBtn, Dock.Right);
        head.Children.Add(closeBtn);
        head.Children.Add(titleStack);
        head.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        body.Children.Add(head);

        // Before -> After preview (the folder icon arrives asynchronously)
        afterPreview = new Image { Width = 64, Height = 64, Stretch = Stretch.Uniform, Source = Painter.Draw(selected, 160) };
        iconsPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        iconsPanel.Children.Add(afterPreview);
        styleLabel = new TextBlock { Text = Lang.Title(selected), FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = C("Text"), TextTrimming = TextTrimming.CharacterEllipsis };
        statusLabel = new TextBlock
        {
            Text = L("Comprobando la carpeta…", "Checking folder…", "正在检查文件夹…"),
            FontSize = 11.5,
            Foreground = C("Muted"),
            TextWrapping = TextWrapping.Wrap
        };
        AutomationProperties.SetLiveSetting(statusLabel, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(statusLabel, statusLabel.Text);
        var previewRow = new DockPanel { Margin = new Thickness(0, 12, 0, 12) };
        DockPanel.SetDock(iconsPanel, Dock.Left);
        previewRow.Children.Add(iconsPanel);
        var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        infoStack.Children.Add(styleLabel);
        infoStack.Children.Add(statusLabel);
        previewRow.Children.Add(infoStack);
        body.Children.Add(new Border { Background = C("Canvas"), BorderBrush = C("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 12, 0, 12), Child = previewRow });

        // Quick 4x3 grid
        grid = new UniformGrid { Columns = 4 };
        PopulateGrid();
        body.Children.Add(grid);

        // Footer actions
        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        undoButton = new Button
        {
            Content = L("Deshacer", "Undo", "撤销"),
            Background = C("Field"),
            BorderBrush = C("Line"),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 6, 0)
        };
        undoButton.Click += (_, _) => UndoLatest();
        RefreshUndoState();

        var studioBtn = new Button
        {
            Content = L("Estudio", "Studio", "设计工作室"),
            Background = C("Field"),
            BorderBrush = C("Line"),
            Padding = new Thickness(10, 7, 10, 7)
        };
        studioBtn.Click += (_, _) => { if (busy) return; openStudio?.Invoke(folder); Close(); };

        applyButton = new Button
        {
            Content = L("Aplicar", "Apply", "应用"),
            Background = C("CtaBg"),
            Foreground = C("CtaFg"),
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(16, 7, 16, 7),
            IsEnabled = false
        };
        applyButton.Click += (_, _) => ApplyNow();

        var leftActions = new StackPanel { Orientation = Orientation.Horizontal };
        leftActions.Children.Add(undoButton);
        if (openStudio != null) leftActions.Children.Add(studioBtn);
        DockPanel.SetDock(applyButton, Dock.Right);
        footer.Children.Add(applyButton);
        footer.Children.Add(leftActions);
        body.Children.Add(footer);

        WindowFrame.FitPopup(this, root, body, positionAtCursor, 44);
        Select(selected);
    }

    private void PopulateGrid()
    {
        grid.Children.Clear();
        tileButtons.Clear();
        foreach (var d in palette)
        {
            var tileContent = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            tileContent.Children.Add(new Image { Width = 52, Height = 52, Stretch = Stretch.Uniform, Source = Painter.Draw(d, 128) });
            tileContent.Children.Add(new TextBlock
            {
                Text = Lang.Title(d),
                FontSize = 11,
                Foreground = C("Text"),
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(2, 2, 2, 0),
                MaxWidth = 76
            });
            var btn = new Button
            {
                Content = tileContent,
                Background = C("Card"),
                BorderBrush = C("Line"),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(4, 6, 4, 6),
                Margin = new Thickness(3),
                ToolTip = Lang.Title(d)
            };
            AutomationProperties.SetName(btn, Lang.Title(d));
            btn.Click += (_, _) => { userPicked = true; Select(d); };
            tileButtons[d] = btn;
            grid.Children.Add(btn);
        }
        UpdateTileStates();
    }

    private async Task LoadAsync()
    {
        if (closed) return;
        var plan = Task.Run(() => vm.Engine.Plan([folder], false).FirstOrDefault());
        // Shell icons and cover decoding need STA; both results are frozen or plain data.
        var visual = RunSta<QuickInfo>(() =>
        {
            BitmapSource? before = null;
            try { if (Directory.Exists(folder)) before = ShellIcon.Read(folder); } catch { }
            var cover = CoverScanner.Detect(folder, Catalog.All[0], true);
            return new QuickInfo(before, cover?.Style);
        });
        try
        {
            var planned = await plan;
            var info = await visual;
            if (closed) return;
            validatedTarget = planned is { Error: null } ? planned : null;
            beforeBitmap = info.Before;
            if (beforeBitmap != null) InsertBeforeIcon(beforeBitmap);
            if (info.Cover != null)
            {
                coverStyle = info.Cover;
                BuildPalette();
                PopulateGrid();
                if (!userPicked && palette.Count > 0) Select(palette[0]);
            }
            SetStatus(Describe(planned), planned?.Error != null ? "Danger" : "Muted");
            applyButton.IsEnabled = validatedTarget != null && !busy;
            RefreshUndoState();
        }
        catch (Exception ex)
        {
            if (closed) return;
            vm.Engine.History.Log(ex);
            validatedTarget = null;
            SetStatus(Lang.Friendly(ex), "Danger");
            applyButton.IsEnabled = false;
        }
    }

    private void InsertBeforeIcon(BitmapSource before)
    {
        if (iconsPanel.Children.Count > 1) return;
        var icon = new Image { Width = 44, Height = 44, Stretch = Stretch.Uniform, Source = before, VerticalAlignment = VerticalAlignment.Center };
        var arrow = new TextBlock { Text = "\uE72A", FontFamily = UiFonts.Icons, FontSize = 13, Foreground = C("Muted"), Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        iconsPanel.Children.Insert(0, arrow);
        iconsPanel.Children.Insert(0, icon);
    }

    private static Task<T> RunSta<T>(Func<T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(work()); }
            catch (Exception ex) { completion.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return completion.Task;
    }

    private void SetStatus(string text, string color)
    {
        statusLabel.Text = text;
        statusLabel.Foreground = C(color);
        AutomationProperties.SetName(statusLabel, text);
        Appearance.Announce(statusLabel, color == "Danger");
    }

    private Button IconButton(string glyph, string tip, Action click)
    {
        var b = new Button
        {
            Content = new TextBlock { Text = glyph, FontFamily = UiFonts.Icons, FontSize = 14, Foreground = C("Muted"), TextAlignment = TextAlignment.Center },
            Width = 30, Height = 30, Padding = new Thickness(4), ToolTip = tip
        };
        AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private void Select(Design d)
    {
        selected = d;
        afterPreview.Source = Painter.Draw(d, 160);
        if (afterPreview.IsLoaded) Motion.Select(afterPreview);
        styleLabel.Text = Lang.Title(d);
        UpdateTileStates();
    }

    private void UpdateTileStates()
    {
        foreach (var (item, btn) in tileButtons)
        {
            bool on = item == selected;
            btn.BorderBrush = C(on ? "Accent" : "Line");
            btn.Background = C(on ? "Tint" : "Card");
        }
    }

    private Entry? LatestEntry() => vm.Engine.Changes(validatedTarget?.Folder ?? folder).FirstOrDefault();

    private void RefreshUndoState()
    {
        var latest = validatedTarget != null ? LatestEntry() : null;
        undoButton.Visibility = latest != null ? Visibility.Visible : Visibility.Collapsed;
        undoButton.IsEnabled = latest != null && !busy;
    }

    private void ApplyNow()
    {
        if (busy || validatedTarget is not { } target) return;
        var design = selected;
        Work(() => vm.Engine.Apply(new Job(target.Folder, Lang.Title(design), vm.Looks.Icon(design), target.Revision, Symbol: design.Positions[0].Visible ? design.Symbol : "", ReplaceUntrusted: target.FromInternet)),
            L("Aplicando…", "Applying…", "正在应用…"), L("Aplicado", "Applied", "已应用"));
    }

    private void UndoLatest()
    {
        if (busy || LatestEntry() is not { } latest) return;
        Work(() => vm.Engine.Undo(latest.Id), L("Restaurando…", "Restoring…", "正在恢复…"), L("Restaurado al estado anterior", "Restored to previous state", "已恢复到之前的状态"));
    }

    private async void Work(Action change, string doing, string done)
    {
        busy = true;
        var focused = Keyboard.FocusedElement as Button;
        bool warned = validatedTarget?.FromInternet == true;
        applyButton.IsEnabled = undoButton.IsEnabled = false;
        SetStatus(doing, "Muted");
        try
        {
            await Task.Run(change);
            validatedTarget = await Task.Run(Look);
            SetStatus(done, "Good");
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            // What went wrong has to be seen, even if the window was about to close.
            leaving = false;
            // The folder is not as it was when it was checked: without looking again, trying again would always fail.
            validatedTarget = await Task.Run(Look);
            // Settings from the Internet are never replaced without having said so.
            bool untold = validatedTarget?.FromInternet == true && !warned;
            SetStatus(untold ? Describe(validatedTarget) : Lang.Friendly(ex), "Danger");
        }
        finally
        {
            busy = false;
            if (leaving) Close();
            else
            {
                applyButton.IsEnabled = validatedTarget != null;
                RefreshUndoState();
                if (focused is { IsEnabled: true, IsVisible: true }) focused.Focus();
            }
        }
    }

    private Target? Look() => vm.Engine.Plan([folder], false).FirstOrDefault(t => t.Error == null);

    private string Describe(Target? planned) => Lang.Error(planned?.Error) ?? (planned?.FromInternet == true
        ? L("Tiene ajustes descargados de Internet que Windows ignora. Al aplicar se sustituyen por un archivo limpio. Puedes deshacerlo.", "Has settings from the Internet that Windows ignores. Applying replaces them with a clean file. You can undo it.", "包含 Windows 会忽略的网络下载设置。应用时会替换为干净的文件，并可撤销。")
        : planned?.HasIcon == true
        ? L("Tiene icono previo · podrás volver atrás", "Existing icon · you can go back", "已有图标 · 可以恢复")
        : L("Listo para aplicar", "Ready to apply", "可以应用"));
}

/// <summary>What Enter does in a small window: it says yes, unless it is on a button with something else to do.</summary>
internal static class PopupKeys
{
    /// <param name="chosen">Whether a button only repeats what is already chosen, so that a click and Enter are enough.</param>
    internal static bool Confirms(bool repeated, object? focused, Button yes, Func<Button, bool> chosen) =>
        // A key held down belongs to what was confirmed before, perhaps in another window.
        repeated || focused is not Button button || button == yes || chosen(button);
}
