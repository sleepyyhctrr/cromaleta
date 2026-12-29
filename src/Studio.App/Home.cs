using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

internal partial class MainWindow
{
    // One snapshot per visit to the studio. Never write session previews or folder paths to disk.
    readonly List<Design> recentDesigns = [];
    int homeShelf;
    int inspirationPage;

    void RememberDesign()
    {
        recentDesigns.Remove(D);
        recentDesigns.Insert(0, D);
        if (recentDesigns.Count > 6) recentDesigns.RemoveAt(6);
    }

    static Design[] CompanionsOf(Design current) => [.. OrderedCatalog.Where(d => d.Shape != current.Shape && d.Shape is Shape.Pass or Shape.Vinyl or Shape.Calendar).Take(2)];

    /// <summary>Draws the pieces of the first page on other cores while the window is being put together. They wait in the cache of the painter,
    /// and one that is not there yet is simply drawn again.</summary>
    void WarmHome()
    {
        var current = D;
        (Design, int)[] pieces = [(current, 512), .. CompanionsOf(current).Select(d => (d, 256)), .. OrderedCatalog.Where(d => d != current).Take(6).Select(d => (d, 256))];
        _ = Task.Run(() => Parallel.ForEach(pieces, piece => { try { Painter.Draw(piece.Item1, piece.Item2); } catch (Exception) { /* The page draws it again and tells what happens. */ } }));
    }

