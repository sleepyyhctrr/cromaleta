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
    int inspectorTab; // 0 = Color & Finish, 1 = Sticker & Layers
    static readonly int[] StageSizes = [256, 48, 32, 16];
    Button? inspectorUndo, inspectorRedo;
    (int, int, UiLanguage, int, Fill, int)? inspectorKey;
    Design? displayed;
    TextBlock? designTitle, designCollection;
    Border? quickSymbols, finishOptions, stickerHost;
    static (int Theme, DrawingBrush Brush)? patternCache;
    static DrawingBrush Pattern()
    {
        if (patternCache is { } cached && cached.Theme == App.CurrentTheme) return cached.Brush;
        var g = new GeometryDrawing(C("Grid"), null, new EllipseGeometry(new Point(2, 2), 1, 1));
        var brush = new DrawingBrush(g) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 14, 14), ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 14, 14) };
        brush.Freeze();
        patternCache = (App.CurrentTheme, brush);
        return brush;
    }
    Action? refreshColors, syncHsl;
    int InspectorDensity => ActualHeight switch { > 0 and < 716 => 0, >= 716 and < 812 => 1, _ => 2 };
    Action? refreshDestination;
    (int, int, UiLanguage, int, Fill, int) InspectorSignature()
        => (App.CurrentTheme, App.CurrentAccent, Lang, InspectorDensity, D.Fill, InStudio ? studioTool + 2 : inspectorTab);

    void RefreshDestination()
    {
        SyncSuperDockDestination();
        if (inspectorKey != InspectorSignature() || displayed != D) BuildInspector();
        else refreshDestination?.Invoke();
    }

    void UpdateInspector(System.Windows.Media.Imaging.BitmapSource preview)
    {
        if (InGallery || page is 0 or >= TimePage) return;
        if ((InStudio || inspectorArt != null) && displayed != null && inspectorKey == InspectorSignature())
        {
            // Reuse the controls and keep the scroll position while browsing the gallery.
            if (!InStudio && Lang.Title(displayed) != Lang.Title(D)) designTitle!.ToolTip = designTitle.Text = Lang.Title(D);
            if (!InStudio && displayed.Collection != D.Collection) designCollection!.Text = Lang.Category(D.Collection);
            if (displayed.Color != D.Color || displayed.End != D.End || displayed.Middle != D.Middle || displayed.Stop != D.Stop)
            {
                refreshColors?.Invoke();
                if (InStudio || displayed.Color != D.Color) syncHsl?.Invoke();
            }
            if ((displayed.Symbol != D.Symbol || displayed.Positions[0].Visible != D.Positions[0].Visible) && quickSymbols != null) quickSymbols.Child = QuickSymbols();
            if ((displayed.GlyphStyle != D.GlyphStyle || PositionOf(displayed, Layer.Symbol) != StickerPosition) && stickerHost != null)
                stickerHost.Child = StickerPositionBar();
            if (displayed.Finish != D.Finish)
            {
                if (finishOptions != null) finishOptions.Child = FinishTabs();
            }
            displayed = D;
            refreshPhoto?.Invoke();
            if (inspectorArt != null) inspectorArt.Source = stageSizeIdx == 0 ? preview : Painter.Draw(D, StageSizes[stageSizeIdx]);
            inspectorUndo!.IsEnabled = vm.CanUndo;
            inspectorRedo!.IsEnabled = vm.CanRedo;
            return;
        }
        BuildInspector(preview);
    }
    void BuildInspector(System.Windows.Media.Imaging.BitmapSource? preview = null)
    {
        if (InGallery || page is 0 or >= TimePage)
        {
            inspector.Child = null;
            inspectorKey = null; displayed = null;
            inspectorArt = ghostArt = null; stageAura = null;
            refreshColors = syncHsl = refreshDestination = refreshPhoto = null;
            quickSymbols = finishOptions = stickerHost = null;
            return;
        }
        var panel = new DockPanel();
        var undo = inspectorUndo = Key("\uE7A7", L("Deshacer", "Undo") + " · Ctrl Z", () => Step(false)); undo.IsEnabled = vm.CanUndo;
        var redo = inspectorRedo = Key("\uE7A6", L("Rehacer", "Redo") + " · Ctrl Y", () => Step(true)); redo.IsEnabled = vm.CanRedo;
        int density = InspectorDensity;
        double gap = density switch { 0 => 5, 1 => 8, _ => 12 };
        var edit = Key("\uE70F", Pages[3], () => Navigate(3), "Accent");
        designTitle = T(Lang.Title(D), 16, "Text", true);
        designTitle.ToolTip = designTitle.Text;
        designCollection = T(Lang.Category(D.Collection), 11.5, "Muted");
        var name = Stack(designTitle, Gap(designCollection, 0, 1));
        var title = InStudio ? Split(T(ToolNames[studioTool], 21, "Text", true), H(undo, redo)) : Split(name, H(edit, undo, redo));
        if (InStudio)
        {
            inspectorArt = ghostArt = null; stageAura = null;
            if (density > 0) gap += 3;
        }
        panel.Children.Add(Docked(Gap(title, 18, gap + 4, 12, gap + 3), Dock.Top));
        var section = Stack();
        if (InStudio)
        {
            if (!vm.Prefs.SmartDock)
            {
                var strip = ToolStrip(false);
                section.Children.Add(strip);
                section.SizeChanged += (_, _) => FitDock(strip, section.ActualWidth);
            }
        }
        else
        {
            section.Children.Add(InspectorStage(density, preview));
            var tabs = Tabs(Lang.Labels(["Color", "Sticker"], ["Color", "Sticker"]),
                inspectorTab, i => { if (i != inspectorTab) { inspectorTab = i; BuildInspector(); } });
            section.Children.Add(Gap(Box(tabs, "Field", 3, false, 10), 0, gap + 2));
        }
        refreshColors = syncHsl = refreshPhoto = null;
        finishOptions = quickSymbols = stickerHost = null;
        if (InAtelier) samples.Clear();
        if (InStudio && studioTool == PhotoTool)
        {
            PhotoPanel(section);
        }
        else if (InAtelier && studioTool == SizesTool)
        {
            AtelierSizes(section);
        }
        else if (InAtelier && studioTool == 3 && !advancedModels)
        {
            AtelierModels(section);
        }
        else if (InStudio && studioTool >= 2)
        {
            if (InAtelier && studioTool == 3)
            {
                var back = ActionButton(L("Modelos destacados", "Featured models", "精选模型"), "\uE76B", () => ShowShapes(false));
                AutomationProperties.SetAutomationId(back, "FeaturedModels");
                section.Children.Add(back);
            }
            pending.Clear();
            Editor(section, studioTool - 2);
        }
        else if ((InStudio ? studioTool : inspectorTab) == 0)
        {
            var label = L("Rueda y paletas", "Wheel & palettes");
            var paletteLink = B(H(I("\uE790", 14, "Accent"), Gap(T(label, 12, "Accent", true), 5)), () => Palettes(), label);
            paletteLink.HorizontalAlignment = HorizontalAlignment.Left;
            paletteLink.Padding = M(2, 5, 2, 5);
            section.Children.Add(Gap(Split(paletteLink, FillChoice()), 0, gap));
            section.Children.Add(Gap(InStudio ? StudioStops(out refreshColors) : ColorBoxes(out refreshColors), 0, gap));
            if (InAtelier && D.Fill != Fill.Solid) section.Children.Add(Gap(GradientControls(), 0, density == 0 ? 1 : 5));
            section.Children.Add(Gap(PaletteRow([.. Swatches.Take(7), WindowsColour()], editPoint: InAtelier), 0, gap));
            section.Children.Add(Gap(HslSliders(), 0, gap));
            if (density == 2) section.Children.Add(Gap(T(L("Acabado", "Finish"), 12, "Muted", true), 0, gap));
            section.Children.Add(Gap(finishOptions = Box(FinishTabs(), "Field", 3, false, 9), 0, density == 2 ? 6 : gap, 0, 4));
        }
        else
        {
            if (InAtelier) section.Children.Add(StickerLayers());
            int stickerStart = section.Children.Count;
            var symbolHeading = T(L("Símbolo rápido", "Quick symbol"), 12, "Muted", true);
            FrameworkElement symbolRow = InAtelier ? Split(symbolHeading, StickerColor()) : symbolHeading;
            section.Children.Add(Gap(symbolRow, 0, gap + 5, 0, 6));
            section.Children.Add(quickSymbols = new Border { Child = QuickSymbols() });
            symbolRow.IsEnabled = !StickerIsPhoto;
            // A photo is not lost by pressing a symbol. An emoji is changed for another one as a symbol is.
            quickSymbols.IsEnabled = !StickerIsPhoto || D.Stickers[ExtraIndex(D)].IsEmoji;
            section.Children.Add(Gap(T(L("Posición", "Position"), 12, "Muted", true), 0, gap + 6, 0, 6));
            section.Children.Add(stickerHost = new Border { Child = StickerPositionBar() });
            if (InStudio) AddStickerTools(section);
            if (Pinned(D, Layer.Symbol))
                for (int i = stickerStart; i < section.Children.Count; i++) section.Children[i].IsEnabled = false;
            var open = ActionButton(L("Editar capas y efectos", "Edit layers and effects"), "\uE8FD", () =>
            {
                if (InStudio) { SelectTool(4); return; }
                studioTool = 4;
                Navigate(3);
            });
            section.Children.Add(Gap(open, 0, InStudio && density == 0 ? 5 : gap + 10, 0, 6));
        }

        var bottom = Stack();
        var destination = T("", 13, "Text", true);
        var destButton = B(Split(Split(Gap(I("\uE8B7", 16, "Accent"), 0, 0, 9), destination, Dock.Left), I("\uE76C", 12, "Muted")),
            () => { if (vm.Checked.Count == 0) PickFolders(); else Navigate(1); });
        destButton.HorizontalContentAlignment = HorizontalAlignment.Stretch; destButton.Padding = M(0, 7);
        bottom.Children.Add(destButton);
        var assigned = Body(L("Incluye diseños asignados", "Includes assigned designs"));
        bottom.Children.Add(assigned);
        var apply = ActionButton("", "\uE73E", () => { if (vm.Checked.Count == 0) PickFolders(); else Apply(false); }, true, out var applyLabel);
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
            string action = n == 0
                ? (page == 2 ? L("Elegir carpeta para aplicar", "Choose folder to apply", "选择要应用的文件夹") : L("Aplicar a carpeta", "Apply to folder"))
                : L("Aplicar cambios", "Apply changes");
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
        var foot = new Border { Child = Gap(bottom, 18, 5, 18, gap + 3), BorderBrush = C("Line"), BorderThickness = M(0, 1) };
        panel.Children.Add(Docked(foot, Dock.Bottom));
        var scroll = Scroll(Gap(section, 18, 0, 18));
        AutomationProperties.SetAutomationId(scroll, "InspectorScroll");
        if (InStudio && studioTool == 3 && pending.Count > 0) WatchThumbnails(scroll);
        panel.Children.Add(scroll);
        toolsScroll = InStudio ? scroll : null;
        displayed = D;
        inspectorKey = InspectorSignature();
        inspector.Child = panel;
    }

    Border InspectorStage(int density, System.Windows.Media.Imaging.BitmapSource? preview)
    {
        double stageHeight = density switch { 0 => 112, 1 => 152, _ => 200 };
        var field = new Grid { Height = stageHeight, ClipToBounds = true };
        var stage = Box(field, "Canvas", 0, true, 12);
        stageAura = PreviewLight(12);
        field.Children.Add(stageAura);
        double VisualSize(int px) => px == 256 ? stageHeight - 14 : px;
        int size = StageSizes[stageSizeIdx];
        var art = inspectorArt = Pic(size == 256 && preview != null ? preview : Painter.Draw(D, size), VisualSize(size));
        field.Children.Add(art);
        ghostArt = Pic(null, art.Width);
        ghostArt.Opacity = 0; ghostArt.IsHitTestVisible = false; ghostArt.Visibility = Visibility.Collapsed;
        field.Children.Add(ghostArt);
        var zoom = Key("\uE740", L("Comparar y ver tamaños", "Compare and view sizes"), Compare);
        zoom.VerticalAlignment = VerticalAlignment.Top; zoom.HorizontalAlignment = HorizontalAlignment.Right;
        zoom.Background = C("Field");
        field.Children.Add(Gap(zoom, 0, 6, 6));

        string BgText() => stageBackdrop == 0 ? L("Fondo: Auto", "BG: Auto") : stageBackdrop == 1 ? L("Exp. Oscuro", "Dark Exp.") : L("Exp. Claro", "Light Exp.");
        var bg = new Button { Content = I("\uE793", 15), Background = C("Field"), Width = 32, Height = 31, Padding = new Thickness(6) };
        AutomationProperties.SetName(bg, L("Probar sobre Explorador oscuro o claro", "Preview on dark or light Explorer"));
        bg.Click += (_, _) => { stageBackdrop = (stageBackdrop + 1) % 3; ApplyStageBg(); };
        bg.HorizontalAlignment = HorizontalAlignment.Left; bg.VerticalAlignment = VerticalAlignment.Top;
        field.Children.Add(Gap(bg, 6, 6));
        void ApplyStageBg()
        {
            field.Background = stageBackdrop == 0 ? Pattern() : Brushes.Transparent;
            stage.Background = C(stageBackdrop switch { 1 => "#19191B", 2 => "#F5F6F8", _ => "Canvas" });
            stageAura.Visibility = stageBackdrop == 0 ? Visibility.Visible : Visibility.Collapsed;
            ((TextBlock)bg.Content).Foreground = C(stageBackdrop == 0 ? "Muted" : "Accent");
            bg.ToolTip = BgText();
            AutomationProperties.SetItemStatus(bg, BgText());
        }
        ApplyStageBg();
        var szCaption = T($"{size} px", 11, "Muted", true);
        var szBtn = B(szCaption, () =>
        {
            stageSizeIdx = (stageSizeIdx + 1) % StageSizes.Length;
            int px = StageSizes[stageSizeIdx];
            szCaption.Text = $"{px} px";
            art.Width = art.Height = ghostArt.Width = ghostArt.Height = VisualSize(px);
            art.Source = Painter.Draw(D, px);
        }, L("Cambiar tamaño de vista previa", "Cycle preview scale"), "Field");
        szBtn.Padding = M(7, 4, 7, 4);
        szBtn.HorizontalAlignment = HorizontalAlignment.Left; szBtn.VerticalAlignment = VerticalAlignment.Bottom;
        field.Children.Add(Gap(szBtn, 6, 0, 0, 6));
        return stage;
    }

    UniformGrid FinishTabs() => Tabs(Lang.Labels(["Satén", "Mate", "Cristal", "Metal"], ["Satin", "Matte", "Glass", "Metal"]),
        (int)D.Finish, i => Edit(D with { Finish = (Finish)i }));

    FrameworkElement StickerPositionBar()
    {
        var p = StickerPosition;
        int active = !p.Visible ? 0
            : p.X > 25 && p.Y > 15 ? 1
            : p.X < -25 && p.Y > 15 ? 2
            : p.X > 25 && p.Y < -10 ? 3
            : p.X < -25 && p.Y < -10 ? 4
            : 5;
        void Position(int slot)
        {
            if (slot == 0) { Place(Layer.Symbol, StickerPosition with { Visible = false }, true); return; }
            var current = StickerPosition;
            ApplySticker(ActiveSymbol, slot switch
            {
                1 => Corner(current, true, true),
                2 => Corner(current, false, true),
                3 => Corner(current, true, false),
                4 => Corner(current, false, false),
                _ => current with { X = 0, Y = 0, Scale = .82, Angle = 0 }
            });
        }
        var labels = Lang.Labels(
            ["Sin sticker", "Abajo a la derecha", "Abajo a la izquierda", "Arriba a la derecha", "Arriba a la izquierda", "Centro"],
            ["No sticker", "Bottom right", "Bottom left", "Top right", "Top left", "Center"]);
        var row = new UniformGrid { Rows = 1 };
        foreach (var (slot, label) in labels.Index())
        {
            var ink = slot == active ? "Accent" : "Muted";
            FrameworkElement symbol = I("\uE894", 16, ink);
            if (slot != 0)
            {
                var dot = new Border
                {
                    Width = 6, Height = 6, Background = C(ink), CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = slot switch { 1 or 3 => HorizontalAlignment.Right, 2 or 4 => HorizontalAlignment.Left, _ => HorizontalAlignment.Center },
                    VerticalAlignment = slot switch { 1 or 2 => VerticalAlignment.Bottom, 3 or 4 => VerticalAlignment.Top, _ => VerticalAlignment.Center }
                };
                symbol = new Border { Child = dot, BorderBrush = C(ink), BorderThickness = new Thickness(1.3),
                    Width = 22, Height = 17, CornerRadius = new CornerRadius(4), Padding = new Thickness(2) };
            }
            var b = B(symbol, () => Position(slot), label, slot == active ? "ActivePill" : null);
            b.Padding = new Thickness(2, 8, 2, 8);
            AutomationProperties.SetAutomationId(b, "StickerPosition-" + slot);
            row.Children.Add(b);
        }
        return Box(row, "Field", 3, false, 9);
    }

    FrameworkElement HslSliders()
    {
        var host = Stack();
        var tracks = new Slider[3];
        var values = new TextBlock[3];
        string[] labels = Lang.Labels(["Tono", "Saturación", "Luminosidad"], ["Hue", "Saturation", "Lightness"]);
        string[] ids = ["InspectorHue", "InspectorSaturation", "InspectorLightness"];
        bool syncing = false, writing = false;
        for (int i = 0; i < tracks.Length; i++)
        {
            bool fullLabel = InStudio && InspectorDensity > 0;
            var caption = T(fullLabel ? labels[i] : "HSL"[i].ToString(), fullLabel ? 12 : 11, "Muted", true);
            caption.Width = fullLabel ? 86 : 17;
            caption.ToolTip = labels[i];
            var value = values[i] = T("", 11.5, "Muted", true);
            value.TextAlignment = TextAlignment.Right;
            value.Width = 37;
            var slider = tracks[i] = new Slider
            {
                Style = (Style)FindResource("Spectrum"), IsMoveToPointEnabled = true,
                Maximum = i == 0 ? 360 : 100, SmallChange = 1, LargeChange = 10,
                Height = InStudio ? InspectorDensity switch { 0 => 24, 1 => 32, _ => 39 } : InspectorDensity switch { 0 => 23, 1 => 26, _ => 29 }
            };
            AutomationProperties.SetName(slider, labels[i]);
            AutomationProperties.SetAutomationId(slider, ids[i]);
            host.Children.Add(Split(caption, Split(slider, value), Dock.Left));
            var gesture = EditGesture.Of(slider);
            slider.ValueChanged += (_, _) =>
            {
                if (syncing) return;
                RefreshTracks();
                var hex = ColorsEx.Hex(ColorsEx.FromHsl(tracks[0].Value, tracks[1].Value / 100, tracks[2].Value / 100));
                if (hex == StopColor(ActiveStop)) return;
                // Keep the hue even across greys and preserve all other gradient stops.
                writing = true;
                try { vm.Edit(SetStop(ActiveStop, hex), !gesture.Continues); gesture.Record(); }
                finally { writing = false; }
            };
        }

        var spectrum = new LinearGradientBrush { EndPoint = new Point(1, 0) };
        for (int i = 0; i <= 6; i++)
            spectrum.GradientStops.Add(new GradientStop(ColorsEx.FromHsl(i * 60, .88, .55), i / 6d));
        spectrum.Freeze();
        tracks[0].Background = spectrum;
        void RefreshTracks()
        {
            double h = tracks[0].Value, s = tracks[1].Value / 100, l = tracks[2].Value / 100;
            for (int i = 0; i < values.Length; i++) values[i].Text = $"{tracks[i].Value:0}" + (i == 0 ? "°" : "%");
            tracks[1].Background = new LinearGradientBrush(ColorsEx.FromHsl(h, 0, l), ColorsEx.FromHsl(h, 1, l), 0);
            tracks[2].Background = new LinearGradientBrush(new GradientStopCollection {
                new(Colors.Black, 0), new(ColorsEx.FromHsl(h, s, .5), .5), new(Colors.White, 1)
            }, 0);
        }
        syncHsl = () =>
        {
            if (writing) return;
            syncing = true;
            try
            {
                var (h, s, l) = ColorsEx.Hsl(ColorsEx.Parse(StopColor(ActiveStop)));
                tracks[0].Value = h; tracks[1].Value = s * 100; tracks[2].Value = l * 100;
                RefreshTracks();
            }
            finally { syncing = false; }
        };
        syncHsl();
        return host;
    }

    UniformGrid QuickSymbols()
    {
        var symbols = new UniformGrid { Rows = 2, Columns = 6 };
        foreach (var symbol in new[] { ActiveSymbol, "spark", "heart", "code", "leaf", "music", "star", "docs", "camera", "brief", "home", "book" }.Distinct().Take(11))
        {
            bool selected = ActiveSymbol == symbol && StickerPosition.Visible && !StickerIsPhoto;
            var path = new System.Windows.Shapes.Path
            {
                Data = Painter.GlyphGeometry(symbol),
                Stroke = C(selected ? "Accent" : "Muted"),
                StrokeThickness = 1.7,
                Stretch = Stretch.Uniform,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Height = 17,
                Width = 17
            };
            var b = B(path, () => SetSymbol(symbol), L("Símbolo · ", "Symbol · ") + Lang.Symbol(symbol), selected ? "Tint" : "Field");
            AutomationProperties.SetAutomationId(b, "Sticker-" + symbol);
            if (InStudio) EnableStickerDrop(b, symbol);
            b.Padding = new Thickness(3); b.Height = 36;
            b.Margin = new Thickness(2); symbols.Children.Add(b);
        }
        symbols.Children.Add(Gap(Key("\uE712", L("Más símbolos", "More symbols"), () => Symbols()), 3));
        return symbols;
    }

    void Edit(Design design, bool rebuild = true)
    {
        vm.Edit(Refit(design), !continueSliderEdit);
        if (rebuild && page == 3) RebuildEditor();
    }
    void RebuildEditor()
    {
        if (InStudio)
        {
            // This one is brought up to date where it is, so the keyboard does not lose its place.
            if (studioTool == PhotoTool && refreshPhoto != null) { refreshPhoto(); refreshCanvas?.Invoke(); return; }
            double top = toolsScroll?.VerticalOffset ?? 0;
            BuildInspector();
            toolsScroll?.ScrollToVerticalOffset(top);
            refreshCanvas?.Invoke();
            return;
        }
        var offset = (center.Child as ScrollViewer)?.VerticalOffset ?? 0;
        BuildPage(); (center.Child as ScrollViewer)?.ScrollToVerticalOffset(offset);
    }
    Button FillChoice()
    {
        string[] opts = Lang.Labels(["Sólido", "Lineal", "Radial", "Cónico"], ["Solid", "Linear", "Radial", "Conic"]);
        var b = Choice(opts[(int)D.Fill], opts, i => Edit(D with { Fill = (Fill)i }), (int)D.Fill); b.Width = 114; return b;
    }
    UniformGrid ColorBoxes(out Action refresh)
    {
        var grid = new UniformGrid { Rows = 1 };
        var updates = new List<Action>(2);
        foreach (bool start in D.Fill == Fill.Solid ? new[] { true } : new[] { true, false })
        {
            string Hex() => start ? D.Color : D.End;
            Design Change(string value) => start ? D with { Color = value } : D with { End = value };
            var dot = Swatch(Hex(), 17);
            var label = T("", 12, "Text", true);
            var b = B(H(dot, Gap(label, 6)), () => ColorPicker(Hex(), value => Edit(Change(value)), Change), bg: "Field");
            b.Padding = new Thickness(3, 7, 3, 7); b.BorderBrush = C("Line");
            grid.Children.Add(Gap(b, start ? 0 : 4, 0, start && D.Fill != Fill.Solid ? 4 : 0));
            updates.Add(() =>
            {
                var hex = Hex();
                if (label.Text == hex) return;
                dot.Fill = C(hex);
                b.ToolTip = label.Text = hex.ToUpperInvariant();
                AutomationProperties.SetName(b, label.Text);
            });
        }
        refresh = () => { foreach (var update in updates) update(); };
        refresh();
        return grid;
    }
    static string WindowsColour() => ColorsEx.Hex(SystemColors.AccentColor);

    UniformGrid PaletteRow(IEnumerable<string> colors, bool editPoint = false)
    {
        var panel = new UniformGrid { Rows = 1 };
        foreach (string hex in colors)
        {
            int size = InStudio && InspectorDensity > 0 ? 27 : 22;
            string hint = editPoint && D.Fill != Fill.Solid
                ? hex + "    " + L("Mayús + clic para teñir todo", "Shift + click to tint all", "Shift + 单击为整体着色")
                : hex;
            // The last one is the colour that Windows has now.
            if (editPoint && hex == WindowsColour()) hint = L("Color de Windows", "Windows color", "Windows 主题色");
            var b = B(Swatch(hex, size), () =>
            {
                if (D.Fill == Fill.Solid) Edit(D with { Color = hex });
                else if (editPoint && !System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift))
                    Edit(SetStop(ActiveStop, hex));
                else Edit(D with
                {
                    Color = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.White, .30)),
                    End = ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(hex), Colors.Black, .17)),
                    Middle = null
                });
            }, hint);
            if (editPoint) AutomationProperties.SetAutomationId(b, "ColorChip-" + hex[1..]);
            b.Padding = new Thickness(2); panel.Children.Add(b);
        }
        return panel;
    }
    static Placement Corner(Placement current, bool right, bool bottom) => current with
    {
        Visible = true, X = right ? 76 : -76, Y = bottom ? 51 : -45,
        Scale = .44, Angle = right == bottom ? -6 : 6
    };

    void ApplySticker(string key, Placement placement) => Edit(StickerDesign(key, placement));

    Design StickerDesign(string key, Placement placement)
    {
        if (Pinned(D, Layer.Symbol)) return D;
        placement = placement with { Visible = true, Opacity = placement.Opacity == 0 ? 1 : placement.Opacity };
        int i = ExtraIndex(D);
        if (i >= 0) return D with { Stickers = StickerStack.Replace(D.Stickers, i, D.Stickers[i] with { Symbol = key, Position = placement,
            // Only another symbol takes the place of a picture. Moving it does not.
            Picture = key == D.Stickers[i].Symbol ? D.Stickers[i].Picture : null }) };
        var positions = D.Positions.ToArray();
        positions[0] = placement;
        // Cutout bypasses symbol painting. Restore it with the same undo step as the sticker.
        return D with
        {
            Symbol = key, GlyphStyle = GlyphStyle.Sticker, Positions = positions,
            Effect = D.Effect == Embellish.Cutout ? Embellish.Ink : D.Effect
        };
    }

    void SetSymbol(string key)
    {
        var p = StickerPosition;
        bool first = !p.Visible || (p.X == 0 && p.Y == 0 && p.Scale >= .95);
        ApplySticker(key, first ? Corner(p, true, true) : p);
    }
    bool continueSliderEdit;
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
            Foreground = C("Accent"),
            Height = 25
        };
        AutomationProperties.SetName(slider, label);
        var gesture = EditGesture.Of(slider);
        slider.ValueChanged += (_, _) =>
        {
            text.Text = slider.Value.ToString("0.##");
            var before = D;
            continueSliderEdit = gesture.Continues;
            try { change(slider.Value); }
            finally { continueSliderEdit = false; }
            if (before != D) gesture.Record();
        };
        return Gap(Stack(Split(T(label, 13, "Muted"), text), Gap(slider, 0, 4)), 0, 10);
    }

    void Compare()
    {
        if (InAtelier) { AtelierExplorer(); return; }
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

            var rightCol = Stack(Gap(Txt(L("Lista (24 px)", "List (24 px)"), 11, true), 0, 0, 0, 4), listRow, Gap(Txt(L("Detalles (16 px)", "Details (16 px)"), 11, true), 0, 2, 0, 4), detailsHeader, detailsRow);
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

/// <summary>One drag, or one key that is held down, is one step of the history. Otherwise a few seconds
/// of an arrow key would push out everything that was done before.</summary>
internal sealed class EditGesture
{
    bool dragging, pressed, recorded;
    internal bool Continues => (dragging || pressed) && recorded;
    internal void Record() => recorded = true;
    internal void Drag(bool on) { dragging = on; if (on) recorded = false; }
    internal void Press(bool repeat)
    {
        if (dragging || repeat && pressed) return;
        pressed = true;
        recorded = false;
    }
    internal void Release() => pressed = false;

    internal static EditGesture Of(UIElement control)
    {
        var gesture = new EditGesture();
        control.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => gesture.Drag(true)), true);
        control.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => gesture.Drag(false)), true);
        control.PreviewKeyDown += (_, e) => gesture.Press(e.IsRepeat);
        control.PreviewKeyUp += (_, _) => gesture.Release();
        control.LostKeyboardFocus += (_, _) => gesture.Release();
        return gesture;
    }
}
