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
    Image? inspectorArt;
    Button? inspectorUndo, inspectorRedo;
    string? inspectorKey;
    static (bool Dark, DrawingBrush Brush)? patternCache;
    static DrawingBrush Pattern()
    {
        if (patternCache is { } cached && cached.Dark == App.Dark) return cached.Brush;
        var g = new GeometryDrawing(C("Grid"), null, new EllipseGeometry(new Point(2, 2), 1, 1));
        var brush = new DrawingBrush(g) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 14, 14), ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 14, 14) };
        brush.Freeze();
        patternCache = (App.Dark, brush);
        return brush;
    }
    string InspectorSignature()
    {
        var sel = Selected;
        return string.Concat(
            App.Dark ? "1" : "0", "|", En ? "1" : "0", "|",
            ActualHeight is > 0 and < 760 ? "1" : "0", "|",
            D.Title(En), "|", D.Collection, "|",
            (int)D.Fill, "|", D.Color, "|", D.End, "|",
            (int)D.Finish, "|", D.Symbol, "|",
            sel.Length, "|", sel.Length == 1 ? sel[0] : "", "|",
            HasAssignments ? "1" : "0");
    }
    void UpdateInspector(System.Windows.Media.Imaging.BitmapSource preview)
    {
        if (inspectorArt != null && inspectorKey == InspectorSignature())
        {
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
        var field = new Grid { Height = ActualHeight is > 0 and < 760 ? 138 : 183, Background = Pattern(), ClipToBounds = true };
        var art = inspectorArt = Pic(preview ?? Painter.Draw(D, 256), field.Height - 16);
        field.Children.Add(art);
        var zoom = Key("\uE740", L("Comparar y ver tamaños", "Compare and view sizes"), Compare);
        zoom.VerticalAlignment = VerticalAlignment.Top; zoom.HorizontalAlignment = HorizontalAlignment.Right;
        field.Children.Add(Gap(zoom, 0, 5, 4));
        var badge = Box(T("256 px", 11, "Muted"), "Field", 4, false, 5);
        badge.HorizontalAlignment = HorizontalAlignment.Left; badge.VerticalAlignment = VerticalAlignment.Bottom;
        field.Children.Add(Gap(badge, 9, 0, 0, 9));
        section.Children.Add(Box(field, "Canvas", 0, true, 12));
        var edit = Key("\uE70F", Pages[3], () => Navigate(3), "Accent");
        var name = Stack(T(D.Title(En), 18, "Text", true), Gap(T(D.Collection, 12, "Muted"), 0, 2));
        section.Children.Add(Gap(Split(name, edit), 0, 13));
        section.Children.Add(RuleLine());
        section.Children.Add(Split(T(L("Relleno", "Fill"), 14, "Text", true), FillChoice()));
        section.Children.Add(Gap(ColorBoxes(), 0, 11));
        section.Children.Add(Gap(PaletteRow(Swatches), 0, 10));
        section.Children.Add(Heading(L("Acabado", "Finish")));
        section.Children.Add(Box(Tabs(En ? ["Satin", "Matte", "Glass", "Metal"] : ["Satén", "Mate", "Cristal", "Metal"], (int)D.Finish,
            i => Edit(D with { Finish = (Finish)i })), "Field", 3, true, 9));
        section.Children.Add(Heading(L("Símbolo", "Symbol")));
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
            var b = B(path, () => SetSymbol(symbol), Catalog.All.First(d => d.Symbol == symbol).Title(En), D.Symbol == symbol ? "Tint" : "Field");
            b.Margin = new Thickness(2); symbols.Children.Add(b);
        }
        symbols.Children.Add(Gap(Key("\uE712", L("Más símbolos", "More symbols"), () => Symbols(false)), 3));
        section.Children.Add(symbols);
        var open = ActionButton(L("Editar capas y efectos", "Edit layers and effects"), "\uE8FD", () => { editorTab = 2; Navigate(3); });
        section.Children.Add(Gap(open, 0, 15, 0, 16));

        var bottom = Stack();
        var dest = Selected.Length == 0 ? L("Elegir carpetas", "Choose folders") : Selected.Length == 1 ? Path.GetFileName(Selected[0]) : L($"{Selected.Length} carpetas", $"{Selected.Length} folders");
        var destButton = B(Split(Split(Gap(I("\uE8B7", 16, "Accent"), 0, 0, 9), T(dest, 13, "Text", true), Dock.Left), I("\uE76C", 12, "Muted")),
            () => { if (Selected.Length == 0) PickFolders(); else Navigate(1); }, Selected.Length == 1 ? Selected[0] : dest);
        destButton.HorizontalContentAlignment = HorizontalAlignment.Stretch; destButton.Padding = M(0, 7);
        bottom.Children.Add(destButton);
        if (HasAssignments) bottom.Children.Add(Body(L("Incluye diseños asignados", "Includes assigned designs")));
        var apply = ActionButton(Selected.Length == 0 ? L("Aplicar a carpeta", "Apply to folder") : L("Aplicar cambios", "Apply changes"), "\uE73E", () => Apply(false), true);
        apply.Height = 42;
        var save = Key("\uE74E", L("Guardar preset", "Save preset") + " · Ctrl S", SavePreset); save.Background = C("Field");
        save.Width = 42; save.Height = 42; save.BorderBrush = C("Line");
        bottom.Children.Add(Gap(Split(apply, Gap(save, 8)), 0, 6));
        var foot = Box(Gap(bottom, 19, 6, 19, 16), "Panel", 0, false, 0); foot.BorderThickness = M(0, 1);
        panel.Children.Add(Docked(foot, Dock.Bottom));
        panel.Children.Add(Scroll(Gap(section, 19, 0, 19)));
        inspectorKey = InspectorSignature();
        inspector.Child = panel;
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
        string[] opts = En ? ["Solid", "Linear", "Radial"] : ["Sólido", "Lineal", "Radial"];
        var b = Choice(opts[(int)D.Fill], opts, i => Edit(D with { Fill = (Fill)i }), (int)D.Fill); b.Width = 115; return b;
    }
    UniformGrid ColorBoxes()
    {
        var grid = new UniformGrid { Rows = 1 };
        foreach (var hex in D.Fill == Fill.Solid ? new[] { D.Color } : new[] { D.Color, D.End })
        {
            int n = grid.Children.Count;
            var b = B(H(Swatch(hex, 18), Gap(T(hex.ToUpperInvariant(), 12, "Text", true), 6)), () => ColorPicker(hex, s => Edit(n == 0 ? D with { Color = s } : D with { End = s })), hex, "Field");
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
    void Symbols(bool badge)
    {
        var grid = new UniformGrid { Columns = 8 };
        foreach (var d in Catalog.All)
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = Painter.GlyphGeometry(d.Symbol),
                Stroke = C("Text"),
                StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Height = 22,
                Width = 22,
                Stretch = Stretch.Uniform
            };
            var b = B(path, () => { Dismiss(); if (badge) Edit(D with { Badge = d.Symbol }); else SetSymbol(d.Symbol); }, d.Title(En), "Field");
            b.Height = 45; grid.Children.Add(Gap(b, 2, 2, 2, 2));
        }
        Modal(badge ? L("Insignia", "Badge") : L("Símbolo", "Symbol"), grid);
    }
    void ColorPicker(string hex, Action<string> commit)
    {
        var color = ColorsEx.Parse(hex);
        var chip = Box(null, hex, 0, true); chip.Height = 68;
        var field = Field(hex, "HEX"); field.MaxLength = 7;
        var panel = Stack(chip, Heading("HEX"), field);
        var sample = Pic(Painter.Draw(D, 160), 114);
        panel.Children.Insert(0, sample);
        void Paint()
        {
            var next = ColorsEx.Hex(color);
            Design design = hex == D.Color ? D with { Color = next } : hex == D.End ? D with { End = next } : hex == D.Middle ? D with { Middle = next } : D with { Ink = next };
            sample.Source = Painter.Draw(design, 160);
        }
        int mode = 0;
        var sliders = Stack();
        string[] names = ["R", "G", "B", "H", "S", "L"];
        void Refresh()
        {
            sliders.Children.Clear();
            var (h, s, l) = ColorsEx.Hsl(color);
            double[] values = [color.R, color.G, color.B, h, s * 100, l * 100];
            for (int i = 0; i < 3; i++)
            {
                int n = i + mode * 3;
                sliders.Children.Add(Range(names[n], 0, n < 3 ? 255 : n == 3 ? 360 : 100, Math.Round(values[n]), 1, v =>
                {
                    values[n] = v;
                    color = mode == 0 ? Color.FromRgb((byte)values[0], (byte)values[1], (byte)values[2]) : ColorsEx.FromHsl(values[3], values[4] / 100, values[5] / 100);
                    field.Text = ColorsEx.Hex(color); chip.Background = C(field.Text); Paint();
                }));
            }
        }
        field.TextChanged += (_, _) => { if (field.IsKeyboardFocusWithin && field.Text.Length == 7) try { color = ColorsEx.Parse(field.Text); chip.Background = C(field.Text); Paint(); Refresh(); } catch (FormatException) { } };
        panel.Children.Add(Gap(Choice("RGB", ["RGB", "HSL"], i => { mode = i; Refresh(); }, 0), 0, 15));
        panel.Children.Add(sliders); Refresh();
        Modal(L("Elegir color", "Choose color"), panel, () => { var value = ColorsEx.Hex(ColorsEx.Parse(field.Text)); Dismiss(); commit(value); });
        field.Focus(); field.SelectAll();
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
        var folderLabel = Selected.Length > 0 ? Path.GetFileName(Selected[0]) : active.Title(En);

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
            toggleHost.Child = Tabs(En ? ["Explorer Dark", "Explorer Light"] : ["Explorador oscuro", "Explorador claro"], darkSim ? 0 : 1, i => { darkSim = i == 0; RenderExplorerSim(); });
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
