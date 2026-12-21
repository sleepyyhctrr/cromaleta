using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    // WrapPanel reserves fixed-size slots even for collapsed children. Keep the visual tree
    // attached and assign slots only to matches, preserving tab order and the original margins.
    sealed class GalleryPanel(bool list, int extent) : Panel
    {
        readonly double rowHeight = list ? 76 : extent + 54;
        int Columns(double width) => list || !double.IsFinite(width) ? 1 : Math.Max(2, (int)(width / (extent + 46)));

        protected override Size MeasureOverride(Size available)
        {
            int columns = Columns(available.Width);
            double width = double.IsFinite(available.Width) ? Math.Floor(available.Width / columns) : extent + 46;
            var slot = new Size(width, rowHeight);
            int count = 0;
            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility == Visibility.Collapsed) continue;
                child.Measure(slot);
                count++;
            }
            return new Size(Math.Min(count, columns) * width, ((count + columns - 1) / columns) * rowHeight);
        }

        protected override Size ArrangeOverride(Size final)
        {
            int columns = Columns(final.Width);
            double width = Math.Floor(final.Width / columns);
            int i = 0;
            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility == Visibility.Collapsed) continue;
                child.Arrange(new Rect(i % columns * width, i / columns * rowHeight, width, rowHeight));
                i++;
            }
            return final;
        }
    }

    sealed record TileEntry(FrameworkElement Area, string SearchText);
    readonly List<TileEntry> tileEntries = [];
    FrameworkElement? emptyState;
    TextBlock? emptyTitle;
    readonly List<(Image Pic, Design Design, int Pixels)> pending = [];

    internal static string FavKey(Design d) => d.Collection is "Tactile" or "Craft" or "Elemental" ? "id:" + d.English : d.Symbol;

    void LoadPackSafe()
    {
        try { LoadPack(); }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
    }

    void LoadVisible()
    {
        if (previewScroll is not { IsLoaded: true, ActualHeight: > 0 }) return;
        double limit = previewScroll.ActualHeight + 80;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var (pic, d, pixels) = pending[i];
            if (!pic.IsVisible || !pic.IsLoaded) continue;
            double top = pic.TranslatePoint(new Point(), previewScroll).Y;
            if (top < -280 || top > limit) continue;
            pic.Source = Painter.Draw(d, pixels);
            pending.RemoveAt(i);
        }
    }

    static BitmapSource Thumb(Design d) => Painter.Draw(d, 128);

    int GalleryExtent => !Modern ? 100 : Obsidian ? 186 : Orbit ? 112 : 148;

    void BuildLibrary()
    {
        var panel = new DockPanel();
        var top = Stack();
        refreshStrip = null;
        var action = page == 2 ? ActionButton(L("Importar", "Import"), "\uE8B5", () => Import()) :
            ActionButton(L("Importar pack", "Import pack"), "\uE8B5", LoadPackSafe);
        const string galleryUrl = "https://sleepyyhctrr.github.io/cromaleta/packs/";
        var packs = ActionButton(L("Packs comunitarios", "Community packs"), "\uE774",
            () => OpenLink(Lang == UiLanguage.Spanish ? galleryUrl + "es/" : galleryUrl));
        var hintText = L("Abre la web para descargar packs o compartir los tuyos.",
            "Open the website to download packs or share your own.");
        packs.ToolTip = hintText;
        System.Windows.Automation.AutomationProperties.SetHelpText(packs, hintText);
        total = Count(0);
        var head = Split(H(T(Pages[page], Modern && !Orbit ? 30 : 26, "Text", true), Gap(total, 10, 7)),
            H(packs, Gap(action, 8)));
        if (InGallery)
        {
            var quick = Key("\uE890", L("Vista rápida", "Quick Look", "快速查看") + "  ␣", () => OpenViewer(D));
            System.Windows.Automation.AutomationProperties.SetAutomationId(quick, "QuickLook");
            if (Obsidian || Atelier)
            {
                quick.Content = H(I("\uE890", 15), Gap(T(L("Vista rápida", "Quick Look", "快速查看"), 12.5), 7));
                quick.Width = double.NaN;
            }
            var edit = ActionButton(Pages[3], "\uE70F", () => Navigate(3), true);
            packs.Content = I("\uE774", 15, "Muted");
            packs.Background = packs.BorderBrush = Brushes.Transparent;
            top.Children.Add(Split(head, H(Gap(quick, 6), Gap(edit, 8))));
        }
        else top.Children.Add(head);
        if (page == 2 && !vm.Prefs.Welcomed)
        {
            var intro = Body(vm.Checked.Count == 0
                ? L("Elige un diseño y pulsa «Elegir carpeta para aplicar». Podrás revisar el cambio antes de confirmar y deshacerlo en Historial.",
                    "Pick a design and select “Choose folder to apply”. You can review the change before confirming and undo it in History.")
                : L("Elige un diseño y revisa las carpetas antes de confirmar. Puedes restaurar los iconos en Historial.",
                    "Pick a design and review the folders before confirming. You can restore the icons in History."));
            top.Children.Add(Gap(Split(intro, Key("\uE711", L("Entendido", "Got it"), () => { vm.Prefs.Welcomed = true; vm.Save(); BuildLibrary(); })), 0, 5));
        }
        searchBox = Field(search, L("Buscar diseños", "Search designs"));
        searchBox.BorderThickness = new Thickness(0); searchBox.Background = Brushes.Transparent; searchBox.BorderBrush = Brushes.Transparent;
        searchBox.Padding = new Thickness(0);
        var holder = new Grid();
        var hint = T(L("Buscar diseños, materiales o colores…", "Search designs, materials or colors…"), 13, "Quiet");
        hint.IsHitTestVisible = false;
        hint.Visibility = search.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        holder.Children.Add(hint); holder.Children.Add(searchBox);
        searchBox.TextChanged += (_, _) => { search = searchBox.Text; hint.Visibility = search.Length == 0 ? Visibility.Visible : Visibility.Collapsed; FilterGallery(); };
        var clear = Key("\uE711", L("Limpiar búsqueda", "Clear search"), () => searchBox.Clear());
        void UpdateClear() => clear.Visibility = search.Length == 0 ? Visibility.Hidden : Visibility.Visible;
        UpdateClear();
        searchBox.TextChanged += (_, _) => UpdateClear();
        var searchPanel = Box(Split(Split(Gap(I("\uE721", 14, "Muted"), 10, 0, 8), holder, Dock.Left),
            clear), "Field", 2, false, 10);
        searchPanel.BorderThickness = new Thickness(1);
        searchPanel.BorderBrush = Brushes.Transparent;
        searchBox.IsKeyboardFocusedChanged += (_, _) => searchPanel.BorderBrush = searchBox.IsKeyboardFocused ? C("Accent") : Brushes.Transparent;
        var gridButton = Key("\uE80A", L("Cuadrícula", "Grid"), () => { vm.Prefs.List = false; vm.Save(); BuildLibrary(); }, vm.Prefs.List ? "Muted" : "Accent");
        var listButton = Key("\uEA37", L("Lista", "List"), () => { vm.Prefs.List = true; vm.Save(); BuildLibrary(); }, vm.Prefs.List ? "Accent" : "Muted");
        (vm.Prefs.List ? listButton : gridButton).Background = C("ActivePill");
        var mode = Box(H(gridButton, listButton), "Field", 2, true, 10);
        var toolbar = Gap(Split(searchPanel, Gap(mode, 10)), 0, 12, 0, 10);
        bool condensed = InGallery && page == 2;
        if (!condensed) top.Children.Add(toolbar);
        if (page == 2)
        {
            var opts = new[] { L("Colecciones", "Collections") }.Concat(Collections.Select(c => Lang.Category(c))).ToArray();
            var choose = Choice(opts[Math.Max(0, collection + 1)], opts, i => { collection = i - 1; stars = false; BuildLibrary(); }, collection + 1);
            choose.Width = 132;
            Button Chip(string label, bool on, Action act, string? iconCode = null)
            {
                object content = iconCode == null
                    ? T(label, 13, on ? "Accent" : "Muted", on)
                    : H(I(iconCode, 13.5, on ? "Accent" : "Muted"), Gap(T(label, 13, on ? "Accent" : "Muted", on), 5));
                var b = B(content, act, label, on ? "Tint" : null);
                b.Padding = M(10, 5, 10, 5);
                return b;
            }
            int idxTactile = Array.IndexOf(Collections, "Tactile");
            var all = Chip(L("Todos", "All"), !stars && collection == -1, () => { stars = false; collection = -1; BuildLibrary(); });
            var tactile = Chip(L("Táctiles", "Tactile"), !stars && collection == idxTactile, () => { stars = false; collection = idxTactile; BuildLibrary(); });
            var fav = Chip(L("Favoritos", "Favorites"), stars, () => { stars = !stars; collection = -1; BuildLibrary(); }, stars ? "\uEB52" : "\uEB51");
            var own = Chip(L("Mis iconos", "My icons"), collection == -2, OpenPersonal);
            var facets = H(all, Gap(tactile, 3), Gap(fav, 3), Gap(own, 3));
            if (condensed)
            {
                var filters = H(facets, Gap(choose, 8));
                toolbar.Margin = M(14, 0, 0, 0);
                if (Orbit)
                    top.Children.Add(Gap(Split(toolbar, Gap(filters, 18)), 0, 12, 0, 6));
                else
                    top.Children.Add(Gap(Split(filters, toolbar, Dock.Left), 0, 16, 0, 6));
            }
            else top.Children.Add(Split(facets, choose));
        }
        else top.Children.Add(ActionButton(L("Exportar todos", "Export all"), "\uE74E", () => ExportPack(vm.Prefs.Presets)));
        panel.Children.Add(Docked(Gap(top, Modern ? 30 : 22, Orbit ? 12 : Modern ? 24 : 16, Modern ? 30 : 22, 10), Dock.Top));
        if (InGallery && !vm.Prefs.SuperDock) panel.Children.Add(Docked(SelectionStrip(), Dock.Bottom));
        gallery = new GalleryPanel(vm.Prefs.List, GalleryExtent) { Margin = M(16, 2, 12, vm.Prefs.SuperDock ? 132 : 18) };
        gallery.SizeChanged += (_, _) => QueueThumbnails();
        var galleryScroll = Scroll(gallery);
        galleryScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
        WatchThumbnails(galleryScroll);

        emptyTitle = T(L("Sin resultados", "No results"), 17, "Text", true);
        var empty = Stack(Gap(I(page == 4 ? "\uE74E" : "\uE721", 27, "Accent"), 0, 20, 0, 15),
            emptyTitle,
            Gap(Body(page == 2 && collection == -2 ? L("Importa una imagen y pulsa «Guardar en mi biblioteca» en Capas.", "Import an image and click Save to my library in Layers.") : page == 4 ? L("Guarda el diseño actual para volver a usarlo.", "Save the current design to reuse it.") : L("Cambia la búsqueda o el filtro.", "Try another search or filter.")), 0, 8, 0, 12));
        if (page == 4) empty.Children.Add(ActionButton(L("Guardar preset", "Save preset"), "\uE74E", SavePreset));
        emptyState = Gap(empty, 24, 12, 24, 12);
        emptyState.Visibility = Visibility.Collapsed;

        var host = new Grid();
        host.Children.Add(galleryScroll);
        host.Children.Add(emptyState);
        panel.Children.Add(host);
        center.Child = panel;
        FillGallery();
    }

    bool thumbnailPass;
    void WatchThumbnails(ScrollViewer scroll)
    {
        previewScroll = scroll;
        scroll.ScrollChanged += (_, _) => QueueThumbnails();
        scroll.Loaded += (_, _) => QueueThumbnails();
    }

    void QueueThumbnails()
    {
        if (thumbnailPass || pending.Count == 0) return;
        thumbnailPass = true;
        Dispatcher.BeginInvoke(() => { thumbnailPass = false; LoadVisible(); }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    static readonly Design[] OrderedCatalog =
    [
        .. Catalog.All.Where(d => d.Collection == "Tactile"),
        .. Catalog.All.Where(d => d.Collection is "Craft" or "Elemental"),
        .. Catalog.All.Where(d => d.Collection is not ("Tactile" or "Craft" or "Elemental"))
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
        foreach (var d in source)
        {
            var pic = Pic(null, rowMode ? 50 : GalleryExtent);
            var title = Lang.Title(d);
            if (Atelier && !rowMode && !own && page == 2 && d.Collection == "Tactile" && Lang == UiLanguage.Spanish)
                title = d.Shape == Shape.Polaroid ? "Instantánea" : d.Name.Split(" · ")[0];
            var label = T(title, Modern ? 13 : 12.5, Modern && !rowMode ? "Muted" : "Text");
            label.TextAlignment = TextAlignment.Center;
            UIElement content;
            if (rowMode)
            {
                label.TextAlignment = TextAlignment.Left;
                label.FontWeight = FontWeights.SemiBold;
                content = Split(Gap(pic, 18, 0, 18), Stack(Gap(label, 0, 11), Gap(T(Lang.Category(d.Collection) + "   ·   " + d.Color, 11.5, "Muted"), 0, 2)), Dock.Left);
            }
            else
            {
                content = Stack(Gap(pic, 0, 6), Gap(label, 8, 4, 8));
            }
            // Borderless floating studio tiles (zero box-in-box fatigue!)
            var tile = B(content, () => vm.Edit(d), Lang.Title(d));
            if (Modern)
            {
                tile.Tag = d;
                tile.MouseDoubleClick += (_, e) => { if (e.ChangedButton != System.Windows.Input.MouseButton.Left) return; e.Handled = true; vm.Edit(d); Navigate(3); };
                tile.ToolTip = Lang.Title(d) + "    " + L("Vista rápida", "Quick Look", "快速查看") + "  ␣";
            }
            tile.Background = rowMode ? C("Card") : Brushes.Transparent;
            tile.Height = rowMode ? 64 : GalleryExtent + 42;
            tile.Padding = new Thickness(0);
            tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            tile.VerticalContentAlignment = VerticalAlignment.Stretch;
            tile.BorderThickness = new Thickness(1.25);
            tile.BorderBrush = rowMode ? C("Line") : Brushes.Transparent;
            var area = new Grid { Margin = new Thickness(5) };
            area.Children.Add(tile);
            var check = Box(I("\uE73E", 11, "CtaFg"), "CtaBg", 3, false, 10);
            check.HorizontalAlignment = HorizontalAlignment.Left; check.VerticalAlignment = VerticalAlignment.Top;
            check.Width = check.Height = 19;
            check.Margin = new Thickness(8); check.IsHitTestVisible = false;
            check.Visibility = Visibility.Hidden;
            area.Children.Add(check);
            string fkey = FavKey(d);
            bool fav = vm.Prefs.Favorites.Contains(fkey);
            Button icon = null!;
            icon = own ? Key("\uE712", L("Opciones", "Options"), () => ManagePersonal(d)) : page == 2 ? Key(fav ? "\uEB52" : "\uEB51", L("Favorito", "Favorite"), () =>
            {
                bool nowFav = vm.ToggleFavorite(fkey);
                if (stars) { var offset = previewScroll!.VerticalOffset; FillGallery(); previewScroll.ScrollToVerticalOffset(offset); return; }
                icon.Content = I(nowFav ? "\uEB52" : "\uEB51", 14, nowFav ? "Accent" : "Muted");
                icon.Opacity = nowFav || area.IsMouseOver ? 1 : 0;
            }, fav ? "Accent" : "Muted") : Key("\uE712", L("Opciones", "Options"), () => ManagePreset(d));
            icon.HorizontalAlignment = HorizontalAlignment.Right; icon.VerticalAlignment = rowMode ? VerticalAlignment.Center : VerticalAlignment.Top;
            icon.Margin = new Thickness(4);
            if (!rowMode)
            {
                area.MouseEnter += (_, _) =>
                {
                    Motion.Lift(pic, true);
                    if (page == 2 && !own && icon.Opacity < 1) Motion.Fade(icon, 1, 125);
                };
                area.MouseLeave += (_, _) =>
                {
                    Motion.Lift(pic, false);
                    if (page == 2 && !own && !vm.Prefs.Favorites.Contains(fkey)) Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 135);
                };
            }
            if (page == 2 && !own)
            {
                icon.Opacity = fav ? 1 : 0;
                if (rowMode)
                {
                    area.MouseEnter += (_, _) => { if (icon.Opacity < 1) Motion.Fade(icon, 1, 125); };
                    area.MouseLeave += (_, _) => { if (!vm.Prefs.Favorites.Contains(fkey)) Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 135); };
                }
                area.IsKeyboardFocusWithinChanged += (_, _) => { if (!vm.Prefs.Favorites.Contains(fkey)) Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 135); };
            }
            area.Children.Add(icon);
            if (Modern && (own || page == 4))
            {
                icon.Opacity = 0;
                void ShowOptions() => Motion.Fade(icon, area.IsMouseOver || area.IsKeyboardFocusWithin ? 1 : 0, 135);
                area.MouseEnter += (_, _) => ShowOptions();
                area.MouseLeave += (_, _) => ShowOptions();
                area.IsKeyboardFocusWithinChanged += (_, _) => ShowOptions();
            }
            pending.Add((pic, d, Modern && !rowMode ? 256 : 128));
            tiles[d] = tile; marks[d] = check;
            tileEntries.Add(new(area, $"{Chinese.SearchTerms(d)} {d.Name} {d.English} {d.Collection} {d.Color} {d.End} {d.Symbol} {d.Shape} {d.Texture}"));
            gallery.Children.Add(area);
        }
        FilterGallery();
        UpdateSelection(true);
    }

    void FilterGallery()
    {
        if (gallery == null) return;
        var term = search.Trim();
        bool empty = term.Length == 0;
        int count = 0;
        foreach (var entry in tileEntries)
        {
            bool matches = empty || entry.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase);
            var visibility = matches ? Visibility.Visible : Visibility.Collapsed;
            if (entry.Area.Visibility != visibility) entry.Area.Visibility = visibility;
            if (matches) count++;
        }
        var countText = count.ToString();
        if (total!.Text != countText) total.Text = countText;
        if (emptyState != null)
        {
            var emptyVis = count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (emptyVis == Visibility.Visible && emptyTitle != null)
                emptyTitle.Text = collection == -2 && page == 2 && empty ? L("Tus iconos", "Your icons") : page == 4 && empty ? L("Tu primer preset", "Your first preset") : L("Sin resultados", "No results");
            if (emptyState.Visibility != emptyVis) emptyState.Visibility = emptyVis;
        }
        if (previewScroll!.VerticalOffset != 0) previewScroll.ScrollToTop();
        if (pending.Count > 0) QueueThumbnails();
    }

    Design? highlighted;
    void UpdateSelection(bool force = false)
    {
        if (tiles.Count == 0 || (!force && highlighted == D)) return;
        bool rowMode = vm.Prefs.List;
        if (highlighted != null && tiles.TryGetValue(highlighted, out var previous))
        {
            previous.BorderBrush = rowMode ? C("Line") : Brushes.Transparent;
            previous.Background = rowMode ? C("Card") : Brushes.Transparent;
            marks[highlighted].Visibility = Visibility.Hidden;
        }
        highlighted = null;
        if (!tiles.TryGetValue(D, out var tile)) return;
        highlighted = D;
        tile.BorderBrush = Modern && !rowMode ? Brushes.Transparent : C("Accent");
        if (Modern && !force) Motion.Select(tile);
        tile.Background = C("Tint");
        var mark = marks[D];
        mark.Visibility = Visibility.Visible;
        if (mark.IsLoaded && !force) Motion.Select(mark);
    }
}
