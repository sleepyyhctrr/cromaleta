using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;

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

    // Which of the two shelves was open the last time.
    bool onEmojis;
    /// <summary>All that can be stuck: symbols and emojis. One only looks and presses.</summary>
    void Symbols()
    {
        var field = Field("", L("Buscar", "Search", "搜索"));
        AutomationProperties.SetAutomationId(field, "SymbolSearch");
        var hint = H(I("\uE721", 13, "Quiet"), Gap(T(L("Buscar", "Search", "搜索"), 13, "Quiet"), 8)); hint.Margin = M(13, 0, 0, 0); hint.VerticalAlignment = VerticalAlignment.Center; hint.IsHitTestVisible = false;
        var searching = new Grid { Children = { field, hint } };
        var grid = new UniformGrid { Columns = 9, VerticalAlignment = VerticalAlignment.Top };
        var none = Body(L("Sin resultados", "No results")); none.HorizontalAlignment = HorizontalAlignment.Center; none.Margin = M(0, 40, 0, 0);
        var room = Scroll(new Grid { Children = { grid, none } }); room.Height = 398;
        string[] found = [];
        int shown = 0;
        // Only what is going to be seen is drawn.
        void More()
        {
            foreach (string key in found.Skip(shown).Take(90))
            {
                string name = onEmojis ? key : Lang.Symbol(key);
                bool selected = !onEmojis && ActiveSymbol == key && StickerPosition.Visible && !StickerIsPhoto;
                FrameworkElement face;
                if (onEmojis) { if (Emoji.Draw(key, 56) is not { } drawn) continue; face = Pic(drawn, 28); }
                else face = new System.Windows.Shapes.Path
                {
                    Data = Painter.GlyphGeometry(key), Stroke = C(selected ? "Accent" : "Text"), StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Height = 22, Width = 22, Stretch = Stretch.Uniform
                };
                var button = B(face, () => { Dismiss(); if (onEmojis) StickEmoji(key); else SetSymbol(key); }, name, selected ? "Tint" : null);
                button.Height = 48;
                AutomationProperties.SetAutomationId(button, "Symbol-" + key);
                if (selected) button.BorderBrush = C("Accent");
                grid.Children.Add(Gap(button, 2, 2, 2, 2));
            }
            shown = Math.Min(found.Length, shown + 90);
        }
        void Look()
        {
            string term = field.Text;
            hint.Visibility = term.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            // An emoji that is written or pasted is what is wanted, wherever one is.
            string? written = Emoji.In(term);
            onEmojis = written != null || onEmojis && term.Trim().Length == 0;
            found = written != null ? [written] : onEmojis ? Emoji.Common : SymbolShelf.Find(term, vm.Language is UiLanguage.Spanish or UiLanguage.English ? null : key => Lang.Symbol(key));
            shown = 0; grid.Children.Clear(); room.ScrollToTop();
            none.Visibility = found.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            More();
        }
        room.ScrollChanged += (_, e) => { if (shown < found.Length && e.VerticalOffset + e.ViewportHeight > e.ExtentHeight - 200) More(); };
        var kinds = new Border();
        field.TextChanged += (_, _) => { Look(); kinds.Child = Kinds(); };
        FrameworkElement Kinds() => Tabs([L("Símbolos", "Symbols"), "Emojis"], onEmojis ? 1 : 0, i => { onEmojis = i == 1; if (field.Text.Length > 0) field.Text = ""; else { Look(); kinds.Child = Kinds(); } });
        kinds.Child = Kinds();
        Look();
        Modal(L("Stickers", "Stickers", "贴纸"), Stack(kinds, Gap(searching, 0, 10, 0, 10), room), width: 596);
        field.Focus();
    }

    void StickEmoji(string emoji)
    {
        int at = ExtraIndex(D);
        if (at >= 0 ? D.Stickers[at].Locked : D.Stickers.Length >= StickerStack.Limit) { Alert(Full, true); return; }
        if (Emoji.Sticker(emoji, at >= 0 ? D.Stickers[at].Position : Room(D)) is not { } sticker) return;
        // The one in hand is changed. Without one in hand, it is one more.
        stickerIndex = at >= 0 ? at : D.Stickers.Length;
        Edit(D with { Stickers = at >= 0 ? StickerStack.Replace(D.Stickers, at, sticker) : [.. D.Stickers, sticker] });
        // From the layers or the shape it was stuck, but there was no way to take it: its handles are in its own tool.
        if (InStudio && !StickersOpen) SelectTool(1);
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
