using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;
using KeyCode = System.Windows.Input.Key;

namespace Studio.App;

internal partial class MainWindow
{
    void PickFolders()
    {
        var dialog = new OpenFolderDialog { Multiselect = true, Title = L("Elige carpetas", "Choose folders") };
        if (dialog.ShowDialog(this) == true) AddFolders(dialog.FolderNames);
    }
    readonly Queue<(string[] Paths, bool Stay)> pendingAdds = new();
    bool addingFolders;

    public async void AddFolders(IEnumerable<string> paths, bool stay = false)
    {
        pendingAdds.Enqueue((paths.ToArray(), stay));
        if (addingFolders) return;
        addingFolders = true;
        try
        {
            while (pendingAdds.TryDequeue(out var next))
            {
                // Several launches from Explorer can arrive together. Wait until the window is idle before planning.
                while (busy) await Task.Delay(150);
                using var planCts = new CancellationTokenSource();
                IReadOnlyList<Target> list;
                bool began = false;
                try
                {
                    // A sleeping or slow drive must not freeze the window.
                    var checking = Task.Run(() => vm.Engine.Plan(next.Paths, false, planCts.Token), planCts.Token);
                    await Task.WhenAny(checking, Task.Delay(250));
                    // Something else may have begun or been opened meanwhile. Its card and its way to cancel are not taken from it.
                    while (!checking.IsCompleted && (busy || overlay.IsVisible)) await Task.WhenAny(checking, Task.Delay(150));
                    if (!checking.IsCompleted)
                    {
                        var token = Begin(L("Revisando carpetas…", "Checking folders…"), out _);
                        began = true;
                        list = await checking.WaitAsync(token);
                    }
                    else list = await checking;
                }
                catch (OperationCanceledException) { planCts.Cancel(); continue; }
                catch (Exception ex) { vm.Engine.History.Log(ex); Alert(Lang.Friendly(ex), true); continue; }
                finally { if (began && busy) End(); }
                // The list is not changed under an operation that works with it.
                while (busy) await Task.Delay(150);
                string[] fresh = [.. list.Where(t => t.Error == null).Select(t => t.Folder).Distinct(StringComparer.OrdinalIgnoreCase).Order(ByName)];
                if (fresh.Length > 0) emptied = false;
                // One that was here by itself goes with those that are brought by hand.
                vm.Folders.RemoveAll(f => brought.Contains(f) && fresh.Contains(f, StringComparer.OrdinalIgnoreCase));
                brought.ExceptWith(fresh);
                vm.Folders.AddRange(fresh.Except(vm.Folders, StringComparer.OrdinalIgnoreCase).ToArray());
                vm.Checked.UnionWith(fresh);
                if (next.Stay) refreshDestination?.Invoke();
                else if (shelf == null) Navigate(1);
                else
                {
                    ShowShelf(); FoldersChosen();
                    if (fresh.Length > 0) { shelf.Picks.Fit(vm.Folders.FindIndex(f => f.Equals(fresh[0], StringComparison.OrdinalIgnoreCase))); shelf.Reveal(shelf.Picks.At); shelf.Refresh(); if (!overlay.IsVisible) shelf.Take(); }
                }
                var errors = list.Where(t => t.Error != null).ToArray();
                if (errors.Length > 0) Alert($"{errors.Length} · {Lang.Error(errors[0].Error)}", true);
            }
        }
        finally { addingFolders = false; }
    }
    // Those that wear the shared design, which follow it while it is edited.
    readonly List<(Image Icon, TextBlock Name)> sharedRows = [];

    // ---- The page: a shelf with the folders and, under it, what is done with the chosen ones

    FolderShelf? shelf;
    FolderPictures? pictures;
    FolderPictures Pictures => pictures ??= new(Dispatcher, vm.Engine.History.Root, vm.Engine.History.Log);
    Grid foldersEmpty = new();
    DockPanel foldersBar = new();
    CheckBox foldersAll = new();
    StackPanel foldersActs = new();
    double shelfOffset;
    // The folders that Cromaleta has already dressed on this computer. With nothing else to work with they come by themselves, and the ones
    // that are brought by hand go before them.
    string[] styled = [];
    readonly HashSet<string> brought = new(StringComparer.OrdinalIgnoreCase);
    // Somebody wants to begin with nothing.
    bool emptied;
    // Names that more than one of them has.
    HashSet<string> twins = [];
    internal FolderShelf? FolderList => shelf;
    /// <summary>Everything that is seen of the folders is already drawn.</summary>
    internal bool FoldersSettled => pictures is not { Settled: false };