    void BuildHome()
    {
        var current = D;
        var body = Stack();
        body.MaxWidth = 1110;
        var startHere = Check(L("Abrir al iniciar", "Open at startup", "启动时打开"), vm.Prefs.StartAtHome,
            _ => TogglePreference(vm.Prefs.StartAtHome, v => vm.Prefs.StartAtHome = v));
        startHere.Style = (Style)FindResource("PreferenceSwitch");
        startHere.Width = 185;
        AutomationProperties.SetAutomationId(startHere, "HomeStartup");
        var choose = ActionButton(L("Elegir carpetas", "Choose folders"), "\uE8B7", PickFolders);
        var head = Split(T(Pages[0], 24, "Text", true), H(startHere, Gap(choose, 22)));
        body.Children.Add(head);

        void Open(Design design)
        {
            if (design != D) RememberDesign();
            Navigate(3);
            if (design != D) Edit(design);
        }
        var resume = ActionButton(vm.CanUndo || recentDesigns.Count > 0
            ? L("Seguir editando", "Resume editing", "继续编辑")
            : L("Abrir estudio", "Open studio", "打开工作室"), "\uE70F", () => Open(current), true);
        AutomationProperties.SetAutomationId(resume, "HomeResume");
        var create = ActionButton(L("Nueva carpeta", "New folder"), "\uE8F4", () => OpenNewStyledFolder());
        var title = T(Lang.Title(current), 40, "Text", true);
        title.ToolTip = title.Text;
        var intro = T(L("Diseño actual", "Current design", "当前设计"), 14, "Muted", true);
        var palette = H();
        foreach (var color in new[] { current.Color, current.Fill == Fill.Solid ? null : current.Middle,
            current.Fill == Fill.Solid ? null : current.End }.OfType<string>())
            palette.Children.Add(Gap(Swatch(color, 17), 0, 0, 6));
        var collectionName = current.Collection switch
        {
            "Tactile" => L("Táctiles", "Tactile", "立体质感"),
            "Craft" => L("Artesanales", "Craft", "手工"),
            "Elemental" => L("Elementos", "Elemental", "自然元素"),
            "Studio" => L("Estudio", "Studio", "工作室"),
            "Presets" => Pages[4],
            _ => Lang.Category(current.Collection)
        };
        palette.Children.Add(Gap(T(collectionName, 13, "Muted"), 5));
        var text = Stack(intro, Gap(title, 0, 6, 0, 9), palette, Gap(H(resume, Gap(create, 9)), 0, 26));
        text.VerticalAlignment = VerticalAlignment.Center;
        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46, GridUnitType.Star), MinWidth = 322 });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54, GridUnitType.Star) });
        hero.Children.Add(Gap(text, 8, 0, 10));
        var art = new Grid { Width = 564, Height = 316, Background = Pattern() };
        art.OpacityMask = new RadialGradientBrush(Colors.Black, Colors.Transparent) { RadiusX = .64, RadiusY = .57 };
        var artwork = new Grid { Width = 564, Height = 316, Children = { art } };
        var companions = CompanionsOf(current);
        void Fan(Design d, int size, int x, int y, double angle)
        {
            var pic = Pic(Painter.Draw(d, size == 256 ? 512 : 256), size);
            pic.RenderTransformOrigin = Platform.Desktop.Middle;
            pic.RenderTransform = new TransformGroup
            {
                Children = { new RotateTransform(angle), new TranslateTransform(x, y) }
            };
            artwork.Children.Add(pic);
        }
        Fan(companions[0], 171, -140, -16, -16);
        Fan(companions[1], 186, 139, -23, 15);
        Fan(current, 256, 0, 13, -3);
        var banner = B(new Viewbox { Child = artwork }, () => Open(current), Lang.Title(current));
        banner.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        banner.VerticalContentAlignment = VerticalAlignment.Stretch;
        banner.Padding = new Thickness(0);
        banner.MouseEnter += (_, _) => Motion.Lift(artwork, true);
        banner.MouseLeave += (_, _) => Motion.Lift(artwork, false);
        Grid.SetColumn(banner, 1);
        hero.Children.Add(banner);
        body.Children.Add(Gap(hero, 0, 8, 0, 12));

        var shelf = Stack();
        // The shelf is built again, and the button that was pressed with it. The new one takes its keyboard focus: -1 and 1 are the arrows, 2 is the tab.
        void RefreshShelf(int pressed = 0)
        {
            Button? focus = null;
            shelf.Children.Clear();
            var favorites = OrderedCatalog.Where(d => vm.Prefs.Favorites.Contains(FavKey(d))).ToArray();
            var shelves = new List<(string Title, Design[] Items)>();
            var recent = recentDesigns.Where(d => d != current).ToArray();
            if (recent.Length > 0) shelves.Add((L("Esta sesión", "This session", "本次会话"), recent));
            if (vm.Prefs.Presets.Count > 0) shelves.Add((Pages[4], vm.Prefs.Presets.AsEnumerable().Reverse().ToArray()));
            if (favorites.Length > 0) shelves.Add((L("Favoritos", "Favorites"), favorites));
            shelves.Add((L("Inspiración", "Inspiration", "灵感"), OrderedCatalog.Where(d => d != current).ToArray()));
            homeShelf = Math.Clamp(homeShelf, 0, shelves.Count - 1);
            var (heading, designs) = shelves[homeShelf];
            if (inspirationPage * 6 >= designs.Length) inspirationPage = 0;
            FrameworkElement tabs = shelves.Count > 1
                ? Tabs(shelves.Select(s => s.Title).ToArray(), homeShelf, i => { homeShelf = i; inspirationPage = 0; RefreshShelf(2); })
                : T(heading, 20, "Text", true);
            if (pressed == 2 && tabs is UniformGrid row) focus = row.Children[homeShelf] as Button;
            tabs.HorizontalAlignment = HorizontalAlignment.Left;
            var arrows = H();
            if (designs.Length > 6)
            {
                int count = (designs.Length + 5) / 6;
                foreach (int dir in new[] { -1, 1 })
                {
                    var arrow = Key(dir < 0 ? "\uE76B" : "\uE76C", dir < 0 ? L("Anterior", "Previous") : L("Siguiente", "Next"),
                        () => { inspirationPage = (inspirationPage + dir + count) % count; RefreshShelf(dir); });
                    if (dir == pressed) focus = arrow;
                    AutomationProperties.SetAutomationId(arrow, dir < 0 ? "ShelfPrevious" : "ShelfNext");
                    arrows.Children.Add(arrow);
                }
            }
            shelf.Children.Add(Split(tabs, arrows));
            var strip = new UniformGrid { Columns = 6, Rows = 1 };
            foreach (var design in designs.Skip(inspirationPage * 6).Take(6))
            {
                var image = Pic(Painter.Draw(design, 256), 120);
                var tile = new Viewbox { Child = image, MaxHeight = 120, StretchDirection = StretchDirection.DownOnly };
                var name = T(Lang.Title(design), 12.5, "Muted");
                name.TextAlignment = TextAlignment.Center;
                var pick = B(Stack(tile, Gap(name, 0, 5)), () => Open(design), Lang.Title(design));
                pick.Tag = design;
                pick.Padding = new Thickness(6);
                pick.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                pick.MouseEnter += (_, _) => Motion.Lift(image, true);
                pick.MouseLeave += (_, _) => Motion.Lift(image, false);
                strip.Children.Add(pick);
            }
            AutomationProperties.SetAutomationId(strip, "HomeShelf");
            shelf.Children.Add(Gap(strip, 0, 10));
            Motion.Enter(strip, 5);
            focus?.Focus();
        }
        RefreshShelf();
        body.Children.Add(shelf);
        body.Children.Add(Gap(RuleLine(), 0, 18, 0, 9));
        Button Link(string label, string url)
        {
            var link = B(H(T(label, 12.5, "Muted", true), Gap(I("\uE8A7", 12, "Muted"), 7)), () => OpenLink(url), label);
            link.ToolTip = url;
            return link;
        }
        const string profile = "https://github.com/sleepyyhctrr";
        var author = Link("Cromaleta  /  @sleepyyhctrr", profile);
        author.HorizontalAlignment = HorizontalAlignment.Left;
        body.Children.Add(Split(author, H(Link("GitHub", profile + "/cromaleta"),
            Link(L("Comunidad", "Community", "社区"), profile + "/cromaleta/discussions"),
            Link(L("Proponer una idea", "Suggest an idea"), Feedback.IdeasUrl))));
        var scroll = Scroll(Gap(body, 32, 24, 32, 18));
        AutomationProperties.SetAutomationId(scroll, "HomeView");
        void Fit()
        {
            bool small = scroll.ActualHeight < 700;
            hero.Height = small ? 230 : 318;
            title.FontSize = scroll.ActualWidth < 920 ? 30 : 40;
        }
        scroll.SizeChanged += (_, _) => Fit();
        Fit();
        center.Child = scroll;
    }
}
