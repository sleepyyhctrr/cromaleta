using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    const int SizesTool = 6, PhotoTool = 7;
    bool Atelier => vm.Prefs.WorkspaceLayout == 1;
    bool InAtelier => Atelier && page == 3;
    bool advancedModels, editAxis;
    Action? switchCanvasTool;
    bool Obsidian => vm.Prefs.WorkspaceLayout == 2;
    bool Orbit => vm.Prefs.WorkspaceLayout == 3;
    bool BlackCanvas => App.Dark && App.CurrentTheme is 0 or 1;
    bool InGallery => page is 2 or 4;
    bool InStudio => page == 3;
    static readonly string[] LayoutNames = ["Atelier", "Obsidian", "Orbit"];
    string[] ToolNames => Atelier
        ? [L("Color", "Color"), L("Sticker", "Sticker"), L("Material", "Material", "材质"),
            L("Modelo", "Model", "模型"), L("Capas", "Layers"), L("Exportar", "Export"), L("Tamaños", "Sizes", "尺寸"), PhotoName]
        : [L("Color", "Color"), L("Sticker", "Sticker"), L("Superficie", "Surface"),
        L("Silueta", "Shape"), L("Capas", "Layers"), L("Exportar", "Export"), "", PhotoName];
    // A common 24-unit grid for the studio tools and canvas handles.
    static readonly string[] ToolIcons =
    [
        "M12 2 A10 10 0 1 0 12 22 C17 22 17 18 15 16 C13 14 15 12 18 12 C24 12 22 2 12 2 Z M7 11 h.4 M10 7 h.4 M15 7 h.4 M8 16 h.4",
        "M8 3 H16 Q21 3 21 8 V13 L13 21 H8 Q3 21 3 16 V8 Q3 3 8 3 Z M13 21 V17 Q13 13 17 13 H21 M8 9 h.4 M14 9 h.4 M8 13 Q9 14 10 14",
        "M12 3 A9 9 0 1 0 12 21 A9 9 0 1 0 12 3 M12 3 V21 M15 6 V18 M18 9 V15",
        "M3 9 V7 Q3 4 6 4 H10 L13 7 H19 Q21 7 21 10 V17 Q21 20 18 20 H6 Q3 20 3 17 Z M3 9 H10 L12 11 H21",
        "M2 7 L12 2 22 7 12 12 Z M2 12 L12 17 22 12 M2 17 L12 22 22 17",
        "M12 15 V2 M7 7 L12 2 17 7 M4 12 V19 Q4 21 6 21 H18 Q20 21 20 19 V12",
        "M3 3 H21 V21 H3 Z M3 11 H13 V21 M3 16 H8 V21",
        "M8 3 H16 Q21 3 21 8 V16 Q21 21 16 21 H8 Q3 21 3 16 V8 Q3 3 8 3 Z M3 16 L8 11 Q9 10 10 11 L18 20 M13 14 L15 12 Q16 11 17 12 L21 16 M15 7.6 h.4"
    ];
    static FrameworkElement StrokeIcon(string path, double size, string color) => new System.Windows.Shapes.Path
    {
        Data = Geometry.Parse(path), Width = size, Height = size, Stretch = Stretch.Uniform,
        Stroke = C(color), StrokeThickness = 1.65, StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
    };
    int studioTool;
    const int CanvasPixels = 512;
    int StudioResolution => ActualHeight > 800 || VisualTreeHelper.GetDpi(this).DpiScaleX > 1 ? 768 : CanvasPixels;
    readonly System.Windows.Threading.DispatcherTimer sharpen = new() { Interval = TimeSpan.FromMilliseconds(130) };

    System.Windows.Media.Imaging.BitmapSource StudioPreview()
    {
        sharpen.Stop();
        if (!photoGliding && Mouse.Captured is not System.Windows.Controls.Primitives.Thumb) return Painter.Draw(D, StudioResolution);
        // Keep the slider live without rasterizing a full display-sized bitmap for each mouse event.
        sharpen.Start();
        return Painter.Draw(D, 384);
    }
    Action? refreshCanvas, refreshStrip, cancelGesture;
    ScrollViewer? toolsScroll;

    void SwitchLayout(int next)
    {
        int previous = vm.Prefs.WorkspaceLayout;
        if (next is < 1 or > 3 || previous == next) return;
        LeavePhoto();
        vm.Prefs.WorkspaceLayout = next;
        try { vm.Save(); }
        catch { vm.Prefs.WorkspaceLayout = previous; throw; }
        RefreshAppearance();
    }

    FrameworkElement LayoutPicker()
    {
        var picker = Tabs(LayoutNames, vm.Prefs.WorkspaceLayout - 1, i => SwitchLayout(i + 1));
        foreach (var (index, item) in picker.Children.Cast<Button>().Index())
            AutomationProperties.SetAutomationId(item, "Layout-" + (index + 1));
        return Box(picker, "Field", 4, false, 10);
    }

    Button LayoutMenu()
    {
        int selected = vm.Prefs.WorkspaceLayout - 1;
        var menu = Choice(LayoutNames[selected], LayoutNames, i => SwitchLayout(i + 1), selected);
        menu.Padding = M(8, 2, 8, 2);
        menu.Height = 28;
        menu.Background = Brushes.Transparent;
        menu.BorderThickness = new Thickness(0);
        menu.ToolTip = L("Espacio de trabajo", "Workspace layout", "工作区布局");
        AutomationProperties.SetAutomationId(menu, "LayoutMenu");
        return menu;
    }

    void ToggleSmartDock() => TogglePreference(vm.Prefs.SmartDock, value => vm.Prefs.SmartDock = value);

    void SelectTool(int index)
    {
        if (studioTool == index) return;
        cancelGesture?.Invoke();
        HandPhoto(index);
        studioTool = index;
        if (switchCanvasTool != null)
        {
            advancedModels = false;
            pending.Clear();
            previewScroll = null;
            switchCanvasTool();
        }
        else BuildPage();
        BuildInspector();
        if (toolsScroll != null) Motion.Enter(toolsScroll);
    }

    FrameworkElement ToolStrip(bool floating)
    {
        if (InAtelier) return AtelierDock(floating);
        bool vertical = floating && Obsidian;
        var strip = new StackPanel { Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal };
        string[] labels = ToolNames;
        foreach (int i in new[] { 0, 1, PhotoTool, 2, 3, 4, 5 })
        {
            int index = i;
            bool on = i == studioTool;
            var color = on ? Orbit ? "CtaFg" : "Accent" : "Muted";
            var glyph = StrokeIcon(ToolIcons[i], floating ? 18 : 15, color);
            var button = B(on && floating && !vertical ? H(glyph, Gap(T(labels[i], 13, color, true), 7)) : glyph,
                () => SelectTool(index), labels[i], on ? Orbit ? "CtaBg" : "Tint" : null);
            button.Padding = M(10, 0, 10, 0);
            button.Height = floating ? 38 : 32;
            button.MinWidth = floating ? 40 : 35;
            AutomationProperties.SetAutomationId(button, "Tool-" + i);
            strip.Children.Add(button);
        }
        if (floating)
        {
            strip.Children.Add(new Border { Background = C("Line"), Width = vertical ? 20 : 1,
                Height = vertical ? 1 : 20, Margin = new Thickness(6) });
            var contextual = studioTool switch
            {
                0 => Key("\uE91B", L("Extraer colores", "Extract colors"), () => Import(null, true)),
                1 => Key("\uE8F1", L("Elegir símbolo", "Choose symbol"), () => Symbols()),
                2 => Key("\uE790", L("Rueda y paletas", "Wheel & palettes"), Palettes),
                3 => Key("\uE8F1", Pages[2], () => Navigate(2)),
                4 => Key("\uE8B5", L("Importar imagen", "Import image"), () => Import()),
                PhotoTool => Key("\uE8B5", ChoosePhoto, () => PickPhoto()),
                _ => Key("\uE74E", L("Guardar preset", "Save preset"), SavePreset)
            };
            AutomationProperties.SetAutomationId(contextual, "ContextAction");
            strip.Children.Add(contextual);
        }
        var card = Box(strip, "Panel", floating ? 6 : 2, floating, Orbit ? 24 : 15);
        card.HorizontalAlignment = HorizontalAlignment.Center;
        AutomationProperties.SetAutomationId(card, floating ? "SmartDock" : "ToolStrip");
        return card;
    }

    /// <summary>Every tool keeps its name while there is room. The space between them goes first, and in the end only the chosen one is named.</summary>
    static void FitDock(FrameworkElement strip, double room)
    {
        if (room <= 0 || strip is not Grid { Children: [Border { Child: StackPanel tools } card] }) return;
        foreach (var (inside, before, around, named) in new[] { (6, 4, 1, true), (4, 4, 1, true), (4, 3, 0, true), (3, 3, 0, true), (10, 5, 1, false), (6, 4, 1, false), (4, 4, 0, false) })
        {
            foreach (var tool in tools.Children.OfType<Button>())
            {
                tool.Padding = M(inside, 0, inside);
                tool.Margin = M(around, 0, around);
                if (tool.Content is not StackPanel { Children: [_, TextBlock name] }) continue;
                name.Margin = M(before);
                name.Visibility = named || AutomationProperties.GetItemStatus(tool) != "" ? Visibility.Visible : Visibility.Collapsed;
            }
            Stale(card);
            card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (card.DesiredSize.Width <= room) return;
        }
        // Without this, what was measured before is taken for good.
        static void Stale(DependencyObject item)
        {
            (item as UIElement)?.InvalidateMeasure();
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(item); i++) Stale(VisualTreeHelper.GetChild(item, i));
        }
    }

    void BuildCanvas()
    {
        var studio = new DockPanel();
        var name = T(Lang.Title(D), Orbit ? 18 : 21, "Text", true);
        var back = Key("\uE76B", Pages[2], () => Navigate(2));
        var focus = Key("\uE740", L("Modo enfoque", "Focus mode", "专注模式") + "  F", () => OpenViewer(null));
        AutomationProperties.SetAutomationId(focus, "Focus");
        var compare = Key("\uE7F4", L("Comparar y ver tamaños", "Compare and view sizes"), Compare);
        compare.Content = StrokeIcon("M3 3 H21 V21 H3 Z M3 12 H12 V21 M3 16 H8 V21", 16, "Muted");
        var focusGlyph = StrokeIcon("M3 9 V3 H9 M15 3 H21 V9 M21 15 V21 H15 M9 21 H3 V15", 16, "Muted");
        if (InAtelier)
        {
            focus.Content = H(focusGlyph, Gap(T(L("Enfoque", "Focus", "专注"), 13, "Muted", true), 8));
            focus.Width = double.NaN;
            focus.Padding = M(10, 4, 10, 4);
        }
        else focus.Content = focusGlyph;
        var heading = Split(Split(Gap(back, 0, 0, 8), name, Dock.Left), InAtelier ? focus : H(compare, focus));
        studio.Children.Add(Docked(Gap(heading, 14, 14, 18, 14), Dock.Top));

        var host = new Grid { ClipToBounds = true };
        AutomationProperties.SetAutomationId(host, "StudioCanvas");
        var region = new Grid { Background = Pattern(), ClipToBounds = true };
        region.Children.Add(editorAura = PreviewLight(16));
        if (InAtelier) editorAura.BorderThickness = new Thickness(0);
        var backdrop = Box(region, BlackCanvas ? "Rail" : "Canvas", 0, false, 16);
        host.Children.Add(backdrop);

        var art = canvasPreview = Pic(Painter.Draw(D, StudioResolution), CanvasPixels);
        AutomationProperties.SetAutomationId(art, "CanvasArtwork");
        var board = new Grid { Width = CanvasPixels, Height = CanvasPixels, Children = { art } };
        liveLight = new LiveLight(host, art, () => cancelGesture == null && InStudio ? D : null, () => StudioResolution, vm.Engine.History.Log);
        AutomationProperties.SetName(art, L("Pieza. Las flechas la giran", "Piece. Arrow keys turn it", "作品。用方向键转动"));
        var initialShape = D.Shape;
        Action? handles = null;
        if (!InAtelier)
        {
            if (studioTool == 3) DirectShape(art, board);
            if (studioTool is 1 or 4) handles = AttachHandles(board, art);
            if (studioTool == PhotoTool)
            {
                var loose = AttachHandles(board, art);
                var photo = AttachPhoto(board, art);
                handles = () => { loose(); photo(); };
            }
        }
        var zoom = new Viewbox { Child = board, MaxWidth = 704, MaxHeight = 704, Stretch = Stretch.Uniform };
        bool smart = vm.Prefs.SmartDock;
        region.Children.Add(Gap(zoom, smart && Obsidian ? 74 : 32, 24, 32, smart && !Obsidian ? 96 : 36));
        if (InAtelier)
        {
            // Keep the artwork, its Viewbox and the drawing surface mounted between tools.
            var dock = new Border { VerticalAlignment = VerticalAlignment.Bottom, Margin = M(8, 0, 8, 18) };
            if (smart) host.Children.Add(dock);
            var axisButton = B("", () => { editAxis = !editAxis; refreshCanvas?.Invoke(); });
            axisButton.HorizontalAlignment = HorizontalAlignment.Left;
            axisButton.VerticalAlignment = VerticalAlignment.Top;
            axisButton.Height = 32;
            axisButton.Padding = M(9, 0, 9, 0);
            AutomationProperties.SetAutomationId(axisButton, "EditGradient");
            string label = L("Degradado", "Gradient", "渐变");
            AutomationProperties.SetName(axisButton, label);
            axisButton.ToolTip = L("Ajustar el degradado en el lienzo", "Edit gradient on canvas", "在画布上编辑渐变");
            var reading = T("", 12, "Text", true);
            AutomationProperties.SetAutomationId(reading, "GradientValue");
            var readout = Box(reading, "Field", 7, false, 9);
            readout.VerticalAlignment = VerticalAlignment.Center;
            var axisTools = H(axisButton, Gap(readout, 6));
            axisTools.HorizontalAlignment = HorizontalAlignment.Left;
            axisTools.VerticalAlignment = VerticalAlignment.Top;
            host.Children.Add(Gap(axisTools, 12, 12));
            bool? wasOn = null;
            var gradient = AttachGradient(board, art, reading);
            var layers = AttachHandles(board, art);
            var plane = (Canvas)board.Children[^1];
            var photo = AttachPhoto(board, art);
            DirectShape(art, board, () => studioTool == 3 && advancedModels);
            handles = () =>
            {
                bool canEdit = studioTool == 0 && D.Fill == Fill.Linear && !D.FullImage;
                bool on = canEdit && editAxis;
                readout.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                axisTools.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
                if (on != wasOn)
                {
                    wasOn = on;
                    string color = on ? "Accent" : "Muted";
                    axisButton.Background = C(on ? "ActivePill" : "Field");
                    axisButton.Content = H(StrokeIcon("M3 19 H8 M16 5 H21 M5 17 L19 7 M2 17 A3 3 0 1 1 8 17 A3 3 0 1 1 2 17 M16 7 A3 3 0 1 1 22 7 A3 3 0 1 1 16 7", 15, color),
                        Gap(T(label, 12, color, true), 6));
                }
                gradient(on);
                if (studioTool is 1 or 4 or PhotoTool) layers(); else plane.Visibility = Visibility.Collapsed;
                photo();
                bool sculpt = studioTool == 3 && advancedModels && D.Shape <= Shape.Native;
                art.Cursor = !sculpt ? null : D.Shape >= Shape.Custom ? Cursors.SizeWE : Cursors.SizeAll;
            };
            switchCanvasTool = () =>
            {
                if (smart) FitDock((FrameworkElement)(dock.Child = ToolStrip(true)), host.ActualWidth - 16);
                handles();
            };
            host.SizeChanged += (_, _) => { if (dock.Child is FrameworkElement strip) FitDock(strip, host.ActualWidth - 16); };
            switchCanvasTool();
            if (smart) Motion.Enter(dock);
        }
        else if (smart)
        {
            var bar = ToolStrip(true);
            if (Obsidian)
            {
                bar.HorizontalAlignment = HorizontalAlignment.Left;
                bar.VerticalAlignment = VerticalAlignment.Center;
                bar.Margin = M(14);
            }
            else
            {
                bar.VerticalAlignment = VerticalAlignment.Bottom;
                bar.Margin = M(0, 0, 0, Orbit ? 12 : 22);
            }
            host.Children.Add(bar);
            Motion.Enter(bar, 5);
        }
        var bg = Key("\uE793", L("Probar sobre Explorador oscuro o claro", "Preview on dark or light Explorer"),
            () => { stageBackdrop = (stageBackdrop + 1) % 3; SetBackdrop(); });
        bg.HorizontalAlignment = HorizontalAlignment.Right;
        bg.VerticalAlignment = VerticalAlignment.Top;
        void SetBackdrop()
        {
            region.Background = stageBackdrop == 0 ? Pattern() : Brushes.Transparent;
            backdrop.Background = C(stageBackdrop switch { 1 => "#19191B", 2 => "#F5F6F8", _ => BlackCanvas ? "Rail" : "Canvas" });
            editorAura!.Visibility = stageBackdrop == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        SetBackdrop();
        bg.Background = C("Field");
        var (real, drawReal) = RealSizes();
        real.HorizontalAlignment = HorizontalAlignment.Right; real.VerticalAlignment = VerticalAlignment.Top;
        host.Children.Add(Gap(real, 0, 12, 52));
        host.Children.Add(Gap(bg, 0, 12, 12));
        host.Children.Add(PhotoLanding());
        refreshCanvas = () =>
        {
            if (!InAtelier && studioTool == 3 && D.Shape != initialShape) { BuildCanvas(); return; }
            name.Text = Lang.Title(D);
            handles?.Invoke();
            drawReal();
        };
        refreshCanvas();
        studio.Children.Add(Gap(host, Orbit ? 6 : 16, 0, Orbit ? 6 : 18, Orbit ? 6 : 16));
        center.Child = studio;
    }

    /// <summary>The folder as the Explorer shows it, point by point. Whether it can be told apart that small is seen, not explained.</summary>
    (Button, Action) RealSizes()
    {
        var pictures = new[] { 32, 16 }.Select(size => new Image { Width = size, Height = size, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, Tag = size }).ToArray();
        var row = H(pictures[0], Gap(pictures[1], 8));
        var button = B(row, () => { if (InAtelier) SelectTool(SizesTool); else Compare(); }, L("Así se verá en el Explorador", "How it will look in Explorer", "在资源管理器中的样子"));
        button.Height = 40; button.Padding = M(6, 0, 6, 0);
        AutomationProperties.SetAutomationId(button, "RealSizes");
        bool waiting = false;
        Design? drawn = null;
        return (button, () =>
        {
            if (waiting || D == drawn) return;
            waiting = true;
            // After what is being moved, which is large and goes first.
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () =>
            {
                waiting = false;
                double dots = VisualTreeHelper.GetDpi(button).DpiScaleX;
                foreach (var picture in pictures) picture.Source = Painter.Draw(D, (int)Math.Round((int)picture.Tag * dots));
                drawn = D;
            });
        });
    }

    void AddStickerTools(StackPanel section)
    {
        if (!StickerPosition.Visible)
        {
            section.Children.Add(Gap(Body(L("Arrastra un símbolo a la carpeta o pulsa para colocarlo en una esquina.",
                "Drag a symbol onto the folder or click to place it in a corner.", "把符号拖到文件夹上，或单击将其放置在角落。")), 0, 15));
            return;
        }
        if (InspectorDensity > 0) section.Children.Add(Gap(Body(L("Arrastra el sticker en el lienzo. Usa los tiradores para girarlo y cambiar su tamaño.",
            "Drag the sticker on the canvas. Use the handles to rotate and resize it.", "在画布上拖动贴纸。使用控点旋转和缩放。")), 0, 18));
        section.Children.Add(Range(L("Escala (%)", "Scale (%)"), 10, 300, StickerPosition.Scale * 100, 1,
            v => Place(Layer.Symbol, StickerPosition with { Scale = v / 100 })));
        section.Children.Add(Range(L("Rotación (°)", "Rotation (°)"), -180, 180, StickerPosition.Angle, 1,
            v => Place(Layer.Symbol, StickerPosition with { Angle = v })));
    }
}
