using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    static readonly HashSet<Design> CatalogSet = [.. Catalog.All];
    sealed record TileEntry(Design Design, FrameworkElement Area, string SearchText);
    readonly List<TileEntry> tileEntries = [];
    FrameworkElement? emptyState;
    TextBlock? emptyTitle;
    int visibleTiles;
    readonly List<(Image Pic, Design Design)> pending = [];
    void LoadVisible()
    {
        if (gallery == null || !gallery.IsLoaded || galleryScroll == null || galleryScroll.ActualHeight <= 0) return;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var (pic, d) = pending[i];
            if (!pic.IsLoaded || !pic.IsVisible || !gallery.IsAncestorOf(pic)) continue;
            double top = pic.TranslatePoint(new Point(), galleryScroll).Y;
            if (top < -150 || top > galleryScroll.ActualHeight + 60) continue;
            pic.Source = Thumb(d); pending.RemoveAt(i);
        }
    }

    BitmapSource Thumb(Design d)
    {
        if (!CatalogSet.Contains(d)) return Painter.Draw(d, 160);
        if (!images.TryGetValue(d.Symbol, out var pic)) images[d.Symbol] = pic = Painter.Draw(d, 160);
        return pic;
    }

    void BuildLibrary()
    {
        var panel = new DockPanel();
        var top = Stack();
        var action = page == 2 ? ActionButton(L("Importar", "Import"), "\uE8B5", () => Import()) :
            ActionButton(L("Importar pack", "Import pack"), "\uE8B5", LoadPack);
        total = Count(0);
        var head = Split(H(T(Pages[page], 27, "Text", true), Gap(Box(total, "Field", 5, false, 6), 12, 5)), action);
        top.Children.Add(head);
        if (page == 2 && !vm.Prefs.Welcomed)
        {
            var intro = Body(L("Elige un diseño, ajústalo y selecciona tus carpetas.", "Pick a design, fine-tune it and choose your folders."));
            top.Children.Add(Gap(Split(intro, Key("\uE711", L("Entendido", "Got it"), () => { vm.Prefs.Welcomed = true; vm.Save(); BuildLibrary(); })), 0, 5));
        }
        searchBox = Field(search, L("Buscar diseños", "Search designs"));
        searchBox.BorderThickness = new Thickness(0); searchBox.Background = Brushes.Transparent; searchBox.BorderBrush = Brushes.Transparent;
        searchBox.Padding = new Thickness(0, 6, 0, 6);
        var holder = new Grid();
        var hint = T(L("Buscar por nombre, símbolo o color…", "Search by name, symbol or color…"), 13, "Quiet");
        hint.IsHitTestVisible = false;
        hint.Visibility = search.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        holder.Children.Add(hint); holder.Children.Add(searchBox);
        searchBox.TextChanged += (_, _) => { search = searchBox.Text; hint.Visibility = search.Length == 0 ? Visibility.Visible : Visibility.Collapsed; FilterGallery(); };
        var searchPanel = Box(Split(Split(Gap(I("\uE721", 15, "Muted"), 10, 0, 9), holder, Dock.Left),
            Key("\uE711", L("Limpiar búsqueda", "Clear search"), () => searchBox.Clear())), "Field", 2, true, 9);
        gridButton = Key("\uE80A", L("Cuadrícula", "Grid"), () => { vm.Prefs.List = false; vm.Save(); BuildLibrary(); }, vm.Prefs.List ? "Muted" : "Accent");
        listButton = Key("\uEA37", L("Lista", "List"), () => { vm.Prefs.List = true; vm.Save(); BuildLibrary(); }, vm.Prefs.List ? "Accent" : "Muted");
        (vm.Prefs.List ? listButton : gridButton).Background = C("Tint");
        var mode = Box(H(gridButton, listButton), "Field", 3, true, 9);
        top.Children.Add(Gap(Split(searchPanel, Gap(mode, 12)), 0, 16, 0, 14));
        if (page == 2)
        {
            var opts = new[] { L("Colecciones", "Collections") }.Concat(Collections).ToArray();
            var choose = Choice(opts[collection + 1], opts, i => { collection = i - 1; stars = false; BuildLibrary(); }, collection + 1);
            choose.Width = 133;
            var all = B(T(L("Todos", "All"), 13, !stars && collection < 0 ? "Accent" : "Muted", true), () => { stars = false; collection = -1; BuildLibrary(); },
                null, !stars && collection < 0 ? "Tint" : null);
            var fav = B(H(I(stars ? "\uEB52" : "\uEB51", 14, stars ? "Accent" : "Muted"), Gap(T(L("Favoritos", "Favorites"), 13, stars ? "Accent" : "Muted", true), 6)),
                () => { stars = !stars; collection = -1; BuildLibrary(); }, L("Favoritos", "Favorites"), stars ? "Tint" : null);
            top.Children.Add(Split(H(all, Gap(fav, 3)), choose));
        }
        else top.Children.Add(ActionButton(L("Exportar todos", "Export all"), "\uE74E", () => ExportPack(vm.Prefs.Presets)));
        panel.Children.Add(Docked(Gap(top, 24, 20, 24, 14), Dock.Top));
        gallery = new WrapPanel { Margin = M(18, 0, 12, 18) };
        gallery.SizeChanged += (_, _) => ResizeTiles();
        galleryScroll = Scroll(gallery);
        galleryScroll.ScrollChanged += (_, _) => LoadVisible();
        galleryScroll.Loaded += (_, _) => Dispatcher.BeginInvoke(LoadVisible, System.Windows.Threading.DispatcherPriority.Loaded);
        gallery.LayoutUpdated += OnGalleryLayout;
        gallery.Unloaded += (s, _) => ((WrapPanel)s).LayoutUpdated -= OnGalleryLayout;
        panel.Children.Add(galleryScroll);
        center.Child = panel;
        FillGallery();
    }
    void OnGalleryLayout(object? sender, EventArgs e)
    {
        if (pending.Count > 0) LoadVisible();
    }
    void ResizeTiles()
    {
        if (gallery == null || gallery.ActualWidth < 10) return;
        var cols = vm.Prefs.List ? 1 : Math.Max(2, (int)(gallery.ActualWidth / 142));
        double w = visibleTiles == 0 ? double.NaN : Math.Floor(gallery.ActualWidth / cols);
        if (!double.Equals(gallery.ItemWidth, w)) gallery.ItemWidth = w;
    }
    void FillGallery()
    {
        if (gallery == null) return;
        gallery.Children.Clear(); tiles.Clear(); marks.Clear(); pending.Clear(); tileEntries.Clear(); emptyState = null; emptyTitle = null;
        IEnumerable<Design> source = page == 4 ? vm.Prefs.Presets : Catalog.All;
        if (page == 2 && stars) source = source.Where(d => vm.Prefs.Favorites.Contains(d.Symbol));
        if (page == 2 && collection >= 0) source = source.Where(d => d.Collection == Collections[collection]);
        bool rowMode = vm.Prefs.List;
        foreach (var d in source)
        {
            var content = new Grid();
            var pic = Pic(null, rowMode ? 51 : 95);
            if (page == 2 && images.TryGetValue(d.Symbol, out var cached)) pic.Source = cached;
            else
            {
                pending.Add((pic, d));
                pic.Loaded += (_, _) => LoadVisible();
            }
            var label = T(d.Title(En), 13, "Text", true); label.TextAlignment = TextAlignment.Center;
            if (rowMode)
            {
                content.Height = 66; label.TextAlignment = TextAlignment.Left;
                content.Children.Add(Split(Gap(pic, 19, 0, 20), Stack(Gap(label, 0, 12), Gap(T(d.Collection + "   ·   " + d.Color, 12, "Muted"), 0, 2)), Dock.Left));
            }
            else
            {
                content.Height = 144;
                content.Children.Add(Stack(Gap(pic, 0, 14), Gap(label, 8, 2, 8)));
            }
            var tile = B(content, () => { vm.Edit(d); UpdateSelection(); }, d.Title(En), "Card");
            tile.Padding = new Thickness(0);
            tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            tile.BorderThickness = new Thickness(1.5);
            var area = new Grid { Margin = new Thickness(6) };
            area.Children.Add(tile);
            var check = Box(I("\uE73E", 10, "#FFFFFF"), "Primary", 3, false, 10);
            check.HorizontalAlignment = HorizontalAlignment.Left; check.VerticalAlignment = VerticalAlignment.Top;
            check.Margin = new Thickness(10); check.IsHitTestVisible = false;
            area.Children.Add(check);
            var fav = vm.Prefs.Favorites.Contains(d.Symbol);
            var icon = page == 2 ? Key(fav ? "\uEB52" : "\uEB51", L("Favorito", "Favorite"), () =>
            {
                if (!vm.Prefs.Favorites.Remove(d.Symbol)) vm.Prefs.Favorites.Add(d.Symbol);
                vm.Save(); var offset = galleryScroll!.VerticalOffset; FillGallery(); galleryScroll.ScrollToVerticalOffset(offset);
            }, fav ? "Accent" : "Muted") : Key("\uE712", L("Opciones", "Options"), () => ManagePreset(d));
            icon.HorizontalAlignment = HorizontalAlignment.Right; icon.VerticalAlignment = rowMode ? VerticalAlignment.Center : VerticalAlignment.Top;
            icon.Margin = new Thickness(3);
            if (!fav && page == 2)
            {
                icon.Opacity = 0;
                area.MouseEnter += (_, _) => icon.Opacity = 1;
                area.MouseLeave += (_, _) => icon.Opacity = area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0;
                area.IsKeyboardFocusWithinChanged += (_, _) => icon.Opacity = area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0;
            }
            area.Children.Add(icon);
            tiles[d] = tile; marks[d] = check;
            tileEntries.Add(new(d, area, $"{d.Name} {d.English} {d.Collection} {d.Color} {d.End} {d.Symbol}"));
            gallery.Children.Add(area);
        }
        emptyTitle = T(L("Sin resultados", "No results"), 17, "Text", true);
        var empty = Stack(Gap(I(page == 4 ? "\uE74E" : "\uE721", 27, "Accent"), 0, 20, 0, 15),
            emptyTitle,
            Gap(Body(page == 4 ? L("Guarda el diseño actual para volver a usarlo.", "Save the current design to reuse it.") : L("Cambia la búsqueda o el filtro.", "Try another search or filter.")), 0, 8, 0, 12));
        if (page == 4) empty.Children.Add(ActionButton(L("Guardar preset", "Save preset"), "\uE74E", SavePreset));
        emptyState = Gap(empty, 10);
        emptyState.Visibility = Visibility.Collapsed;
        gallery.Children.Add(emptyState);
        FilterGallery();
        UpdateSelection();
    }
    void FilterGallery()
    {
        if (gallery == null) return;
        var term = search.Trim();
        int count = 0;
        for (int i = 0; i < tileEntries.Count; i++)
        {
            var entry = tileEntries[i];
            bool match = term.Length == 0 || entry.SearchText.Contains(term, StringComparison.CurrentCultureIgnoreCase);
            var target = match ? Visibility.Visible : Visibility.Collapsed;
            if (entry.Area.Visibility != target) entry.Area.Visibility = target;
            if (match) count++;
        }
        visibleTiles = count;
        var countText = count.ToString();
        if (total!.Text != countText) total.Text = countText;
        if (emptyState != null)
        {
            var emptyVis = count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (emptyVis == Visibility.Visible && emptyTitle != null)
                emptyTitle.Text = page == 4 && term.Length == 0 ? L("Tu primer preset", "Your first preset") : L("Sin resultados", "No results");
            if (emptyState.Visibility != emptyVis) emptyState.Visibility = emptyVis;
        }
        if (galleryScroll!.VerticalOffset != 0) galleryScroll.ScrollToTop();
        ResizeTiles();
    }
    void UpdateSelection()
    {
        var accent = C("Accent");
        var line = C("Line");
        var tint = C("Tint");
        var card = C("Card");
        foreach (var (d, tile) in tiles)
        {
            bool selected = D == d;
            var border = selected ? accent : line;
            var bg = selected ? tint : card;
            var vis = selected ? Visibility.Visible : Visibility.Hidden;
            if (!ReferenceEquals(tile.BorderBrush, border)) tile.BorderBrush = border;
            if (!ReferenceEquals(tile.Background, bg)) tile.Background = bg;
            var mark = marks[d];
            if (mark.Visibility != vis) mark.Visibility = vis;
        }
    }
}
