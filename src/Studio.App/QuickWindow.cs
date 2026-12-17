using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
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
    private TextBlock styleLabel = null!, statusLabel = null!;
    private Button applyButton = null!, undoButton = null!;
    private bool busy;

    private UiLanguage Lang => vm.Language;
    private string L(string es, string en, string? zh = null) => Lang.Tr(es, en, zh);
    private static Brush C(string key) => key.StartsWith('#') ? new SolidColorBrush(ColorsEx.Parse(key)) : (Brush)Application.Current.Resources[key];

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT pt);
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    public QuickWindow(Workspace workspace, string targetFolder, Action<string>? onOpenStudio = null, bool positionAtCursor = true)
    {
        vm = workspace;
        folder = targetFolder;
        openStudio = onOpenStudio;
        selected = vm.Current;

        Title = Lang.Text("Cromaleta · Quick Paint");
        Icon = App.Logo;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI, Microsoft YaHei");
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

        SourceInitialized += (_, _) =>
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int dark = App.Dark ? 1 : 0;
            if (handle != 0)
            {
                DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
                int round = 2;
                DwmSetWindowAttribute(handle, 33, ref round, sizeof(int));
            }
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            else if (e.Key == Key.Enter && !busy && applyButton.IsEnabled) { ApplyNow(); e.Handled = true; }
        };

        BuildPalette();
        BuildUi();

        if (positionAtCursor && GetCursorPos(out var pt))
        {
            Loaded += (_, _) =>
            {
                var dpi = VisualTreeHelper.GetDpi(this);
                double cx = pt.X / dpi.DpiScaleX;
                double cy = pt.Y / dpi.DpiScaleY;
                var area = SystemParameters.WorkArea;
                Left = Math.Clamp(cx - Width / 2, area.Left + 12, area.Right - Width - 12);
                Top = Math.Clamp(cy - 44, area.Top + 12, area.Bottom - ActualHeight - 12);
            };
        }
    }

    private void BuildPalette()
    {
        palette.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(Design d)
        {
            if (palette.Count >= 12) return;
            string key = $"{d.Name}|{d.Symbol}|{d.Color}|{d.End}|{d.CoverArt}";
            if (seen.Add(key)) palette.Add(d);
        }
        var cover = CoverScanner.Detect(folder, Catalog.All[0], true);
        if (cover != null) Add(cover.Style);
        foreach (var preset in vm.Prefs.Presets) Add(preset);
        foreach (var sym in vm.Prefs.Favorites)
        {
            var match = Catalog.All.FirstOrDefault(d => d.Symbol == sym);
            if (match != null) Add(match);
        }
        foreach (var item in Catalog.All) Add(item);
        if (palette.Count > 0) selected = palette[0];
    }

    private void BuildUi()
    {
        var planned = vm.Engine.Plan([folder], false).FirstOrDefault();
        validatedTarget = planned is { Error: null } ? planned : null;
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
        var closeBtn = IconButton("\uE8BB", L("Cerrar", "Close"), Close);
        var titleStack = new StackPanel();
        titleStack.Children.Add(new TextBlock { Text = Lang.Text("Quick Paint"), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = C("Accent") });
        titleStack.Children.Add(new TextBlock { Text = displayName, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = C("Text"), TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = folder });
        var head = new DockPanel { Background = Brushes.Transparent };
        DockPanel.SetDock(closeBtn, Dock.Right);
        head.Children.Add(closeBtn);
        head.Children.Add(titleStack);
        head.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        body.Children.Add(head);

        // Before -> After preview
        BitmapSource? beforeBmp = null;
        try { if (Directory.Exists(folder)) beforeBmp = ShellIcon.Read(folder); } catch { }
        afterPreview = new Image { Width = 64, Height = 64, Stretch = Stretch.Uniform, Source = Painter.Draw(selected, 160) };
        styleLabel = new TextBlock { Text = Lang.Title(selected), FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = C("Text"), TextTrimming = TextTrimming.CharacterEllipsis };
        statusLabel = new TextBlock
        {
            Text = Lang.Error(planned?.Error) ?? (planned?.HasIcon == true ? L("Tiene icono previo · reversible en Historial", "Existing icon · reversible in History") : L("Listo para aplicar", "Ready to apply")),
            FontSize = 11.5,
            Foreground = C(planned?.Error != null ? "Danger" : "Muted"),
            TextWrapping = TextWrapping.Wrap
        };
        var previewRow = new DockPanel { Margin = new Thickness(0, 12, 0, 12) };
        var icons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (beforeBmp != null)
        {
            icons.Children.Add(new Image { Width = 44, Height = 44, Stretch = Stretch.Uniform, Source = beforeBmp, VerticalAlignment = VerticalAlignment.Center });
            icons.Children.Add(new TextBlock { Text = "\uE72A", FontFamily = new FontFamily("Segoe Fluent Icons"), FontSize = 13, Foreground = C("Muted"), Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
        }
        icons.Children.Add(afterPreview);
        DockPanel.SetDock(icons, Dock.Left);
        previewRow.Children.Add(icons);
        var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        infoStack.Children.Add(styleLabel);
        infoStack.Children.Add(statusLabel);
        previewRow.Children.Add(infoStack);
        body.Children.Add(new Border { Background = C("Canvas"), BorderBrush = C("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 12, 0, 12), Child = previewRow });

        // Quick 4x3 grid
        var grid = new UniformGrid { Columns = 4 };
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
            btn.Click += (_, _) => Select(d);
            tileButtons[d] = btn;
            grid.Children.Add(btn);
        }
        body.Children.Add(grid);

        // Footer actions
        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        undoButton = new Button
        {
            Content = L("Deshacer", "Undo"),
            Background = C("Field"),
            BorderBrush = C("Line"),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 6, 0)
        };
        undoButton.Click += (_, _) => UndoLatest();
        RefreshUndoState();

        var studioBtn = new Button
        {
            Content = L("Estudio", "Studio"),
            Background = C("Field"),
            BorderBrush = C("Line"),
            Padding = new Thickness(10, 7, 10, 7)
        };
        studioBtn.Click += (_, _) => { openStudio?.Invoke(folder); Close(); };

        applyButton = new Button
        {
            Content = L("Aplicar", "Apply"),
            Background = C("Primary"),
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(16, 7, 16, 7),
            IsEnabled = validatedTarget != null
        };
        applyButton.Click += (_, _) => ApplyNow();

        var leftActions = new StackPanel { Orientation = Orientation.Horizontal };
        leftActions.Children.Add(undoButton);
        if (openStudio != null) leftActions.Children.Add(studioBtn);
        DockPanel.SetDock(applyButton, Dock.Right);
        footer.Children.Add(applyButton);
        footer.Children.Add(leftActions);
        body.Children.Add(footer);

        root.Child = body;
        Content = root;
        Select(selected);
    }

    private Button IconButton(string glyph, string tip, Action click)
    {
        var b = new Button
        {
            Content = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons"), FontSize = 14, Foreground = C("Muted"), TextAlignment = TextAlignment.Center },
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
        foreach (var (item, btn) in tileButtons)
        {
            bool on = item == d;
            btn.BorderBrush = C(on ? "Accent" : "Line");
            btn.Background = C(on ? "Tint" : "Card");
        }
    }

    private Entry? LatestEntry() => vm.Engine.History.List()
        .FirstOrDefault(e => e.State != Phase.Restored && e.Folder.Equals(validatedTarget?.Folder ?? folder, StringComparison.OrdinalIgnoreCase));

    private void RefreshUndoState()
    {
        var latest = LatestEntry();
        undoButton.Visibility = latest != null ? Visibility.Visible : Visibility.Collapsed;
        undoButton.IsEnabled = latest != null && !busy;
    }

    private async void ApplyNow()
    {
        if (busy || validatedTarget == null) return;
        busy = true;
        applyButton.IsEnabled = false;
        statusLabel.Foreground = C("Muted");
        statusLabel.Text = L("Aplicando…", "Applying…");
        try
        {
            var design = selected;
            var icon = Painter.Ico(design);
            var target = validatedTarget;
            await Task.Run(() => vm.Engine.Apply(new Job(target.Folder, Lang.Title(design), icon, target.Revision, Symbol: design.Positions[0].Visible ? design.Symbol : "")));
            validatedTarget = vm.Engine.Plan([folder], false).FirstOrDefault(t => t.Error == null);
            statusLabel.Foreground = C("Good");
            statusLabel.Text = L("Aplicado · guardado en Historial", "Applied · saved in History");
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            statusLabel.Foreground = C("Danger");
            statusLabel.Text = Lang.Text(ex.Message);
        }
        finally
        {
            busy = false;
            applyButton.IsEnabled = validatedTarget != null;
            RefreshUndoState();
        }
    }

    private async void UndoLatest()
    {
        var latest = LatestEntry();
        if (busy || latest == null) return;
        busy = true;
        applyButton.IsEnabled = false;
        undoButton.IsEnabled = false;
        statusLabel.Foreground = C("Muted");
        statusLabel.Text = L("Restaurando…", "Restoring…");
        try
        {
            await Task.Run(() => vm.Engine.Undo(latest.Id));
            validatedTarget = vm.Engine.Plan([folder], false).FirstOrDefault(t => t.Error == null);
            statusLabel.Foreground = C("Good");
            statusLabel.Text = L("Restaurado al estado anterior", "Restored to previous state");
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            statusLabel.Foreground = C("Danger");
            statusLabel.Text = Lang.Text(ex.Message);
        }
        finally
        {
            busy = false;
            applyButton.IsEnabled = validatedTarget != null;
            RefreshUndoState();
        }
    }
}