    void FolderPage(StackPanel panel)
    {
        Pictures.Forget();
        var add = HeadAction(I("\uE710", 14, "Muted"), L("Añadir", "Add", "添加"), L("Añadir carpetas", "Add folders") + " · Ctrl O", "FoldersAdd", PickFolders);
        var dress = HeadAction(I(glyphs[WardrobePage], 14, "Muted"), Pages[WardrobePage], Pages[WardrobePage], "OpenWardrobe", () => OpenWardrobe(Selected.Length == 1 ? Selected[0] : null));
        Button more = null!;
        more = Key("\uE712", L("Más", "More", "更多"), () => OpenMenu(more, PlacementMode.Bottom, FolderMenu()));
        AutomationProperties.SetAutomationId(more, "FoldersMore");
        var head = Split(T(Pages[page], !Orbit ? 30 : 26, "Text", true), H(add, Gap(dress, 4), Gap(more, 4)));

        shelf = new FolderShelf(vm.Folders, vm.Checked, Pattern(), Dress)
        {
            Changed = FoldersChosen,
            Remove = TakeAway,
            Tip = About,
            Menu = tile => OpenMenu(tile ?? (UIElement)shelf!, tile == null ? PlacementMode.MousePoint : PlacementMode.Bottom, ChosenMenu())
        };
        AutomationProperties.SetName(shelf, Pages[page]);

        foldersAll = Check("", false, _ =>
        {
            if (vm.Folders.All(vm.Checked.Contains)) shelf.Picks.None(); else shelf.Picks.All();
            shelf.Refresh(); FoldersChosen();
        });
        foldersAll.Style = someStyle ??= SomeStyle();
        foldersAll.ToolTip = L("Todas", "All", "全部") + " · Ctrl A";
        AutomationProperties.SetAutomationId(foldersAll, "FoldersAll");
        var deep = Check(L("Incluir subcarpetas", "Include subfolders"), vm.Recursive, on => vm.Recursive = on);
        AutomationProperties.SetAutomationId(deep, "FoldersDeep");
        foldersActs = H();
        foldersBar = new DockPanel { Height = 32, Children = { Docked(H(foldersAll, Gap(deep, 22)), Dock.Left), Docked(foldersActs, Dock.Right), new Border() } };
        foldersEmpty = new Grid();
        var landing = new Border { CornerRadius = new(Desk.Round), BorderBrush = C("Accent"), BorderThickness = new(2), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var stage = new Grid { Children = { shelf, foldersEmpty, landing } };

        // It fills its room and scrolls inside, as the pages with a canvas do.
        var scene = new DockPanel { Background = Brushes.Transparent, AllowDrop = true, Children = { Docked(Gap(head, 0, 0, 0, 12), Dock.Top), Docked(Gap(foldersBar, 0, 12), Dock.Bottom), stage } };
        AutomationProperties.SetAutomationId(scene, "FolderPage");
        var room = center;
        void Fit() => scene.Height = Math.Max(260, room.ActualHeight - panel.Margin.Top - panel.Margin.Bottom - scene.Margin.Top - scene.Margin.Bottom);
        void Sized(object? sender, EventArgs e) => Fit();
        scene.Loaded += (_, _) =>
        {
            if (panel.Parent is ScrollViewer around) { around.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled; around.Focusable = false; }
            Fit();
        };
        scene.DragEnter += (_, e) => { if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) landing.Visibility = Visibility.Visible; };
        scene.DragLeave += (_, e) =>
        {
            var at = e.GetPosition(scene);
            if (at.X <= 0 || at.Y <= 0 || at.X >= scene.ActualWidth || at.Y >= scene.ActualHeight) landing.Visibility = Visibility.Collapsed;
        };
        scene.PreviewDrop += (_, _) => landing.Visibility = Visibility.Collapsed;
        panel.Children.Clear();
        panel.Children.Add(Gap(scene, 0, -4, 0, vm.Prefs.SuperDock ? 0 : -14));

        void Freshen() { shelf?.Refresh(); if (vm.Folders.Count == 0) ShowEmpty(); }
        Pictures.Arrived += Freshen;
        room.SizeChanged += Sized;
        KeyDown += FolderKeys;
        leavePage = () =>
        {
            room.SizeChanged -= Sized; KeyDown -= FolderKeys; Pictures.Arrived -= Freshen;
            if (folderMenu != null) folderMenu.IsOpen = false;
            shelfOffset = shelf?.Offset ?? 0; shelf = null;
            // What the pictures took goes back as soon as nobody sees them.
            Pictures.Clear();
        };
        double offset = shelfOffset;
        var mine = shelf;
        shelf.Loaded += (_, _) => { ShowShelf(); mine.Offset = offset; if (vm.Folders.Count > 0 && !overlay.IsVisible) mine.Take(); };
        ShowShelf(quiet: true);
        Load(() => vm.Engine.Current().Where(e => e.State == Phase.Applied && !e.Cleared).Select(vm.Engine.Locate).OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(Desk.Most).Order(ByName).ToArray(), found =>
        {
            styled = found;
            if (vm.Folders.Count == 0 && !emptied && found.Length > 0) BringStyled(); else ShowShelf();
        });
    }

