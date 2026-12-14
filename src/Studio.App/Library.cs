using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    sealed record TileEntry(Design Design, FrameworkElement Area, string SearchText);
    readonly List<TileEntry> tileEntries = [];
    FrameworkElement? emptyState;
    TextBlock? emptyTitle;
    int visibleTiles;
    readonly List<(Image Pic, Design Design, FrameworkElement Area)> pending = [];

    static string FavKey(Design d) => d.Collection is "Craft" or "Elemental" ? "id:" + d.English : d.Symbol;

    void LoadVisible()
    {
        if (gallery == null || !gallery.IsLoaded || galleryScroll == null || galleryScroll.ActualHeight <= 0) return;
        double limit = galleryScroll.ActualHeight + 80;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var (pic, d, area) = pending[i];
            if (area.Visibility != Visibility.Visible || !pic.IsLoaded) continue;
            double top = pic.TranslatePoint(new Point(), galleryScroll).Y;
            if (top < -160 || top > limit) continue;
            pic.Source = Thumb(d);
            pending.RemoveAt(i);
        }
    }

    static BitmapSource Thumb(Design d) => Painter.Draw(d, 128);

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
            var intro = Body(vm.Checked.Count == 0
                ? L("Elige un diseño y pulsa «Aplicar a carpeta». Podrás revisar el cambio antes de confirmar y deshacerlo en Historial.",
                    "Pick a design and select “Apply to folder”. You can review the change before confirming and undo it in History.")
                : L("Elige un diseño y revisa las carpetas antes de confirmar. Puedes restaurar los iconos en Historial.",
                    "Pick a design and review the folders before confirming. You can restore the icons in History."));
            top.Children.Add(Gap(Split(intro, Key("\uE711", L("Entendido", "Got it"), () => { vm.Prefs.Welcomed = true; vm.Save(); BuildLibrary(); })), 0, 5));
        }
        searchBox = Field(search, L("Buscar diseños", "Search designs"));
        searchBox.BorderThickness = new Thickness(0); searchBox.Background = Brushes.Transparent; searchBox.BorderBrush = Brushes.Transparent;
        searchBox.Padding = new Thickness(0, 6, 0, 6);
        var holder = new Grid();
        var hint = T(L("Buscar por nombre, material, símbolo o color…", "Search by name, material, symbol or color…"), 13, "Quiet");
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
            var choose = Choice(opts[Math.Max(0, collection + 1)], opts, i => { collection = i - 1; stars = false; BuildLibrary(); }, collection + 1);
            choose.Width = 133;
            var all = B(T(L("Todos", "All"), 13, !stars && collection == -1 ? "Accent" : "Muted", true), () => { stars = false; collection = -1; BuildLibrary(); },
                null, !stars && collection == -1 ? "Tint" : null);
            var fav = B(H(I(stars ? "\uEB52" : "\uEB51", 14, stars ? "Accent" : "Muted"), Gap(T(L("Favoritos", "Favorites"), 13, stars ? "Accent" : "Muted", true), 6)),
                () => { stars = !stars; collection = -1; BuildLibrary(); }, L("Favoritos", "Favorites"), stars ? "Tint" : null);
            var own = B(T(L("Mis iconos", "My icons"), 13, collection == -2 ? "Accent" : "Muted", true),
                OpenPersonal, L("Mis iconos", "My icons"), collection == -2 ? "Tint" : null);
            top.Children.Add(Split(H(all, Gap(fav, 3), Gap(own, 3)), choose));
        }
        else top.Children.Add(ActionButton(L("Exportar todos", "Export all"), "\uE74E", () => ExportPack(vm.Prefs.Presets)));
        panel.Children.Add(Docked(Gap(top, 24, 20, 24, 14), Dock.Top));
        gallery = new WrapPanel { Margin = M(18, 0, 12, 18) };
        gallery.SizeChanged += (_, _) => { ResizeTiles(); QueueThumbnails(); };
        galleryScroll = Scroll(gallery);
        galleryScroll.ScrollChanged += (_, _) => QueueThumbnails();
        galleryScroll.Loaded += (_, _) => QueueThumbnails();

        emptyTitle = T(L("Sin resultados", "No results"), 17, "Text", true);
        var empty = Stack(Gap(I(page == 4 ? "\uE74E" : "\uE721", 27, "Accent"), 0, 20, 0, 15),
            emptyTitle,
            Gap(Body(page == 2 && collection == -2 ? L("Importa una imagen y pulsa «Guardar en mi biblioteca» en Capas.", "Import an image and click Save to my library in Layers.") : page == 4 ? L("Guarda el diseño actual para volver a usarlo.", "Save the current design to reuse it.") : L("Cambia la búsqueda o el filtro.", "Try another search or filter.")), 0, 8, 0, 12));
        if (page == 4) empty.Children.Add(ActionButton(L("Guardar preset", "Save preset"), "\uE74E", SavePreset));
        emptyState = Gap(empty, 24, 12, 24, 12);
        emptyState.Visibility = Visibility.Collapsed;

        // Keep emptyState as a Grid sibling so WrapPanel.ItemWidth never thrashes during live search filtering
        var host = new Grid();
        host.Children.Add(galleryScroll);
        host.Children.Add(emptyState);
        panel.Children.Add(host);
        center.Child = panel;
        FillGallery();
    }

    bool thumbnailPass;
    void QueueThumbnails()
    {
        if (thumbnailPass || pending.Count == 0) return;
        thumbnailPass = true;
        Dispatcher.BeginInvoke(() => { thumbnailPass = false; LoadVisible(); }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    void ResizeTiles()
    {
        if (gallery == null || gallery.ActualWidth < 10) return;
        var cols = vm.Prefs.List ? 1 : Math.Max(2, (int)(gallery.ActualWidth / 142));
        double w = Math.Floor(gallery.ActualWidth / cols);
        double h = vm.Prefs.List ? 78 : 156;
        if (!double.Equals(gallery.ItemWidth, w)) gallery.ItemWidth = w;
        if (!double.Equals(gallery.ItemHeight, h)) gallery.ItemHeight = h;
    }

    static readonly Design[] OrderedCatalog =
    [
        .. Catalog.All.Where(d => d.Collection is "Craft" or "Elemental"),
        .. Catalog.All.Where(d => d.Collection is not ("Craft" or "Elemental"))
    ];

    void FillGallery()
    {
        if (gallery == null) return;
        gallery.Children.Clear(); highlighted = null; tiles.Clear(); marks.Clear(); pending.Clear(); tileEntries.Clear();
        bool own = page == 2 && collection == -2;
        IEnumerable<Design> source = page == 4 ? vm.Prefs.Presets : own ? vm.Prefs.Personal : OrderedCatalog;
        if (page == 2 && stars) source = source.Where(d => vm.Prefs.Favorites.Contains(FavKey(d)));
        if (page == 2 && collection >= 0) source = source.Where(d => d.Collection == Collections[collection]);
        bool rowMode = vm.Prefs.List;
        var lineBrush = C("Line");
        foreach (var d in source)
        {
            var pic = Pic(null, rowMode ? 51 : 95);
            var label = T(d.Title(En), 13, "Text", true); label.TextAlignment = TextAlignment.Center;
            UIElement content;
            if (rowMode)
            {
                label.TextAlignment = TextAlignment.Left;
                content = Split(Gap(pic, 19, 0, 20), Stack(Gap(label, 0, 12), Gap(T(d.Collection + "   ·   " + d.Color, 12, "Muted"), 0, 2)), Dock.Left);
            }
            else
            {
                content = Stack(Gap(pic, 0, 14), Gap(label, 8, 2, 8));
            }
            var tile = B(content, () => vm.Edit(d), d.Title(En), "Card");
            tile.Height = rowMode ? 66 : 144;
            tile.Padding = new Thickness(0);
            tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            tile.VerticalContentAlignment = VerticalAlignment.Stretch;
            tile.BorderThickness = new Thickness(1.5); tile.BorderBrush = lineBrush;
            var area = new Grid { Margin = new Thickness(6) };
            area.Children.Add(tile);
            var check = Box(I("\uE73E", 10, "#FFFFFF"), "Primary", 3, false, 10);
            check.HorizontalAlignment = HorizontalAlignment.Left; check.VerticalAlignment = VerticalAlignment.Top;
            check.Margin = new Thickness(10); check.IsHitTestVisible = false;
            check.Visibility = Visibility.Hidden;
            area.Children.Add(check);
            string fkey = FavKey(d);
            bool fav = vm.Prefs.Favorites.Contains(fkey);
            Button icon = null!;
            icon = own ? Key("\uE712", L("Opciones", "Options"), () => ManagePersonal(d)) : page == 2 ? Key(fav ? "\uEB52" : "\uEB51", L("Favorito", "Favorite"), () =>
            {
                bool nowFav = !vm.Prefs.Favorites.Remove(fkey);
                if (nowFav) vm.Prefs.Favorites.Add(fkey);
                vm.Save();
                if (stars) { var offset = galleryScroll!.VerticalOffset; FillGallery(); galleryScroll.ScrollToVerticalOffset(offset); return; }
                // Update star button in-place (zero visual-tree rebuild!)
                icon.Content = I(nowFav ? "\uEB52" : "\uEB51", 14, nowFav ? "Accent" : "Muted");
                icon.Opacity = nowFav || area.IsMouseOver ? 1 : 0;
            }, fav ? "Accent" : "Muted") : Key("\uE712", L("Opciones", "Options"), () => ManagePreset(d));
            icon.HorizontalAlignment = HorizontalAlignment.Right; icon.VerticalAlignment = rowMode ? VerticalAlignment.Center : VerticalAlignment.Top;
            icon.Margin = new Thickness(3);
            if (page == 2 && !own)
            {
                icon.Opacity = fav ? 1 : 0;
                area.MouseEnter += (_, _) => { if (icon.Opacity < 1) Motion.Fade(icon, 1, 85); };
                area.MouseLeave += (_, _) => { if (!vm.Prefs.Favorites.Contains(fkey)) Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 105); };
                area.IsKeyboardFocusWithinChanged += (_, _) => { if (!vm.Prefs.Favorites.Contains(fkey)) Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 105); };
            }
            area.Children.Add(icon);
            pending.Add((pic, d, area));
            tiles[d] = tile; marks[d] = check;
            tileEntries.Add(new(d, area, $"{d.Name} {d.English} {d.Collection} {d.Color} {d.End} {d.Symbol} {d.Shape} {d.Texture}"));
            gallery.Children.Add(area);
        }
        ResizeTiles();
        FilterGallery();
        UpdateSelection();
    }

    void FilterGallery()
    {
        if (gallery == null) return;
        var term = search.Trim();
        bool empty = term.Length == 0;
        int count = 0;
        for (int i = 0; i < tileEntries.Count; i++)
        {
            var entry = tileEntries[i];
            bool match = empty || entry.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase);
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
                emptyTitle.Text = collection == -2 && page == 2 && empty ? L("Tus iconos", "Your icons") : page == 4 && empty ? L("Tu primer preset", "Your first preset") : L("Sin resultados", "No results");
            if (emptyState.Visibility != emptyVis) emptyState.Visibility = emptyVis;
        }
        if (galleryScroll!.VerticalOffset != 0) galleryScroll.ScrollToTop();
        QueueThumbnails();
    }

    Design? highlighted;
    void UpdateSelection()
    {
        if (tiles.Count == 0 || highlighted == D) return;
        if (highlighted != null && tiles.TryGetValue(highlighted, out var previous))
        {
            previous.BorderBrush = C("Line"); previous.Background = C("Card");
            marks[highlighted].Visibility = Visibility.Hidden;
        }
        highlighted = null;
        if (!tiles.TryGetValue(D, out var tile)) return;
        highlighted = D;
        tile.BorderBrush = C("Accent"); tile.Background = C("Tint");
        var mark = marks[D];
        mark.Visibility = Visibility.Visible;
        if (mark.IsLoaded) Motion.Select(mark);
    }
}
