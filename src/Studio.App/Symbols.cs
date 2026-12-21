using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;
using System.Globalization;

namespace Studio.App;

internal partial class MainWindow
{
    Design Silhouette(Shape shape)
    {
        var pos = shape >= Shape.CodeGrid
            ? [D.Positions[0] with { Visible = false }, D.Positions[1], D.Positions[2], D.Positions[3]]
            : D.Positions;
        return D with
        {
            Shape = shape, Front = new(), Rear = new(), FullImage = false,
            Paper = shape <= Shape.Custom && D.Paper,
            Tab = shape == Shape.Native ? 0 : D.Tab,
            Positions = pos
        };
    }

    UIElement GlyphStyles() => Stack(Heading(L("Trazo del símbolo", "Symbol style")),
        Box(Tabs(Lang.Labels(["Adaptativo", "Línea", "Intenso", "Sticker"], ["Adaptive", "Outline", "Bold", "Sticker"]),
            (int)D.GlyphStyle, i => { if (i == (int)GlyphStyle.Sticker) SetSymbol(D.Symbol); else Edit(D with { GlyphStyle = (GlyphStyle)i }); }), "Field", 3));

    void Symbols(bool badge)
    {
        var field = Field("", L("Buscar símbolo", "Search symbols"));
        var grid = new UniformGrid { Columns = 9 };
        var count = Count(0);
        const int pageSize = 45;
        int offset = 0;
        Button back = null!, next = null!;
        back = Key("\uE76B", L("Anterior", "Previous"), () => { offset -= pageSize; Draw(); });
        next = Key("\uE76C", L("Siguiente", "Next"), () => { offset += pageSize; Draw(); });
        void Draw()
        {
            grid.Children.Clear();
            string term = field.Text.Trim();
            var matches = Catalog.Names.Where(pair =>
                CultureInfo.InvariantCulture.CompareInfo.IndexOf($"{pair.Key} {pair.Value.Es} {pair.Value.En} {Chinese.Symbol(pair.Key)}", term,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToArray();
            foreach (var (symbol, _) in matches.Skip(offset).Take(pageSize))
            {
                var path = new System.Windows.Shapes.Path
                {
                    Data = Painter.GlyphGeometry(symbol), Stroke = C("Text"), StrokeThickness = 1.8,
                    StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round, Height = 22, Width = 22, Stretch = Stretch.Uniform
                };
                var selected = (badge ? D.Badge : ActiveSymbol) == symbol;
                var b = B(path, () => { Dismiss(); if (badge) Edit(D with { Badge = symbol }); else SetSymbol(symbol); },
                    Lang.Symbol(symbol), selected ? "Tint" : "Field");
                b.Height = 48;
                if (selected) b.BorderBrush = C("Accent");
                grid.Children.Add(Gap(b, 2, 2, 2, 2));
            }
            back.IsEnabled = offset > 0;
            next.IsEnabled = offset + pageSize < matches.Length;
            count.Text = matches.Length == 0 ? L("Sin resultados", "No results") : $"{offset + 1}–{Math.Min(matches.Length, offset + pageSize)} / {matches.Length}";
        }
        field.TextChanged += (_, _) => { offset = 0; Draw(); };
        Draw();
        var body = Stack(Body(L("Busca en español, inglés o chino · Cámara, avión, 笔记本…", "Search in English, Spanish or Chinese · Camera, avión, 笔记本…")),
            Gap(field, 0, 7, 0, 12), grid, Gap(Split(count, H(back, next)), 2, 9));
        if (!badge)
            body.Children.Add(ActionButton(L("Sin símbolo", "No symbol"), "\uE711", () =>
            {
                Dismiss(); Place(Layer.Symbol, StickerPosition with { Visible = false }, true);
            }));
        Modal(badge ? L("Insignia", "Badge") : L("Símbolos", "Symbols"), body, width: 596);
        field.Focus();
    }

    void SavePersonal()
    {
        if (D.Image == null) return;
        var input = Field("", L("Nombre del icono", "Icon name"));
        input.MaxLength = 60;
        var panel = Stack(H(Pic(Painter.Draw(D, 96), 68), Gap(Body(L("Guarda el diseño y reutiliza su imagen sin el archivo original.",
            "Save the design and reuse its image without the original file.")), 12)), Gap(input, 0, 14));
        Modal(L("Guardar en mi biblioteca", "Save to my library"), panel, () =>
        {
            string label = input.Text.Trim();
            if (label.Length == 0 || vm.Prefs.Personal.Any(x => x.Name.Equals(label, StringComparison.OrdinalIgnoreCase)))
            { Alert(L("Elige un nombre único.", "Choose a unique name."), true); return; }
            var item = (D with { Name = label, English = label, Collection = "Personal" }).Validate();
            vm.Change(vm.Prefs.Personal, item);
            Dismiss(); vm.Edit(item); OpenPersonal();
        }, L("Guardar", "Save"));
        input.Focus();
    }

    void OpenPersonal()
    {
        page = 2; search = ""; stars = false; collection = -2;
        BuildRail(); BuildPage(); BuildInspector();
    }

    void ManagePersonal(Design item)
    {
        var panel = Stack(ActionButton(L("Usar solo la imagen", "Use image only"), "\uE91B", () =>
        {
            Dismiss(); UseImage(item.Image!);
        }), Gap(ActionButton(L("Cargar diseño completo", "Load full design"), "\uE790", () =>
        {
            Dismiss(); vm.Edit(item); Navigate(3);
        }), 0, 9), Gap(ActionButton(L("Quitar de la biblioteca", "Remove from library"), "\uE74D", () =>
        {
            Modal(L("Quitar de la biblioteca", "Remove from library"), Body(item.Name), () =>
            {
                vm.Change(vm.Prefs.Personal, item, true); Dismiss(); BuildPage();
            }, L("Quitar", "Remove"));
        }), 0, 9));
        Modal(item.Name, panel);
    }
}