    // As the Explorer does: 2 goes before 10.
    static readonly StringComparer names = StringComparer.Create(System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering);
    static readonly Comparer<string> ByName = Comparer<string>.Create((a, b) => names.Compare(NameIn(a), NameIn(b)) is var order and not 0 ? order : names.Compare(a, b));
    static string NameIn(string folder) => Path.GetFileName(folder) is { Length: > 0 } name ? name : folder;

    /// <summary>The folders are others, or there are others.</summary>
    void ShowShelf(bool quiet = false)
    {
        if (shelf == null) return;
        // Whoever adds a folder puts it at the end. The ones that came by themselves are always the last ones.
        brought.IntersectWith(vm.Folders);
        if (brought.Count > 0)
        {
            string[] sorted = [.. vm.Folders.Where(f => !brought.Contains(f)), .. vm.Folders.Where(brought.Contains)];
            if (!sorted.SequenceEqual(vm.Folders)) { vm.Folders.Clear(); vm.Folders.AddRange(sorted); }
        }
        twins = vm.Folders.GroupBy(NameIn, StringComparer.CurrentCultureIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        bool none = vm.Folders.Count == 0;
        shelf.Tagged = twins.Count > 0;
        Pictures.Side = vm.Folders.Count > 40 ? 128 : 256;
        foldersBar.Visibility = none ? Visibility.Collapsed : Visibility.Visible;
        foldersEmpty.Visibility = none && !quiet ? Visibility.Visible : Visibility.Collapsed;
        if (none && !quiet) ShowEmpty();
        shelf.Show();
        RefreshBar();
    }

    void Dress(ShelfTile tile)
    {
        string path = tile.Path;
        bool own = vm.Assigned.TryGetValue(path, out var design), shared = tile.Chosen && !own;
        tile.Title.Text = NameIn(path);
        // Two with the same name are told apart by where they are.
        tile.Place.Text = twins.Contains(tile.Title.Text) ? NameIn(Path.GetDirectoryName(path) ?? path) : "";
        tile.Place.Visibility = tile.Place.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        tile.Pin.Visibility = own ? Visibility.Visible : Visibility.Collapsed;
        tile.Look.Text = own ? Lang.Title(design!) : shared ? Lang.Title(D) : "";
        // The chosen ones look as they will be and the others as they are: what is seen is what there will be. A design that has been fixed
        // is also seen while its folder waits, but it steps back, because it is not its turn.
        tile.Show(own ? Pictures.Of(design!) ?? (tile.Now.Source == null ? Pictures.Now(path) : null) : shared ? Painter.Draw(D, 256) : Pictures.Now(path));
        tile.Art.Opacity = own && !tile.Chosen && !Appearance.IsHighContrast ? .5 : 1;
        sharedRows.RemoveAll(r => r.Icon == tile.Now);
        if (shared) sharedRows.Add((tile.Now, tile.Look));
        AutomationProperties.SetName(tile, tile.Place.Text.Length > 0 ? tile.Title.Text + ", " + tile.Place.Text : tile.Title.Text);
        AutomationProperties.SetHelpText(tile, path);
        AutomationProperties.SetItemStatus(tile, own ? L("Con diseño fijado", "With a pinned design", "已固定设计") : "");
    }

    /// <summary>How it is now, how it will be and where it is.</summary>
    internal FrameworkElement About(ShelfTile tile)
    {
        bool will = tile.Chosen || vm.Assigned.ContainsKey(tile.Path);
        var pair = H(Pic(Pictures.Now(tile.Path), 40));
        if (will) { pair.Children.Add(Gap(I("\uE72A", 11, "Muted"), 9, 0, 9)); pair.Children.Add(Pic(tile.Now.Source as System.Windows.Media.Imaging.BitmapSource, 40)); }
        var where = T(tile.Path, 12.5); where.TextWrapping = TextWrapping.Wrap; where.TextTrimming = TextTrimming.None; where.MaxWidth = 380;
        var words = Stack(where);
        if (tile.Look.Text.Length > 0) words.Children.Add(Gap(T(tile.Look.Text, 12, "Muted"), 0, 2));
        words.VerticalAlignment = VerticalAlignment.Center;
        return Gap(H(pair, Gap(words, 13)), 0, 4, 2, 4);
    }

    void ShowEmpty()
    {
        if (foldersEmpty.Children.Count == 0)
        {
            // One of any folders and what it would become: what is done here, without telling it.
            var was = Pic(null, 104); var will = Pic(Painter.Draw(D, 256), 150);
            was.Visibility = Visibility.Hidden;
            sharedRows.Add((will, new TextBlock()));
            var pair = H(was, Gap(I("\uE72A", 18, "Muted"), 22, 0, 22), will);
            pair.HorizontalAlignment = HorizontalAlignment.Center;
            var words = T(L("Suelta carpetas aquí", "Drop folders here", "把文件夹拖到这里"), 19, "Text", true);
            words.HorizontalAlignment = HorizontalAlignment.Center;
            var pick = SideButton(L("Elegir carpetas", "Choose folders"), "FoldersPick", PickFolders, 38);
            var acts = H(pick);
            acts.HorizontalAlignment = HorizontalAlignment.Center;
            var all = Stack(pair, Gap(words, 0, 14), Gap(acts, 0, 18));
            all.VerticalAlignment = VerticalAlignment.Center; all.Tag = (was, acts);
            foldersEmpty.Children.Add(all);
        }
        if (foldersEmpty.Children[0] is not StackPanel { Tag: (Image plain, StackPanel buttons) }) return;
        if (Pictures.Bare is { } bare) { plain.Source = bare; plain.Visibility = Visibility.Visible; }
        if (styled.Length > 0 && buttons.Children.Count == 1) buttons.Children.Add(Gap(SideButton(StyledWords, "FoldersStyled", BringStyled, 38), 8));
    }
    string StyledWords => L("Traer las personalizadas", "Bring the styled ones", "显示已个性化的文件夹");

    void BringStyled()
    {
        emptied = false;
        foreach (string folder in styled.Except(vm.Folders, StringComparer.OrdinalIgnoreCase)) { vm.Folders.Add(folder); brought.Add(folder); }
        ShowShelf();
        shelf?.Take();
    }

    void FoldersChosen() { RefreshBar(); RefreshCount(); RefreshDestination(); }

    void RefreshBar()
    {
        int all = vm.Folders.Count, on = vm.Folders.Count(vm.Checked.Contains);
        foldersAll.IsChecked = on == 0 ? false : on == all ? true : null;
        string words = on > 0 && on < all ? L($"{on} de {all}", $"{on} of {all}", $"已选 {on} / {all}") : all == 1 ? L("1 carpeta", "1 folder", "1 个文件夹") : L($"{all} carpetas", $"{all} folders", $"{all} 个文件夹");
        foldersAll.Content = words;
        AutomationProperties.SetName(foldersAll, L("Todas", "All", "全部") + ", " + words);
        bool loose = AllPinned, held = foldersActs.Children.OfType<Button>().FirstOrDefault(b => b.IsKeyboardFocused) != null;
        // What is done most, only when there is with whom.
        if (on == 0) { foldersActs.Children.Clear(); if (held) shelf?.Take(); return; }
        if (foldersActs.Children.Count == 0 || foldersActs.Tag is not bool was || was != loose)
        {
            foldersActs.Children.Clear();
            var pin = HeadAction(I(loose ? "\uE77A" : "\uE840", 14, "Muted"), PinWords(loose), PinHelp(loose), "FoldersPin", PinChosen);
            foldersActs.Children.Add(pin);
            foldersActs.Children.Add(Gap(HeadAction(I("\uE711", 13, "Muted"), L("Quitar", "Remove", "移除"), L("Quitar de la lista", "Remove from list") + " · " + DeleteKey, "FoldersRemove", TakeAway), 2));
            foldersActs.Tag = loose;
            if (held) pin.Focus();
        }
    }
    string DeleteKey => L("Supr", "Del", "Delete");
    bool AllPinned => Selected is { Length: > 0 } chosen && chosen.All(vm.Assigned.ContainsKey);
    string PinWords(bool loose) => loose ? L("Soltar diseño", "Unpin design", "取消固定") : L("Fijar diseño", "Pin design", "固定设计");
    string PinHelp(bool loose) => loose ? L("Soltar diseño: volverá a seguir al diseño actual", "Unpin design: it follows the current design again", "取消固定：重新跟随当前设计")
        : L("Fijar diseño: lo conserva aunque cambies el diseño actual", "Pin design: it keeps it when the current design changes", "固定设计：更改当前设计时仍保留");

    /// <summary>The chosen folders keep this design when another one is made. If all of them already keep one, they let it go.</summary>
    void PinChosen()
    {
        if (busy) return;
        bool loose = AllPinned;
        foreach (string folder in Selected)
            if (loose) vm.Assigned.Remove(folder); else vm.Assigned.TryAdd(folder, D);
        shelf?.Refresh(); FoldersChosen();
    }

    void TakeAway()
    {
        if (busy || shelf == null || vm.Checked.Count == 0) return;
        int at = vm.Folders.FindIndex(vm.Checked.Contains);
        string[] removed = Selected;
        foreach (string folder in removed) vm.Assigned.Remove(folder);
        pictures?.Drop(removed);
        vm.Folders.RemoveAll(vm.Checked.Contains);
        vm.Checked.Clear();
        emptied = vm.Folders.Count == 0;
        shelf.Picks.Fit(at);
        ShowShelf(); FoldersChosen(); shelf.Take();
    }

    void ClearFolders()
    {
        vm.Checked.Clear(); vm.Folders.Clear(); vm.Assigned.Clear(); brought.Clear();
        pictures?.Clear();
        emptied = true;
        shelf?.Picks.Fit(-1);
        ShowShelf(); FoldersChosen();
    }

    // Wherever the keyboard is in the page, these two are for the folders.
    void FolderKeys(object sender, KeyEventArgs e)
    {
        if (e.Handled || busy || overlay.IsVisible || shelf == null || Keyboard.FocusedElement is TextBoxBase) return;
        if (e.Key == KeyCode.Delete || e.Key == KeyCode.A && Keyboard.Modifiers == ModifierKeys.Control) e.Handled = shelf.Strike(e.Key, Keyboard.Modifiers);
    }

    /// <summary>Something has been written in the folders. What was known of them is looked at again.</summary>
    void FoldersWritten()
    {
        pictures?.Forget();
        if (shelf != null) ShowShelf(); else BuildPage();
        RefreshDestination();
    }

    // ---- The rest of what can be done, where it does not bother

    sealed record MenuRow(string Glyph, string Text, string Id, Action Act, string Keys = "", bool Can = true);
    Popup? folderMenu;
    long menuClosed;

    IEnumerable<MenuRow?> FolderMenu()
    {
        bool any = vm.Folders.Count > 0, on = vm.Checked.Count > 0;
        yield return new("\uE8F4", L("Nueva carpeta…", "New folder…", "新建文件夹…"), "FoldersNew", () => OpenNewStyledFolder(), "Ctrl N");
        if (styled.Except(vm.Folders, StringComparer.OrdinalIgnoreCase).Any()) yield return new("\uE838", StyledWords, "FoldersStyled", BringStyled);
        yield return null;
        yield return new("\uE790", L("Repartir colores…", "Distribute colors…", "分配颜色…"), "FoldersColors", Palettes, Can: on);
        yield return new("\uE91B", L("Auto-carátulas", "Auto-covers"), "FoldersCovers", AutoCovers, Can: on);
        yield return new("\uE8B7", L("Explorar árbol…", "Explore tree…", "浏览目录树…"), "FoldersTree", ExploreTree, Can: any);
        yield return new("\uE740", L("Comparar antes y después", "Compare before and after"), "FoldersCompare", Compare, "Ctrl P");
        yield return null;
        yield return new(glyphs[RulesPage], Pages[RulesPage], "OpenRules", () => Navigate(RulesPage));
        if (styled.Length > 0) yield return new("\uE771", L("Cambiar tema global…", "Change global theme…", "更改全局主题…"), "FoldersTheme", GlobalTheme);
        yield return null;
        yield return new("\uE7A7", L("Volver al icono de Windows…", "Use the standard Windows icon…", "恢复 Windows 默认图标…"), "FoldersReset", ResetIcons, Can: on);
        yield return new("\uE74D", L("Vaciar la lista", "Clear the list", "清空列表"), "FoldersClear", ClearFolders, Can: any);
    }

    /// <summary>With the other button of the mouse: what is done with the chosen ones or, where there are none, how to have some.</summary>
    IEnumerable<MenuRow?> ChosenMenu()
    {
        if (vm.Checked.Count == 0)
        {
            yield return new("\uE710", L("Añadir carpetas…", "Add folders…", "添加文件夹…"), "FoldersMenuAdd", PickFolders, "Ctrl O");
            yield return new("\uE8F4", L("Nueva carpeta…", "New folder…", "新建文件夹…"), "FoldersNew", () => OpenNewStyledFolder(), "Ctrl N");
            yield return new("\uE8B3", L("Seleccionar todas", "Select all", "全选"), "FoldersMenuAll", () => shelf?.Strike(KeyCode.A, ModifierKeys.Control), "Ctrl A", vm.Folders.Count > 0);
            yield break;
        }
        bool loose = AllPinned;
        yield return new(loose ? "\uE77A" : "\uE840", PinWords(loose), "FoldersMenuPin", PinChosen);
        yield return new("\uE790", L("Repartir colores…", "Distribute colors…", "分配颜色…"), "FoldersColors", Palettes);
        yield return new("\uE91B", L("Auto-carátulas", "Auto-covers"), "FoldersCovers", AutoCovers);
        if (Selected is [var one]) yield return new("\uE8A7", L("Ver en el Explorador", "Show in Explorer", "在资源管理器中查看"), "FoldersShow", () => ShowInExplorer(one));
        yield return null;
        yield return new("\uE7A7", L("Volver al icono de Windows…", "Use the standard Windows icon…", "恢复 Windows 默认图标…"), "FoldersReset", ResetIcons);
        yield return new("\uE711", L("Quitar de la lista", "Remove from list"), "FoldersMenuRemove", TakeAway, DeleteKey);
    }

    void OpenMenu(UIElement at, PlacementMode where, IEnumerable<MenuRow?> rows)
    {
        // The press that closes it is not one to open it again.
        if (busy || overlay.IsVisible || Environment.TickCount64 - menuClosed < 250) return;
        var list = Stack();
        KeyboardNavigation.SetDirectionalNavigation(list, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetTabNavigation(list, KeyboardNavigationMode.Cycle);
        var popup = new Popup { AllowsTransparency = true, StaysOpen = false, PlacementTarget = at, Placement = where, PopupAnimation = Motion.Enabled ? PopupAnimation.Fade : PopupAnimation.None };
        foreach (var row in rows)
        {
            if (row == null) { if (list.Children.Count > 0 && list.Children[^1] is Button) list.Children.Add(new Border { Background = C("Line"), Height = 1, Margin = M(9, 5, 9, 5) }); continue; }
            var words = Split(Split(Gap(I(row.Glyph, 14, "Muted"), 0, 0, 11), T(row.Text), Dock.Left), Gap(T(row.Keys, 12, "Muted"), 26));
            var item = B(words, () => { popup.IsOpen = false; row.Act(); }, row.Text);
            item.ToolTip = null; item.IsEnabled = row.Can; item.Height = 34; item.Padding = M(10, 0, 12, 0);
            item.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            AutomationProperties.SetAutomationId(item, row.Id);
            list.Children.Add(item);
        }
        var card = Box(list, "Panel", 5, true, 11);
        card.MinWidth = 236;
        card.SetValue(TextElement.ForegroundProperty, C("Text"));
        card.PreviewKeyDown += (_, e) => { if (e.Key == KeyCode.Escape) { popup.IsOpen = false; e.Handled = true; } };
        popup.Child = card;
        card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        // Under its button, and in line with its right side.
        if (at is Button from) { popup.HorizontalOffset = from.ActualWidth - card.DesiredSize.Width; popup.VerticalOffset = 5; }
        bool keys = InputManager.Current.MostRecentInputDevice is KeyboardDevice;
        popup.Closed += (_, _) =>
        {
            menuClosed = Mouse.LeftButton == MouseButtonState.Pressed ? Environment.TickCount64 : 0;
            if (folderMenu == popup) folderMenu = null;
            if (keys && at.IsVisible && !overlay.IsVisible) { if (at is Button) at.Focus(); else shelf?.Take(); }
        };
        if (folderMenu != null) folderMenu.IsOpen = false;
        folderMenu = popup;
        popup.IsOpen = true;
        if (keys) Dispatcher.BeginInvoke(DispatcherPriority.Input, () => list.Children.OfType<Button>().FirstOrDefault(b => b.IsEnabled)?.Focus());
    }

    static Style? someStyle;
    // Some, but not all of them, has a mark of its own.
    static Style SomeStyle() => (Style)System.Windows.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
         <Setter Property="Foreground" Value="{DynamicResource Text}"/><Setter Property="Cursor" Value="Hand"/>
         <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox">
          <StackPanel Orientation="Horizontal" Background="Transparent"><Border x:Name="box" Width="18" Height="18" Background="{DynamicResource Field}" BorderThickness="1" BorderBrush="{DynamicResource Muted}" CornerRadius="5">
           <TextBlock x:Name="check" Text="&#xE73E;" FontFamily="{DynamicResource IconTypeface}" Foreground="{DynamicResource CtaFg}" FontWeight="SemiBold" HorizontalAlignment="Center" VerticalAlignment="Center" FontSize="11" Visibility="Hidden"/>
          </Border><ContentPresenter Margin="9,0,0,0" VerticalAlignment="Center"/></StackPanel>
          <ControlTemplate.Triggers>
           <Trigger Property="IsChecked" Value="True"><Setter TargetName="box" Property="Background" Value="{DynamicResource Accent}"/><Setter TargetName="box" Property="BorderBrush" Value="{DynamicResource Accent}"/><Setter TargetName="check" Property="Visibility" Value="Visible"/></Trigger>
           <Trigger Property="IsChecked" Value="{x:Null}"><Setter TargetName="check" Property="Text" Value="&#xE738;"/><Setter TargetName="check" Property="Foreground" Value="{DynamicResource Text}"/><Setter TargetName="check" Property="Visibility" Value="Visible"/></Trigger>
           <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
           <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="box" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
          </ControlTemplate.Triggers>
         </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);

    // Reads the history away from the window. The result is dropped if the page has changed meanwhile.
    void Load<T>(Func<T> read, Action<T> show)
    {
        int visit = ++pageLoad;
        _ = Run();
        async Task Run()
        {
            try
            {
                var value = await Task.Run(read);
                if (visit == pageLoad && IsLoaded) show(value);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                vm.Engine.History.Log(ex);
                if (visit == pageLoad) Alert(Lang.Friendly(ex), true);
            }
        }
    }
    int pageLoad;

    async void AutoCovers()
    {
        if (busy) return;
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        var folders = Selected;
        var recursive = vm.Recursive;
        var template = D;
        var token = Begin(L("Buscando carátulas…", "Scanning covers…"), out var bar);
        try
        {
            var targets = await Task.Run(() => vm.Engine.Plan(folders, recursive, token), token);
            var valid = targets.Where(t => t.Error == null).ToArray();
            bar.IsIndeterminate = false;
            bar.Maximum = Math.Max(1, valid.Length);
            int found = 0;
            foreach (var t in valid)
            {
                if (token.IsCancellationRequested) break;
                var match = CoverScanner.Detect(t.Folder, template, true);
                if (match != null)
                {
                    vm.Assigned[match.Folder] = match.Style;
                    found++;
                }
                bar.Value++;
                await Dispatcher.Yield(DispatcherPriority.Background);
            }
            End();
            shelf?.Refresh(); FoldersChosen();
            if (found > 0) Alert(L($"{found} carátulas detectadas · pulsa Aplicar para revisar", $"{found} covers detected · click Apply to review", $"找到 {found} 张封面 · 点击“应用”查看修改"));
            else Alert(L("No se encontraron imágenes ni ejecutables en las carpetas seleccionadas.", "No cover images or executables found in selected folders."), true);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { vm.Engine.History.Log(ex); if (busy) End(); Alert(Lang.Friendly(ex), true); }
        finally { if (busy) End(); }
    }
    CancellationToken Begin(string message, out ProgressBar bar)
    {
        active = new CancellationTokenSource();
        bar = new ProgressBar { IsIndeterminate = true, Height = 6, Foreground = C("Accent"), Background = C("Field"), BorderThickness = new Thickness(0) };
        var stop = ActionButton(L("Cancelar", "Cancel"), "\uE711", () => active?.Cancel());
        var card = Box(Stack(T(message, 17, "Text", true), Gap(bar, 0, 17, 0, 16), stop), "Panel", 20);
        card.Width = 410; card.VerticalAlignment = VerticalAlignment.Center;
        overlay.Child = card; overlay.Visibility = Visibility.Visible; stop.Focus(); return active.Token;
    }
    void End() { active?.Dispose(); active = null; Dismiss(); }
    void ShowInExplorer(string folder)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{folder}\"") { UseShellExecute = false })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception ex) { vm.Engine.History.Log(ex); Alert(Lang.Friendly(ex), true); }
    }
    void Restore(Entry[] entries, string? title = null)
    {
        if (busy) return;
        Modal(title ?? L("Restaurar iconos", "Restore icons"), Body(string.Join("\n", entries.Select(e => e.Folder))), async () =>
        {
            if (busy) return;
            Dismiss();
            var token = Begin(L("Restaurando…", "Restoring…"), out var bar);
            var errors = new List<string>();
            int ok = 0;
            try
            {
                bar.IsIndeterminate = false; bar.Maximum = entries.Length;
                foreach (var e in entries)
                {
                    if (token.IsCancellationRequested) break;
                    try { await Task.Run(() => vm.Engine.Undo(e.Id)); ok++; }
                    catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add(e.Folder + "\n" + Lang.Friendly(ex)); }
                    bar.Value++;
                }
            }
            finally { End(); BuildPage(); }
            if (errors.Count > 0) Modal(L("Revisar conflictos", "Review conflicts"), Body(string.Join("\n", errors)));
            else Alert(L($"{ok} restauradas", $"{ok} restored", $"已恢复 {ok} 个文件夹"));
        }, L("Restaurar", "Restore"));
    }
}
