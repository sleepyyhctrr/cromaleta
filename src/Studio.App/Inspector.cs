using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Globalization;
using Studio.Art;
using Studio.Core;
using System.IO;
using Microsoft.Win32;

namespace Studio.App;

internal partial class MainWindow
{
    static readonly string[] Swatches = ["#9577F5", "#5188F5", "#27B8BA", "#45C486", "#F8B84D", "#FF8755", "#EE6689", "#8B91A6"];
    Image? inspectorArt, ghostArt;
    Border? stageAura;
    int stageBackdrop; // 0 auto, 1 Explorer dark, 2 Explorer light
    int stageSizeIdx;
    static readonly int[] StageSizes = [256, 48, 32, 16];
    Button? inspectorUndo, inspectorRedo;
    (int, UiLanguage, bool, Fill)? inspectorKey;
    Design? displayed;
    TextBlock? designTitle, designCollection;
    Border? colorFields, quickSymbols, finishOptions;
    TextBlock? editGlyph;
    static (int Theme, DrawingBrush Brush)? patternCache;
    static DrawingBrush Pattern()
    {
        if (patternCache is { } cached && cached.Theme == App.CurrentTheme) return cached.Brush;
        var g = new GeometryDrawing(C("Grid"), null, new EllipseGeometry(new Point(2, 2), 0.9, 0.9));
        var brush = new DrawingBrush(g) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 16, 16), ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 16, 16) };
        brush.Freeze();
        patternCache = (App.CurrentTheme, brush);
        return brush;
    }
    Action? refreshDestination;
    (int, UiLanguage, bool, Fill) InspectorSignature()
        => (App.CurrentTheme, Lang, ActualHeight is > 0 and < 760, D.Fill);

    void RefreshDestination()
    {
        SyncSuperDockDestination();
        if (inspectorKey != InspectorSignature() || displayed != D) BuildInspector();
        else refreshDestination?.Invoke();
    }

    void UpdateInspector(System.Windows.Media.Imaging.BitmapSource preview)
    {
        if (inspectorArt != null && displayed != null && inspectorKey == InspectorSignature())
        {
            // Reuse the controls and keep the scroll position while browsing the gallery.
            if (Lang.Title(displayed) != Lang.Title(D)) designTitle!.Text = Lang.Title(D);
            if (displayed.Collection != D.Collection) designCollection!.Text = Lang.Category(D.Collection);
            if (displayed.Color != D.Color || displayed.End != D.End) colorFields!.Child = ColorBoxes();
            if (displayed.Symbol != D.Symbol) quickSymbols!.Child = QuickSymbols();
            if (displayed.Finish != D.Finish)
            {
                finishOptions!.Child = FinishTabs();
                editGlyph!.Foreground = C("ChromaAccent");
            }
            displayed = D;
            inspectorArt.Source = preview;
            inspectorUndo!.IsEnabled = vm.CanUndo;
            inspectorRedo!.IsEnabled = vm.CanRedo;
            return;
        }
        BuildInspector(preview);
    }
    void BuildInspector(System.Windows.Media.Imaging.BitmapSource? preview = null)
    {
        var panel = new DockPanel();
        var undo = inspectorUndo = Key("\uE7A7", L("Deshacer", "Undo") + " · Ctrl Z", () => Step(false)); undo.IsEnabled = vm.CanUndo;
        var redo = inspectorRedo = Key("\uE7A6", L("Rehacer", "Redo") + " · Ctrl Y", () => Step(true)); redo.IsEnabled = vm.CanRedo;
        var title = Split(T(L("Inspector", "Inspector"), 17, "Text", true), H(undo, redo));
        panel.Children.Add(Docked(Gap(title, 20, 17, 17, 11), Dock.Top));
        var section = Stack();
        double stageHeight = ActualHeight is > 0 and < 760 ? 142 : 186;
        var field = new Grid { Height = stageHeight, ClipToBounds = true };
        void ApplyStageBg()
        {
            field.Background = stageBackdrop switch
            {
                1 => C("#19191B"),
                2 => C("#F5F6F8"),
                _ => C("Card")
            };
        }
        ApplyStageBg();
        stageAura = new Border { Background = C("ChromaAura"), IsHitTestVisible = false };
        field.Children.Add(stageAura);
        double artBase = stageHeight - 24;
        double VisualSize(int px) => px == 256 ? artBase : px == 48 ? 64 : px == 32 ? 44 : 26;
        var art = inspectorArt = Pic(preview ?? Painter.Draw(D, StageSizes[stageSizeIdx]), VisualSize(StageSizes[stageSizeIdx]));
        field.Children.Add(art);
        ghostArt = Pic(null, art.Width);
        ghostArt.Opacity = 0; ghostArt.IsHitTestVisible = false; ghostArt.Visibility = Visibility.Collapsed;
        field.Children.Add(ghostArt);
        var zoom = Key("\uE740", L("Comparar y ver tamaños", "Compare and view sizes"), Compare);
        zoom.VerticalAlignment = VerticalAlignment.Top; zoom.HorizontalAlignment = HorizontalAlignment.Right;
        field.Children.Add(Gap(zoom, 0, 6, 6));
        string BgText() => stageBackdrop == 0 ? L("Fondo: Auto", "BG: Auto") : stageBackdrop == 1 ? L("Exp. Oscuro", "Dark Exp.") : L("Exp. Claro", "Light Exp.");
        var bgCaption = T(BgText(), 10.5, "Muted");
        var bgBtn = B(bgCaption, () =>
        {
            stageBackdrop = (stageBackdrop + 1) % 3;
            bgCaption.Text = BgText();
            ApplyStageBg();
        }, L("Probar sobre Explorador oscuro o claro", "Preview on dark or light Explorer"), "Field");
        bgBtn.Padding = M(7, 3, 7, 3); bgBtn.BorderBrush = C("Line");
        bgBtn.HorizontalAlignment = HorizontalAlignment.Left; bgBtn.VerticalAlignment = VerticalAlignment.Top;
        field.Children.Add(Gap(bgBtn, 8, 8));
        var szCaption = T($"{StageSizes[stageSizeIdx]} px", 10.5, "Muted");
        var szBtn = B(szCaption, () =>
        {
            stageSizeIdx = (stageSizeIdx + 1) % StageSizes.Length;
            int px = StageSizes[stageSizeIdx];
            szCaption.Text = $"{px} px";
            double vis = VisualSize(px);
            art.Width = vis; art.Height = vis;
            art.Source = Painter.Draw(D, px);
        }, L("Cambiar tamaño de vista previa", "Cycle preview scale"), "Field");
        szBtn.Padding = M(7, 3, 7, 3); szBtn.BorderBrush = C("Line");
        szBtn.HorizontalAlignment = HorizontalAlignment.Left; szBtn.VerticalAlignment = VerticalAlignment.Bottom;
        field.Children.Add(Gap(szBtn, 8, 0, 0, 8));
        section.Children.Add(Box(field, "Canvas", 0, true, 14));
        var edit = Key("\uE70F", Pages[3], () => Navigate(3), "ChromaAccent");
        editGlyph = (TextBlock)edit.Content;
        var name = Stack(designTitle = T(Lang.Title(D), 17, "Text", true), Gap(designCollection = T(Lang.Category(D.Collection), 12, "Muted"), 0, 2));
        section.Children.Add(Gap(Split(name, edit), 0, 13));
        section.Children.Add(RuleLine());
        section.Children.Add(Split(T(L("Relleno", "Fill"), 13.5, "Text", true), FillChoice()));
        section.Children.Add(Gap(colorFields = new Border { Child = ColorBoxes() }, 0, 10));
        section.Children.Add(Gap(PaletteRow(Swatches), 0, 10));
        var paletteLink = B(Split(T(L("Rueda y paletas", "Wheel & palettes"), 12.5, "Text", true), I("\uE76C", 11, "Muted")), () => Palettes(), L("Rueda y paletas", "Wheel & palettes"), "Field");
        paletteLink.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        paletteLink.BorderBrush = C("Line");
        section.Children.Add(Gap(paletteLink, 0, 8));
        section.Children.Add(Heading(L("Acabado", "Finish")));
        section.Children.Add(finishOptions = Box(FinishTabs(), "Field", 3, true, 9));
        section.Children.Add(Heading(L("Símbolo", "Symbol")));
        section.Children.Add(quickSymbols = new Border { Child = QuickSymbols() });
        var open = ActionButton(L("Editar capas y efectos", "Edit layers and effects"), "\uE8FD", () => { editorTab = 2; Navigate(3); });
        section.Children.Add(Gap(open, 0, 15, 0, 16));

        var bottom = Stack();
        var destination = T("", 13, "Text", true);
        var destButton = B(Split(Split(Gap(I("\uE8B7", 16, "Accent"), 0, 0, 9), destination, Dock.Left), I("\uE76C", 12, "Muted")),
            () => { if (vm.Checked.Count == 0) PickFolders(); else Navigate(1); });
        destButton.HorizontalContentAlignment = HorizontalAlignment.Stretch; destButton.Padding = M(0, 7);
        bottom.Children.Add(destButton);
        var assigned = Body(L("Incluye diseños asignados", "Includes assigned designs"));
        bottom.Children.Add(assigned);
        var apply = ActionButton("", "\uE73E", () => Apply(false), true, out var applyLabel);
        apply.Height = 42;
        refreshDestination = () =>
        {
            int n = vm.Checked.Count;
            string? single = n == 1 ? vm.Checked.First() : null;
            destination.Text = n == 0 ? L("Elegir carpetas", "Choose folders") : single != null ? Path.GetFileName(single) : L($"{n} carpetas", $"{n} folders", $"{n} 个文件夹");
            string label = single ?? destination.Text;
            destButton.ToolTip = label;
            AutomationProperties.SetName(destButton, label);
            assigned.Visibility = HasAssignments ? Visibility.Visible : Visibility.Collapsed;
            string action = n == 0 ? L("Aplicar a carpeta", "Apply to folder") : L("Aplicar cambios", "Apply changes");
            if (AutomationProperties.GetName(apply) != action)
            {
                applyLabel.Text = action;
                AutomationProperties.SetName(apply, action);
                apply.ToolTip = action;
            }
        };
        refreshDestination();
        var save = Key("\uE74E", L("Guardar preset", "Save preset") + " · Ctrl S", SavePreset); save.Background = C("Field");
        save.Width = 42; save.Height = 42; save.BorderBrush = C("Line");
        bottom.Children.Add(Gap(Split(apply, Gap(save, 8)), 0, 6));
        var foot = Box(Gap(bottom, 19, 6, 19, 16), "Panel", 0, false, 0); foot.BorderThickness = M(0, 1);
        panel.Children.Add(Docked(foot, Dock.Bottom));
        panel.Children.Add(Scroll(Gap(section, 19, 0, 19)));
        displayed = D;
        inspectorKey = InspectorSignature();
        inspector.Child = panel;
    }

    UniformGrid FinishTabs() => Tabs(Lang.Labels(["Satén", "Mate", "Cristal", "Metal"], ["Satin", "Matte", "Glass", "Metal"]),
        (int)D.Finish, i => Edit(D with { Finish = (Finish)i }));

    UniformGrid QuickSymbols()
    {
        var symbols = new UniformGrid { Rows = 1 };
        foreach (var symbol in new[] { D.Symbol, "spark", "heart", "code", "leaf", "music", "star", "docs" }.Distinct().Take(5))
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = Painter.GlyphGeometry(symbol),
                Stroke = C(D.Symbol == symbol ? "Accent" : "Muted"),
                StrokeThickness = 1.7,
                Stretch = Stretch.Uniform,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Height = 17,
                Width = 17
            };
            var b = B(path, () => SetSymbol(symbol), L("Símbolo · ", "Symbol · ") + Lang.Symbol(symbol), D.Symbol == symbol ? "Tint" : "Field");
            b.Margin = new Thickness(2); symbols.Children.Add(b);
        }
        symbols.Children.Add(Gap(Key("\uE712", L("Más símbolos", "More symbols"), () => Symbols(false)), 3));
        return symbols;
    }

    void Edit(Design design, bool rebuild = true)
    {
        vm.Edit(design);
        if (rebuild && page == 3) RebuildEditor();
    }
    void RebuildEditor()
    {
        var offset = (center.Child as ScrollViewer)?.VerticalOffset ?? 0;
        BuildPage(); (center.Child as ScrollViewer)?.ScrollToVerticalOffset(offset);
    }
    Button FillChoice()
    {
        string[] opts = Lang.Labels(["Sólido", "Lineal", "Radial"], ["Solid", "Linear", "Radial"]);
        var b = Choice(opts[(int)D.Fill], opts, i => Edit(D with { Fill = (Fill)i }), (int)D.Fill); b.Width = 115; return b;
    }
    UniformGrid ColorBoxes()
    {
        var grid = new UniformGrid { Rows = 1 };
        foreach (var hex in D.Fill == Fill.Solid ? new[] { D.Color } : new[] { D.Color, D.End })
        {
            int n = grid.Children.Count;
            var b = B(H(Swatch(hex, 18), Gap(T(hex.ToUpperInvariant(), 12, "Text", true), 6)), () => ColorPicker(hex, s => Edit(n == 0 ? D with { Color = s } : D with { End = s }), s => n == 0 ? D with { Color = s } : D with { End = s }), hex, "Field");
            b.Padding = new Thickness(3, 8, 3, 8); b.BorderBrush = C("Line");
            grid.Children.Add(Gap(b, n == 1 ? 4 : 0, 0, n == 0 && D.Fill != Fill.Solid ? 4 : 0));
        }
        return grid;
    }
    UniformGrid PaletteRow(IEnumerable<string> colors)
    {
        var panel = new UniformGrid { Rows = 1 };
        foreach (string hex in colors)
        {
            var b = B(Swatch(hex, 22), () => Edit(D with
            {
                Color = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.White, .30)),
                End = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.Black, .17)),
                Middle = null
            }), hex);
            if (D.Fill == Fill.Solid) b = B(Swatch(hex, 22), () => Edit(D with { Color = hex }), hex);
            b.Padding = new Thickness(2); panel.Children.Add(b);
        }
        return panel;
    }
    void SetSymbol(string key)
    {
        var pos = D.Positions.ToArray(); pos[0] = pos[0] with { Visible = true };
        Edit(D with { Symbol = key, Positions = pos });
    }
    UIElement Range(string label, double min, double max, double value, double tick, Action<double> change)
    {
        var text = T(value.ToString("0.##"), 12, "Accent", true);
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            TickFrequency = tick,
            IsSnapToTickEnabled = true,
            IsMoveToPointEnabled = true,
            SmallChange = tick,
            LargeChange = tick * 5,
            Value = value,
            Foreground = C("Primary"),
            Height = 25
        };
        AutomationProperties.SetName(slider, label);
        slider.ValueChanged += (_, _) => { text.Text = slider.Value.ToString("0.##"); change(slider.Value); };
        return Gap(Stack(Split(T(label, 13, "Muted"), text), Gap(slider, 0, 4)), 0, 10);
    }

    void Compare()
    {
        var panel = Stack();
        var active = Selected.Length > 0 ? vm.Assigned.GetValueOrDefault(Selected[0], D) : D;
        var folderLabel = Selected.Length > 0 ? Path.GetFileName(Selected[0]) : Lang.Title(active);

        if (Selected.Length > 0)
        {
            var path = Selected[0];
            var before = ShellIcon.Read(path);
            panel.Children.Add(H(Pic(before, 52), Gap(I("\uE72A", 16, "Muted"), 14, 0, 14), Pic(Painter.Draw(active, 64), 52), Gap(T(folderLabel, 14, "Text", true), 16)));
            panel.Children.Add(RuleLine());
        }

        // Windows 11 Explorer Simulator
        bool darkSim = App.Dark;
        var simHost = new Border { CornerRadius = new CornerRadius(10), BorderBrush = C("Line"), BorderThickness = new Thickness(1), Padding = new Thickness(14), Margin = M(0, 6, 0, 12) };
        var toggleHost = Box(null, "Field", 2, true, 7);
        var bmp96 = Painter.Draw(active, 128);
        var bmp48 = Painter.Draw(active, 48);
        var bmp24 = Painter.Draw(active, 24);
        var bmp16 = Painter.Draw(active, 16);
        void RenderExplorerSim()
        {
            toggleHost.Child = Tabs(Lang.Labels(["Explorador oscuro", "Explorador claro"], ["Explorer Dark", "Explorer Light"]), darkSim ? 0 : 1, i => { darkSim = i == 0; RenderExplorerSim(); });
            var bg = new SolidColorBrush(ColorsEx.Parse(darkSim ? "#191919" : "#FFFFFF"));
            var headerBg = new SolidColorBrush(ColorsEx.Parse(darkSim ? "#202020" : "#F3F3F3"));
            var hoverBg = new SolidColorBrush(ColorsEx.Parse(darkSim ? "#2B2B2B" : "#E8F3FF"));
            var fg = new SolidColorBrush(ColorsEx.Parse(darkSim ? "#F3F3F3" : "#1A1A1A"));
            var sub = new SolidColorBrush(ColorsEx.Parse(darkSim ? "#A6A6A6" : "#5F5F5F"));
            simHost.Background = bg;

            TextBlock Txt(string s, double sz, bool muted = false) => new() { Text = s, FontSize = sz, Foreground = muted ? sub : fg, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };

            var xl = Stack(Pic(bmp96, 86), Gap(Txt(folderLabel, 12), 0, 4));
            xl.Width = 104; xl.HorizontalAlignment = HorizontalAlignment.Center;
            ((TextBlock)xl.Children[1]).TextAlignment = TextAlignment.Center;
            var xlCard = new Border { Background = hoverBg, CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 6, 8, 6), Child = xl };

            var med = Stack(Pic(bmp48, 48), Gap(Txt(folderLabel, 11.5), 0, 4));
            med.Width = 84; med.VerticalAlignment = VerticalAlignment.Bottom;
            ((TextBlock)med.Children[1]).TextAlignment = TextAlignment.Center;

            var listRow = H(Pic(bmp24, 24), Gap(Txt(folderLabel, 12), 8));
            listRow.Margin = M(0, 0, 0, 8);

            var detailsHeader = new Border { Background = headerBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 4, 8, 4), Margin = M(0, 0, 0, 4) };
            detailsHeader.Child = Split(Txt(L("Nombre", "Name"), 11, true), Txt(L("Tipo", "Type"), 11, true));
            var detailsRow = new Border { Background = hoverBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5) };
            detailsRow.Child = Split(H(Pic(bmp16, 16), Gap(Txt(folderLabel, 12), 8)), Txt(L("Carpeta de archivos", "File folder"), 11, true));

            var rightCol = Stack(Gap(Txt(L("Lista (24 px)", "List (24 px)"), 10.5, true), 0, 0, 0, 4), listRow, Gap(Txt(L("Detalles (16 px)", "Details (16 px)"), 10.5, true), 0, 2, 0, 4), detailsHeader, detailsRow);
            rightCol.MinWidth = 240;

            var rowSim = new DockPanel();
            var leftIcons = H(xlCard, Gap(med, 14));
            DockPanel.SetDock(leftIcons, Dock.Left);
            rowSim.Children.Add(leftIcons);
            rowSim.Children.Add(Gap(rightCol, 18));
            simHost.Child = rowSim;
        }
        RenderExplorerSim();
        panel.Children.Add(Split(T(L("Simulador de Windows 11 Explorer", "Windows 11 Explorer simulator"), 13, "Text", true), toggleHost));
        panel.Children.Add(simHost);

        panel.Children.Add(T(L("Resoluciones del archivo ICO", "ICO resolutions"), 12, "Muted", true));
        var row = new WrapPanel { Margin = M(0, 8, 0, 0) };
        foreach (var n in new[] { 16, 24, 32, 48, 64, 128, 256 })
        {
            var size = T(n + " px", 11.5, "Muted"); size.TextAlignment = TextAlignment.Center;
            var sample = Stack(Pic(Painter.Draw(active, n), Math.Min(n, 128)), Gap(size, 0, 5)); sample.VerticalAlignment = VerticalAlignment.Bottom;
            row.Children.Add(Gap(sample, 6, 0, 6, 12));
        }
        panel.Children.Add(row);
        panel.Children.Add(H(ActionButton("PNG", "\uE74E", () => Export(false)), Gap(ActionButton("ICO", "\uE74E", () => Export(true)), 10)));
        Modal(L("Vista previa", "Preview"), panel, null, null, 680);
    }
}
