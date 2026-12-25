using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Studio.App.Platform;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

// Instant "New folder with design" mini studio popup — launched via Explorer right-click (--new "%V") or Ctrl+N.
internal sealed class NewFolderWindow : Window
{
    private static readonly string[] QuickSwatches = ["#3FE08D", "#43D8EC", "#58CEFF", "#9577F5", "#FBB065", "#FFD85B", "#FF6E7F", "#8B91A6"];
    private readonly Workspace vm;
    private readonly string parentDir;
    private readonly Action<string>? onCreated;
    private readonly Action<string, Design>? openInStudio;
    private readonly Dictionary<Design, Button> tileButtons = [];
    private readonly List<Design> shown = [];
    private Design selected;
    private int activeTab; // 0: Presets (if any) or Tactile, etc.
    private bool hasPresets;
    private TextBox nameBox = null!;
    private Image heroArt = null!;
    private Border heroAura = null!;
    private TextBlock styleLabel = null!, statusLabel = null!;
    private UniformGrid grid = null!;
    private Border tabHost = null!;
    private Button createButton = null!;
    private bool busy, closed, leaving;
    private readonly DispatcherTimer validateTimer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private int validationGeneration;

    public string? CreatedFolder { get; private set; }

    private UiLanguage Lang => vm.Language;
    private string L(string es, string en, string? zh = null) => Lang.Tr(es, en, zh);
    private string L(Told es, Told en) => Lang.Tr(es, en);
    private string L(Told es, Told en, Told zh) => Lang.Tr(es, en, zh);
    private static Brush C(string key) => App.BrushFor(key);

