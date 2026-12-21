using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Studio.Art;
using Studio.Core;
using System.IO;
using Microsoft.Win32;

namespace Studio.App;

internal partial class MainWindow
{
    int editorTab;
    Layer layer = Layer.Symbol;
    Image? canvasPreview;
    Border? editorAura;
    readonly List<Image> samples = [];
    FrameworkElement SizeStrip()
    {
        // The inspector already displays the large preview. Use the canvas here
        // to compare small icon rasters without changing the selected preview size.
        var board = new Grid { Height = 166, Background = Pattern(), ClipToBounds = true };
        editorAura = PreviewLight(12);
        board.Children.Add(editorAura);
        var sizes = new Grid { Margin = M(8, 0, 34) };
        foreach (int n in new[] { 16, 32, 48, 64, 128 })
        {
            sizes.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(n == 128 ? 1.4 : 1, GridUnitType.Star),
                MinWidth = n
            });
            var art = Pic(Painter.Draw(D, n), n);
            samples.Add(art);
            var label = T($"{n} px", 11.5, "Muted", true);
            label.TextAlignment = TextAlignment.Center;
            var frame = new Grid { Height = 128, Children = { art } };
            var cell = Stack(frame, label);
            cell.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(cell, sizes.Children.Count);
            sizes.Children.Add(cell);
        }
        board.Children.Add(sizes);
        var expand = Key("\uE740", L("Comparar tamaños", "Compare sizes"), Compare);
        expand.HorizontalAlignment = HorizontalAlignment.Right;
        expand.VerticalAlignment = VerticalAlignment.Top;
        board.Children.Add(Gap(expand, 0, 6, 6));
        return Gap(Box(board, "Canvas", 0, true, 12), 0, 13);
    }

    FrameworkElement Stage(bool interactive)
    {
        var size = interactive ? 218 : 154;
        var art = canvasPreview = Pic(Painter.Draw(D, 256), size);
        var board = new Grid { Height = size + 24, Background = Pattern(), ClipToBounds = true };
        editorAura = PreviewLight(12);
        board.Children.Add(editorAura);
        board.Children.Add(art);
        var expand = Key("\uE740", L("Comparar tamaños", "Compare sizes"), Compare);
        expand.HorizontalAlignment = HorizontalAlignment.Right; expand.VerticalAlignment = VerticalAlignment.Top;
        board.Children.Add(Gap(expand, 0, 8, 7));
        if (editorTab == 1) DirectShape(art, board);
        if (interactive && !D.IsPinned(layer))
        {
            var hint = Box(T(L("Arrastra la capa activa", "Drag the active layer"), 12, "Muted"), "Field", 6, false, 6);
            hint.HorizontalAlignment = HorizontalAlignment.Left; hint.VerticalAlignment = VerticalAlignment.Bottom; hint.IsHitTestVisible = false;
            board.Children.Add(Gap(hint, 8, 0, 0, 8));
            art.Cursor = Cursors.SizeAll;
            Point anchor = default;
            Placement original = new();
            Design seed = D;
            art.MouseLeftButtonDown += (_, e) =>
            {
                original = D.Positions[(int)layer]; anchor = e.GetPosition(board); seed = D;
                art.CaptureMouse(); e.Handled = true;
            };
            Placement At(Point pt) => original with
            {
                X = Math.Clamp(original.X + (pt.X - anchor.X) * 256 / size, -128, 128),
                Y = Math.Clamp(original.Y + (pt.Y - anchor.Y) * 256 / size, -128, 128)
            };
            art.MouseMove += (_, e) =>
            {
                if (!art.IsMouseCaptured) return;
                var arr = seed.Positions.ToArray(); arr[(int)layer] = At(e.GetPosition(board));
                art.Source = Painter.Draw(seed with { Positions = arr }, 256);
            };
            art.MouseLeftButtonUp += (_, e) =>
            {
                if (!art.IsMouseCaptured) return;
                art.ReleaseMouseCapture();
                Place(layer, At(e.GetPosition(board)), true); e.Handled = true;
            };
        }
        else
        {
            var small = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = M(16) };
            foreach (int n in new[] { 16, 32, 48 })
            {
                var sample = Pic(Painter.Draw(D, n), n); samples.Add(sample);
                var cell = H(sample, Gap(T($"{n} px", 11, "Muted"), 7));
                small.Children.Add(Gap(cell, 0, 3, 0, 3));
            }
            board.Children.Add(small);
        }
        return Gap(Box(board, "Card", 0, true, 12), 0, 13, 0, 0);
    }
    void Editor(StackPanel body, bool toolsOnly = false)
    {
        if (!toolsOnly) body.Children.Add(Box(Tabs(Lang.Labels(["Superficie", "Silueta", "Capas", "Exportar"], ["Surface", "Shape", "Layers", "Export"]),
            editorTab, i => { editorTab = i; BuildPage(); }), "Field", 4));
        void Add(UIElement el) => body.Children.Add(el);
        void Pair(FrameworkElement first, FrameworkElement second) => Add(Gap(new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Children = { Gap(first, 0, 0, 4), Gap(second, 4) } }, 0, 10));
        void Slider(string es, string en, double min, double max, double value, Action<double> change) => Add(Range(L(es, en), min, max, value, 1, change));
        void Live(Design design) => Edit(design, false);
        if (!toolsOnly && editorTab == 0 && !vm.Prefs.SuperDock) Add(SizeStrip());
        else if (!toolsOnly && editorTab != 3) Add(Stage(editorTab == 2));
        switch (editorTab)
        {
            case 0:
                if (toolsOnly && !InAtelier) Add(Gap(FillChoice(), 0, 10));
                else if (!toolsOnly)
                {
                    Add(Heading(L("Color de la carpeta", "Folder color")));
                    Add(Split(ColorBoxes(out refreshEditorColors), Gap(FillChoice(), 10)));
                }
                if (D.Fill != Fill.Solid)
                {
                    if (!InAtelier) Add(Gap(Check(L("Punto de color intermedio", "Middle color stop"), D.Middle != null,
                        value => Edit(D with { Middle = value ? ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(D.Color), ColorsEx.Parse(D.End), .5)) : null })), 0, 14));
                    if (D.Middle != null)
                    {
                        if (!InAtelier) Add(Gap(ActionButton(D.Middle, "\uE790", () => ColorPicker(D.Middle!, v => Edit(D with { Middle = v }), v => D with { Middle = v })), 0, 9));
                        Slider("Posición (%)", "Position (%)", 1, 99, D.Stop * 100, v => Live(D with { Stop = v / 100 }));
                    }
                    if (D.Fill == Fill.Linear) Slider("Ángulo (°)", "Angle (°)", 0, 360, D.Angle, v => Live(D with { Angle = v }));
                }
                Add(Heading(L("Material y textura", "Material & texture")));
                string[] textures = Lang.Labels(
                    ["Lisa", "Grano", "Rayas", "Puntos", "Malla", "Magma volcánico", "Hielo ártico", "Nebulosa estelar", "Madera", "Cuero", "Metal cepillado", "Fibra de carbono", "Aurora boreal"],
                    Localization.Textures);
                if (InAtelier) Add(Gap(TexturePreviews(textures), 0, 0, 0, 6));
                Add(Choice(textures[(int)D.Texture], textures, i => Edit(D with { Texture = (Texture)i }), (int)D.Texture));
                Slider("Opacidad (%)", "Opacity (%)", 0, 100, D.Opacity * 100, v => Live(D with { Opacity = v / 100 }));
                Slider("Sombra (%)", "Shadow (%)", 0, 100, D.Shadow * 100, v => Live(D with { Shadow = v / 100 }));
                Slider("Iluminación (%)", "Lighting (%)", 0, 100, D.Light * 100, v => Live(D with { Light = v / 100 }));
                Add(Gap(Split(T(L("Paleta desde imagen", "Palette from image"), toolsOnly ? 12 : 14, "Text", true),
                    ActionButton(L("Extraer colores", "Extract colors"), "\uE91B", () => Import(null, true))), 0, 14));
                break;
            case 1:
                string[] allShapes = Lang.Labels(
                    ["Clásica", "Suave", "Biselada", "Tarjeta", "Personalizada", "Windows 11", "Archivador", "Sobre", "Cuaderno", "Mínima",
                       "Estuche", "Portafolio", "Cartera", "Archivo", "Maletín", "Pinza", "Hebilla", "Prisma",
                       "Commits", "Cremallera", "Paquete", "Espiral", "Recorte", "Kintsugi",
                       "Claqueta", "Vinilo", "Polaroid", "Muestrario", "Casete", "Boceto",
                       "Billete", "Tarjeta", "Cesta", "Calendario", "Planos", "Libro",
                       "Terminal", "Circuito", "Servidor", "Cartucho", "Bóveda", "Nube",
                       "Maletín Pro", "Postal", "Matraz", "Botánica", "Cápsula", "Origami",
                       "Calculadora", "Tablilla", "Juego de geometría", "Cristalería", "Diploma", "Cartas de idioma",
                       "Objetivo de cámara", "Paleta de pintor", "Sobre con billete", "Tira de película", "Lienzo", "Estuche de pinceles",
                       "Caja de recetas", "Caja de herramientas", "Botiquín", "Maceta", "Pecera", "Maleta", "Fiambrera", "Cafetera",
                       "Hucha", "Libro mayor", "Caja registradora", "Tarro de monedas", "Caja fuerte", "Certificado",
                       "Caja de manzanas", "Carpeta de facturas", "Bola de nieve", "Paraguas", "Calabaza", "Caja de regalo", "Carta de amor", "Tarta", "Pasaporte", "Despertador", "Cañón de confeti"],
                    Localization.Shapes);
                void AddModelGroup(string title, int from, int count)
                {
                    Add(Heading(title));
                    var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = toolsOnly ? 3 : 6 };
                    for (int index = from; index < from + count; index++)
                    {
                        var model = (Shape)index;
                        var label = allShapes[index];
                        bool on = D.Shape == model;
                        var sample = Catalog.All.FirstOrDefault(x => x.Shape == model);
                        var preview = Silhouette(model) with
                        {
                            Image = null, Label = "", Badge = "",
                            Color = sample?.Color ?? D.Color, End = sample?.End ?? D.End,
                            Texture = sample?.Texture ?? Texture.Smooth, Finish = sample?.Finish ?? Finish.Satin
                        };
                        var icon = Pic(null, 46);
                        pending.Add((icon, preview, 96));
                        var name = T(label, 11, on ? "Text" : "Muted", on);
                        name.TextAlignment = TextAlignment.Center;
                        var button = B(Stack(icon, name), () => Edit(Silhouette(model)), label, on ? "Tint" : null);
                        System.Windows.Automation.AutomationProperties.SetAutomationId(button, "Shape-" + model);
                        button.Padding = new Thickness(2, 6, 2, 6);
                        button.BorderBrush = on ? C("Accent") : Brushes.Transparent;
                        grid.Children.Add(Gap(button, 2, 2, 2, 2));
                    }
                    Add(grid);
                }
                AddModelGroup(L("Táctiles · objetos (37)", "Tactile · objects (37)"), 48, 37);
                AddModelGroup(L("Táctiles · clásicos (30)", "Tactile · classics (30)"), 18, 30);
                AddModelGroup(L("Artesanales (8)", "Craft physical models (8)"), 10, 8);
                AddModelGroup(L("Siluetas base (10)", "Base silhouettes (10)"), 0, 10);
                if (D.Shape == Shape.Native)
                {
                    Add(Gap(ActionButton(L("Base limpia de un color", "Clean single-color base"), "\uE790", () =>
                    {
                        var positions = new Placement[] { new(Visible: false), new(), new(), new() };
                        Edit(new Design
                        {
                            Name = "Esencial", English = "Essential", Shape = Shape.Native, Color = D.Color, End = D.Color,
                            Fill = Fill.Solid, Paper = false, Effect = Embellish.Ink, Edge = 1.5, Shadow = .22, Light = .22,
                            Symbol = D.Symbol, Positions = positions, GlyphStyle = GlyphStyle.Adaptive,
                            Ink = ColorsEx.Hsl(ColorsEx.Parse(D.Color)).L > .69 ? "#212133" : "#FFFFFF"
                        });
                    }), 0, 9));
                }
                if (D.Shape == Shape.Custom)
                {
                    Add(Gap(Body(L("Traza el frente en coordenadas 0–256 con comandos de ruta SVG.", "Draw the front in a 0–256 grid with SVG path commands.")), 0, 10));
                    var path = Field(D.Outline, "SVG d", s => { SafeImage.PathGeometry(s); Live(D with { Outline = s }); });
                    path.MaxLength = 8000; path.TextWrapping = TextWrapping.Wrap; Add(Gap(path, 0, 8));
                }
                else if (D.Shape < Shape.Custom) Slider("Altura del frente", "Front offset", -20, 25, D.Flap, v => Live(D with { Flap = v }));
                if (D.Shape <= Shape.Native) Slider("Ancho de la pestaña", "Tab width", -40, 50, D.Tab, v => Live(D with { Tab = v }));
                if (D.Shape <= Shape.Custom) Add(Gap(Check(L("Hoja interior", "Paper insert"), D.Paper, v => Live(D with { Paper = v })), 0, 14));
                SculptControls(body);
                Add(GlyphStyles());
                Add(Heading(L("Relieve del símbolo", "Symbol finish")));
                string[] effects = Lang.Labels(["Tinta", "Recorte", "Relieve", "Grabado"], ["Ink", "Cutout", "Raised", "Engraved"]);
                Add(Choice(effects[(int)D.Effect], effects, i => Edit(D with { Effect = (Embellish)i }), (int)D.Effect));
                Add(Gap(ActionButton(L("Elegir símbolo", "Choose symbol"), "\uE8F1", () => Symbols(false)), 0, 10));
                break;
            case 2:
                string[] names = Lang.Labels(["Símbolo", "Texto", "Imagen", "Insignia"], ["Symbol", "Text", "Image", "Badge"]);
                Add(Heading(L("Orden de capas · superior primero", "Layer order · top first")));
                foreach (var (index, k) in D.Order.Index().Reverse())
                {
                    void Move(int by)
                    {
                        var order = D.Order.ToArray(); (order[index], order[index + by]) = (order[index + by], order[index]);
                        Edit(D with { Order = order });
                    }
                    var up = Key("\uE70E", L("Subir", "Move up"), () => Move(1)); up.IsEnabled = index < 3;
                    var down = Key("\uE70D", L("Bajar", "Move down"), () => Move(-1)); down.IsEnabled = index > 0;
                    var pos = D.Positions[(int)k];
                    up.IsEnabled = up.IsEnabled && !D.IsPinned(k) && !D.IsPinned(D.Order[index + 1]);
                    down.IsEnabled = down.IsEnabled && !D.IsPinned(k) && !D.IsPinned(D.Order[index - 1]);
                    var show = Key(pos.Visible ? "\uE890" : "\uE7B3", L("Visibilidad", "Visibility"), () => Place(k, pos with { Visible = !pos.Visible }, true));
                    show.IsEnabled = !D.IsPinned(k);
                    var pick = B(T(names[(int)k], 13, k == layer ? "Accent" : "Text", true), () => { layer = k; RebuildEditor(); }, names[(int)k]);
                    pick.HorizontalContentAlignment = HorizontalAlignment.Left;
                    Add(Gap(Box(Split(pick, H(up, down, PositionLock(k), show)), k == layer ? "Tint" : "Card", 2, false, 8), 0, 0, 0, 4));
                }
                Add(Heading(names[(int)layer]));
                switch (layer)
                {
                    case Layer.Symbol:
                        Add(GlyphStyles());
                        Pair(ActionButton(L("Símbolo", "Symbol"), "\uE8F1", () => Symbols(false)), ActionButton(D.SymbolInk ?? D.Ink, "\uE790", () => ColorPicker(D.SymbolInk ?? D.Ink, v => Edit(WithSymbolInk(v)), WithSymbolInk))); break;
                    case Layer.Badge:
                        Pair(ActionButton(L("Insignia", "Badge"), "\uE734", () => Symbols(true)), B(L("Quitar", "Clear"), () => Edit(D with { Badge = "" }), null, "Field")); break;
                    case Layer.Text:
                        var label = Field(D.Label, L("Texto o emoji", "Text or emoji"), v => Live(D with { Label = v })); label.MaxLength = 10;
                        Add(Body(L("Hasta 10 caracteres o emojis. Pulsa Intro para confirmar.", "Up to 10 characters or emoji. Press Enter to commit.")));
                        Pair(label, ActionButton(D.Ink, "\uE790", () => ColorPicker(D.Ink, v => Edit(D with { Ink = v }), v => D with { Ink = v }))); break;
                    case Layer.Image:
                        Pair(ActionButton(L("Importar", "Import"), "\uE8B5", () => Import()), B(L("Quitar", "Clear"), () => Edit(D with { Image = null, FullImage = false, CoverArt = false }), null, "Field"));
                        if (D.Image != null)
                        {
                            Add(Gap(ActionButton(L("Guardar en mi biblioteca", "Save to my library"), "\uE74E", SavePersonal), 0, 10));
                            Add(Gap(Check(L("Carátula en el frente", "Front cover art"), D.CoverArt, v => Edit(D with { CoverArt = v, FullImage = false })), 0, 12));
                            Add(Gap(Check(L("Reemplazar carpeta", "Replace folder"), D.FullImage, v => Edit(D with { FullImage = v, CoverArt = false })), 0, 8));
                            Add(Gap(ActionButton(L("Tintar carpeta desde imagen", "Tint folder from image"), "\uE790", () => Edit(D.WithCover(D.Image!, true))), 0, 10));
                        }
                        if (D.FullImage) return;
                        break;
                }
                if (D.IsPinned(layer))
                {
                    Add(Body(L("Posición bloqueada", "Position locked", "位置已锁定")));
                    break;
                }
                Placement P() => D.Positions[(int)layer];
                Slider("Posición X", "X position", -128, 128, P().X, v => Place(layer, P() with { X = v }));
                Slider("Posición Y", "Y position", -128, 128, P().Y, v => Place(layer, P() with { Y = v }));
                Slider("Escala (%)", "Scale (%)", 10, 300, P().Scale * 100, v => Place(layer, P() with { Scale = v / 100 }));
                Slider("Rotación (°)", "Rotation (°)", -180, 180, P().Angle, v => Place(layer, P() with { Angle = v }));
                Slider("Opacidad (%)", "Opacity (%)", 0, 100, P().Opacity * 100, v => Place(layer, P() with { Opacity = v / 100 }));
                break;
            case 3:
                Add(Heading(L("Archivos de imagen", "Image files")));
                Add(Body(L("ICO incluye 16, 24, 32, 48, 64, 128 y 256 px. PNG se exporta a 512 px.", "ICO contains 16, 24, 32, 48, 64, 128 and 256 px. PNG exports at 512 px.")));
                Pair(ActionButton("PNG", "\uE74E", () => Export(false)), ActionButton("ICO", "\uE74E", () => Export(true)));
                Add(Gap(ActionButton(L("Comparar tamaños", "Compare sizes"), "\uE740", Compare), 0, 12));
                Add(Heading(L("Diseño editable", "Editable design")));
                if (toolsOnly) Add(Gap(ActionButton(L("Exportar preset", "Export preset"), "\uE898", () => ExportPack([D])), 0, 10));
                else Pair(ActionButton(L("Guardar preset", "Save preset"), "\uE74E", SavePreset), ActionButton(L("Exportar preset", "Export preset"), "\uE898", () => ExportPack([D])));
                break;
        }
    }

    Design WithSymbolInk(string value) => D.GlyphStyle == GlyphStyle.Sticker || D.SymbolInk != null
        ? D with { SymbolInk = value } : D with { Ink = value };

    void Place(Layer k, Placement p, bool refresh = false)
    {
        Edit(WithPlacement(D, k, p), refresh);
    }
    internal void Import(string? file = null, bool palette = false)
    {
        try
        {
            if (file == null)
            {
                var dialog = new OpenFileDialog { Filter = "PNG, SVG, ICO, JPEG|*.png;*.svg;*.ico;*.jpg;*.jpeg" };
                if (dialog.ShowDialog(this) != true) return;
                file = dialog.FileName;
            }
            var png = SafeImage.Import(file);
            if (palette)
            {
                var colors = SafeImage.Palette(png);
                if (colors.Length == 0) throw new InvalidDataException(L("Imagen transparente", "Transparent image", "图片完全透明"));
                Modal(L("Elegir tono", "Choose a tone"), PaletteRow(colors));
                return;
            }
            UseImage(png);
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
    }
    void UseImage(byte[] png)
    {
        var pos = D.Positions.ToArray(); pos[0] = pos[0] with { Visible = false }; pos[2] = new();
        vm.Edit(D with { Image = png, FullImage = false, CoverArt = false, Positions = pos });
        editorTab = 2; layer = Layer.Image; if (Modern) studioTool = 4; Navigate(3);
    }
    void Export(bool ico)
    {
        var dialog = new SaveFileDialog { FileName = "Cromaleta", Filter = ico ? "ICO|*.ico" : "PNG|*.png", OverwritePrompt = true };
        if (dialog.ShowDialog(this) != true) return;
        SaveExport(dialog.FileName, ico ? Painter.Ico(D) : Painter.Png(Painter.Draw(D, 512)));
    }
    void SaveExport(string path, byte[] data)
    {
        try
        {
            string name = Path.GetFileName(path);
            if (Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".ico" or ".cromapack" or ".zip")) throw new InvalidDataException("PNG / ICO / CROMAPACK / ZIP");
            if (name.StartsWith("cm-", StringComparison.OrdinalIgnoreCase) || name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)
                || File.Exists(path) && (File.GetAttributes(path) & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.ReadOnly)) != 0
                || path.StartsWith(vm.Engine.History.Root + "\\", StringComparison.OrdinalIgnoreCase)) throw new UnauthorizedAccessException(name);
            Journal.Atomic(path, data, true);
            Alert(L("Exportado", "Exported") + " · " + name);
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
    }
}