    public NewFolderWindow(Workspace workspace, string targetParentDir, Action<string>? onFolderCreated = null, Action<string, Design>? onOpenStudio = null, bool positionAtCursor = true)
    {
        vm = workspace;
        parentDir = Path.TrimEndingDirectorySeparator(targetParentDir);
        onCreated = onFolderCreated;
        openInStudio = onOpenStudio;
        hasPresets = vm.Prefs.Presets.Count > 0;
        activeTab = 0;
        selected = hasPresets ? vm.Prefs.Presets[0] : Catalog.All.First(d => d.Collection == "Tactile");

        Title = L("Nueva carpeta · Cromaleta", "New folder · Cromaleta");
        Icon = App.Logo;
        UiFonts.Dress(this, vm.Language);
        FontSize = 13;
        Width = 448;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        Topmost = positionAtCursor;
        ShowInTaskbar = !positionAtCursor;
        WindowStartupLocation = positionAtCursor ? WindowStartupLocation.Manual : WindowStartupLocation.CenterOwner;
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
            CornerRadius = new CornerRadius(14)
        });

        SourceInitialized += (_, _) => WindowFrame.Apply(this, App.Dark);
        validateTimer.Tick += async (_, _) => { validateTimer.Stop(); await ValidateInputAsync(); };
        // The process ends with its last window, and would leave the folder half done. It closes when the work is over.
        Closing += (_, e) => { if (busy) { leaving = true; e.Cancel = true; } };
        Closed += (_, _) => { closed = true; validateTimer.Stop(); };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            else if (e.Key == Key.Enter && PopupKeys.Confirms(e.IsRepeat, Keyboard.FocusedElement, createButton, IsChosen))
            {
                if (!e.IsRepeat && !busy && createButton.IsEnabled) CreateNow();
                e.Handled = true;
            }
        };

        BuildUi(positionAtCursor);

        Loaded += (_, _) =>
        {
            nameBox.Focus();
            nameBox.SelectAll();
        };
    }

    // A design, a colour or a tab that is already the chosen one has nothing else to do with Enter.
    private bool IsChosen(Button button) => button.Tag is string hex ? Tinted(hex) == selected
        : tileButtons.TryGetValue(selected, out var tile) && tile == button
        || tabHost.Child is UniformGrid tabs && tabs.Children.IndexOf(button) == activeTab;

    private Design Tinted(string hex)
    {
        var c = ColorsEx.Parse(hex);
        return selected with
        {
            Color = ColorsEx.Hex(ColorsEx.Mix(c, Colors.White, .22)),
            End = ColorsEx.Hex(ColorsEx.Mix(c, Colors.Black, .24)),
            Middle = null
        };
    }

    private string SuggestDefaultName()
    {
        string baseName = L("Nueva carpeta", "New folder");
        if (!Directory.Exists(parentDir)) return baseName;
        if (!Path.Exists(Path.Combine(parentDir, baseName))) return baseName;
        for (int i = 2; i < 100; i++)
        {
            string candidate = $"{baseName} {i}";
            if (!Path.Exists(Path.Combine(parentDir, candidate))) return candidate;
        }
        return baseName;
    }

    private void BuildUi(bool positionAtCursor)
    {
        string parentLabel = Path.GetFileName(parentDir);
        if (string.IsNullOrWhiteSpace(parentLabel)) parentLabel = parentDir;

        var root = new Border
        {
            Background = C("Panel"),
            BorderBrush = C("Line"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16)
        };
        var body = new StackPanel();

        // Header (real Cromaleta 3D logo + draggable bar)
        var closeBtn = new Button
        {
            Content = new TextBlock { Text = "\uE8BB", FontFamily = UiFonts.Icons, FontSize = 13, Foreground = C("Muted") },
            Width = 30, Height = 30, Padding = new Thickness(0), ToolTip = L("Cerrar", "Close")
        };
        AutomationProperties.SetName(closeBtn, L("Cerrar", "Close"));
        closeBtn.Click += (_, _) => Close();

        var brandRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        brandRow.Children.Add(new Image { Source = App.CompactLogo, Width = 24, Height = 24, Margin = new Thickness(0, 0, 9, 0) });
        var titleCol = new StackPanel();
        titleCol.Children.Add(new TextBlock { Text = L("Nueva carpeta con diseño", "New styled folder"), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = C("Text") });
        titleCol.Children.Add(new TextBlock { Text = L("En ", "In ") + parentLabel, FontSize = 11.5, Foreground = C("Muted"), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 310, ToolTip = parentDir });
        brandRow.Children.Add(titleCol);

        var head = new DockPanel { Background = Brushes.Transparent };
        DockPanel.SetDock(closeBtn, Dock.Right);
        head.Children.Add(closeBtn);
        head.Children.Add(brandRow);
        head.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        body.Children.Add(head);

        // Hero Preview + Folder Name Input Card
        heroAura = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), IsHitTestVisible = false };
        heroArt = new Image { Width = 68, Height = 68, Stretch = Stretch.Uniform, Source = Painter.Draw(selected, 160) };
        var stage = new Grid { Width = 84, Height = 80, Background = C("Card"), ClipToBounds = true };
        stage.Children.Add(heroAura);
        stage.Children.Add(heroArt);
        var stageBox = new Border { Child = stage, CornerRadius = new CornerRadius(11), BorderBrush = C("Line"), BorderThickness = new Thickness(1), ClipToBounds = true };

        nameBox = new TextBox
        {
            Text = SuggestDefaultName(),
            MaxLength = 120,
            FontSize = 13.5,
            FontWeight = FontWeights.Medium,
            Padding = new Thickness(10, 7, 10, 7),
            ToolTip = L("Nombre de la nueva carpeta", "New folder name")
        };
        AutomationProperties.SetName(nameBox, L("Nombre de la nueva carpeta", "New folder name"));
        nameBox.TextChanged += (_, _) => ScheduleValidation();

        styleLabel = new TextBlock { Text = Lang.Title(selected), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = C("Text"), Margin = new Thickness(0, 6, 0, 0) };
        statusLabel = new TextBlock { Text = "", FontSize = 11.5, Foreground = C("Muted"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) };
        AutomationProperties.SetLiveSetting(statusLabel, AutomationLiveSetting.Polite);

        var inputCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        inputCol.Children.Add(nameBox);
        inputCol.Children.Add(styleLabel);
        inputCol.Children.Add(statusLabel);

        var heroRow = new DockPanel();
        DockPanel.SetDock(stageBox, Dock.Left);
        heroRow.Children.Add(stageBox);
        heroRow.Children.Add(inputCol);
        body.Children.Add(new Border
        {
            Background = C("Canvas"),
            BorderBrush = C("Line"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 12, 0, 10),
            Child = heroRow
        });

        // Category Tabs (Presets first if available, then Tactile, Craft/Elemental, Classics)
        tabHost = new Border { Background = C("Field"), BorderBrush = C("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 8) };
        body.Children.Add(tabHost);

        // 4x3 quick design grid
        grid = new UniformGrid { Columns = 4 };
        body.Children.Add(grid);

        // Live quick chroma recolor strip
        var swatchGrid = new UniformGrid { Rows = 1, Margin = new Thickness(0, 8, 0, 0) };
        foreach (string hex in QuickSwatches)
        {
            var dot = new System.Windows.Shapes.Ellipse { Width = 19, Height = 19, Fill = C(hex), Stroke = Painter.Solid(Color.FromArgb(40, 128, 128, 128)), StrokeThickness = 1 };
            var sb = new Button { Content = dot, Padding = new Thickness(3), ToolTip = hex, Tag = hex };
            AutomationProperties.SetName(sb, hex);
            sb.Click += (_, _) => Select(Tinted(hex), updateTiles: false);
            swatchGrid.Children.Add(sb);
        }
        body.Children.Add(swatchGrid);

        // Footer actions
        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        createButton = new Button
        {
            Content = L("Crear carpeta", "Create folder"),
            Background = C("CtaBg"),
            Foreground = C("CtaFg"),
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(16, 8, 16, 8)
        };
        AutomationProperties.SetName(createButton, L("Crear carpeta", "Create folder"));
        createButton.Click += (_, _) => CreateNow();

        var studioBtn = new Button
        {
            Content = L("Diseñar en Estudio", "Design in Studio"),
            Background = C("Field"),
            BorderBrush = C("Line"),
            Padding = new Thickness(11, 8, 11, 8)
        };
        studioBtn.Click += (_, _) => { if (busy) return; openInStudio?.Invoke(parentDir, selected); Close(); };

        DockPanel.SetDock(createButton, Dock.Right);
        footer.Children.Add(createButton);
        if (openInStudio != null) footer.Children.Add(studioBtn);
        else footer.Children.Add(new TextBlock { Text = Lang.Text("Enter"), FontSize = 11, Foreground = C("Muted"), VerticalAlignment = VerticalAlignment.Center });
        body.Children.Add(footer);

        WindowFrame.FitPopup(this, root, body, positionAtCursor, 48);

        RebuildTabs();
        RebuildGrid();
        Select(selected);
        ScheduleValidation(immediate: true);
    }

    private string[] TabLabels() => hasPresets
        ? (Lang.Labels(["Presets", "Táctiles", "Artesanal", "Clásicos"], ["Presets", "Tactile", "Craft", "Classics"]))
        : (Lang.Labels(["Táctiles", "Artesanal", "Elemental", "Clásicos"], ["Tactile", "Craft", "Elemental", "Classics"]));

    private void RebuildTabs()
    {
        var labels = TabLabels();
        var row = new UniformGrid { Rows = 1 };
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            bool on = activeTab == idx;
            var b = new Button
            {
                Content = new TextBlock { Text = labels[idx], FontSize = 11.5, Foreground = C(on ? "Accent" : "Muted"), FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal },
                Background = on ? C("ActivePill") : Brushes.Transparent,
                BorderBrush = on ? C("Line") : Brushes.Transparent,
                Padding = new Thickness(3, 5, 3, 5)
            };
            AutomationProperties.SetName(b, labels[idx]);
            b.Click += (_, _) => { activeTab = idx; RebuildTabs(); RebuildGrid(); ((UniformGrid)tabHost.Child).Children[idx].Focus(); };
            row.Children.Add(b);
        }
        tabHost.Child = row;
    }

    private IEnumerable<Design> TabSource()
    {
        if (hasPresets)
        {
            return activeTab switch
            {
                0 => vm.Prefs.Presets.Take(12),
                1 => Catalog.All.Where(d => d.Collection == "Tactile").Take(12),
                2 => Catalog.All.Where(d => d.Collection is "Craft" or "Elemental").Take(12),
                _ => Catalog.All.Where(d => d.Collection is not ("Tactile" or "Craft" or "Elemental")).Take(12)
            };
        }
        return activeTab switch
        {
            0 => Catalog.All.Where(d => d.Collection == "Tactile").Take(12),
            1 => Catalog.All.Where(d => d.Collection == "Craft").Take(12),
            2 => Catalog.All.Where(d => d.Collection == "Elemental").Take(12),
            _ => Catalog.All.Where(d => d.Collection is not ("Tactile" or "Craft" or "Elemental")).Take(12)
        };
    }

    private void RebuildGrid()
    {
        grid.Children.Clear();
        tileButtons.Clear();
        shown.Clear();
        shown.AddRange(TabSource());
        foreach (var d in shown)
        {
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            stack.Children.Add(new Image { Width = 50, Height = 50, Stretch = Stretch.Uniform, Source = Painter.Draw(d, 128) });
            stack.Children.Add(new TextBlock
            {
                Text = Lang.Title(d),
                FontSize = 11,
                Foreground = C("Text"),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                LineHeight = 13,
                MaxHeight = 27,
                Margin = new Thickness(2, 3, 2, 0),
                MaxWidth = 84
            });
            var btn = new Button
            {
                Content = stack,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1.25),
                Padding = new Thickness(4, 6, 4, 6),
                Margin = new Thickness(2),
                ToolTip = Lang.Title(d)
            };
            AutomationProperties.SetName(btn, Lang.Title(d));
            btn.Click += (_, _) => Select(d);
            tileButtons[d] = btn;
            grid.Children.Add(btn);
        }
        HighlightTiles();
    }

    private void Select(Design d, bool updateTiles = true)
    {
        selected = d;
        Appearance.LightPreview(heroAura, ColorsEx.Parse(d.Color), vm.Prefs.LiveChroma);
        heroArt.Source = Painter.Draw(d, 160);
        if (heroArt.IsLoaded) Motion.Select(heroArt);
        styleLabel.Text = Lang.Title(d) + " · " + d.Color;
        if (updateTiles) HighlightTiles();
    }

    private void HighlightTiles()
    {
        foreach (var (item, btn) in tileButtons)
        {
            bool on = item == selected;
            btn.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            btn.Background = on ? C("Tint") : Brushes.Transparent;
        }
    }

    private sealed record ValidationResult(bool Valid, string? Kind, Exception? Error);

    private static ValidationResult CheckInput(string parentDir, string rawName)
    {
        try
        {
            var clean = Engine.ValidateNewFolderName(rawName);
            if (!Directory.Exists(parentDir)) return new(false, "parent", null);
            if (Path.Exists(Path.Combine(parentDir, clean))) return new(false, "exists", null);
            return new(true, null, null);
        }
        catch (Exception ex)
        {
            return new(false, "error", ex);
        }
    }

    private void SetStatus(string text, string color, bool assertive = false)
    {
        statusLabel.Text = text;
        statusLabel.Foreground = C(color);
        AutomationProperties.SetName(statusLabel, text);
        Appearance.Announce(statusLabel, assertive);
    }

    private void ShowValidation(ValidationResult result)
    {
        if (result.Valid)
        {
            SetStatus(L("Se creará y quedará en la Máquina del tiempo.", "Will be created and kept in the Time machine.", "创建后可在时光机中查看。"), "Muted");
            createButton.IsEnabled = true;
            return;
        }
        string message = result.Kind switch
        {
            "parent" => L("Carpeta padre no disponible.", "Parent folder unavailable.", "上级文件夹不可用。"),
            "exists" => L("Ya existe una carpeta o archivo con ese nombre.", "A folder or file with that name already exists.", "同名文件或文件夹已存在。"),
            _ => result.Error != null ? Lang.Friendly(result.Error) : L("El nombre no es válido.", "The name is not valid.", "名称无效。")
        };
        SetStatus(message, "Danger", true);
        createButton.IsEnabled = false;
    }

    private void ScheduleValidation(bool immediate = false)
    {
        if (busy || closed) return;
        int generation = ++validationGeneration;
        validateTimer.Stop();
        if (immediate) _ = ValidateInputAsync(generation);
        else validateTimer.Start();
    }

    private async Task ValidateInputAsync(int? expectedGeneration = null)
    {
        if (busy || closed) return;
        int generation = expectedGeneration ?? validationGeneration;
        string raw = nameBox.Text;
        var result = await Task.Run(() => CheckInput(parentDir, raw));
        if (closed || busy || generation != validationGeneration) return;
        ShowValidation(result);
    }

    private async void CreateNow()
    {
        if (busy) return;
        busy = true;
        validationGeneration++;
        validateTimer.Stop();
        createButton.IsEnabled = false;
        nameBox.IsEnabled = false;
        SetStatus(L("Creando carpeta…", "Creating folder…", "正在创建文件夹…"), "Muted");
        bool succeeded = false, invalid = false;
        try
        {
            var design = selected;
            var folderName = nameBox.Text;
            // Always revalidate against the disk before creating, even after a
            // debounced validation reported the name as available.
            var validation = await Task.Run(() => CheckInput(parentDir, folderName));
            if (closed || leaving) return;
            if (!validation.Valid)
            {
                invalid = true;
                ShowValidation(validation);
                return;
            }
            var icon = vm.Looks.Icon(design);
            var title = Lang.Title(design);
            var symbol = design.Positions[0].Visible ? design.Symbol : "";
            var entry = await Task.Run(() => vm.Engine.CreateStyledFolder(parentDir, folderName, title, icon, symbol));
            succeeded = true;
            CreatedFolder = entry.Folder;
            onCreated?.Invoke(entry.Folder);
            busy = false;
            Close();
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            // What went wrong has to be seen, even if the window was about to close.
            leaving = false;
            SetStatus(Lang.Friendly(ex), "Danger", true);
        }
        finally
        {
            busy = false;
            if (leaving && !closed) Close();
            else if (!succeeded && !closed)
            {
                nameBox.IsEnabled = true;
                if (!invalid) createButton.IsEnabled = true;
                nameBox.Focus();
            }
        }
    }
}
