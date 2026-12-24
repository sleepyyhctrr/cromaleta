using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Studio.App;

/// <summary>What is chosen of a list, with the habits of the Explorer: a press chooses one, with Ctrl it is added or taken away,
/// and with Shift all of those from the last one are chosen.</summary>
internal sealed class Picks(IReadOnlyList<string> order, HashSet<string> chosen)
{
    // Where Shift starts to count.
    int from = -1;
    /// <summary>The one that the keyboard is on, or -1.</summary>
    internal int At { get; private set; } = -1;
    internal bool Has(int index) => chosen.Contains(order[index]);

    internal void Press(int index, bool ctrl = false, bool shift = false)
    {
        if (index < 0 || index >= order.Count) return;
        if (shift)
        {
            from = Math.Clamp(from, 0, order.Count - 1);
            if (!ctrl) chosen.Clear();
            for (int i = Math.Min(from, index); i <= Math.Max(from, index); i++) chosen.Add(order[i]);
        }
        else
        {
            if (!ctrl) { chosen.Clear(); chosen.Add(order[index]); }
            else if (!chosen.Remove(order[index])) chosen.Add(order[index]);
            from = index;
        }
        At = index;
    }

    /// <summary>The keyboard goes to another one and chooses it. With Ctrl it only goes.</summary>
    internal void Go(int index, bool ctrl = false, bool shift = false)
    {
        if (ctrl && !shift && index >= 0 && index < order.Count) At = index;
        else Press(index, ctrl, shift);
    }

    internal void All() => chosen.UnionWith(order);
    internal void None() => chosen.Clear();

    /// <summary>Those that a frame drawn with the mouse touches, besides the ones that were there before.</summary>
    internal void Frame(IEnumerable<int> touched, IReadOnlyCollection<string> kept)
    {
        chosen.Clear(); chosen.UnionWith(kept);
        foreach (int i in touched) chosen.Add(order[i]);
    }

    /// <summary>The list is now another one. The keyboard stays as near as it can.</summary>
    internal void Fit(int? at = null) { At = Math.Min(at ?? At, order.Count - 1); from = At; }
}

/// <summary>Where each one of a number of equal things goes.</summary>
/// <param name="Side">The side of its picture.</param>
internal readonly record struct Grille(int Columns, double StepX, double StepY, double Left, double Top, double Side)
{
    internal Point At(int index) => new(Math.Round(Left + index % Columns * StepX), Math.Round(Top + index / Columns * StepY));
}

/// <summary>Equal things in rows, as many as there are. Only the ones in sight exist, and they are used again when others come in.</summary>
internal sealed class Tiles<T> : ScrollViewer where T : FrameworkElement
{
    readonly Func<T> make;
    readonly Action<T, int> fill;
    readonly Func<int, double, double, Grille> fit;
    readonly Dictionary<int, T> live = [];
    readonly Stack<T> spare = [];
    int count;
    internal Canvas Plane { get; } = new() { Background = Brushes.Transparent };
    internal Grille Grille { get; private set; } = new(1, 1, 1, 0, 0, 1);
    internal int FirstVisible { get; private set; }
    internal int LastVisible { get; private set; }
    internal IEnumerable<T> Live => live.OrderBy(p => p.Key).Select(p => p.Value);
    internal T? this[int index] => live.GetValueOrDefault(index);

    /// <param name="fit">How they are laid out, for how many there are and the room there is.</param>
    internal Tiles(Func<T> make, Action<T, int> fill, Func<int, double, double, Grille> fit)
    {
        (this.make, this.fill, this.fit) = (make, fill, fit);
        Content = Plane; Focusable = false;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto; HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        PanningMode = PanningMode.VerticalOnly;
        ScrollChanged += (_, e) => { if (e.VerticalChange != 0 || e.ViewportHeightChange != 0) Refresh(); };
        SizeChanged += (_, _) => Show(count);
    }

    internal void Show(int many)
    {
        count = many;
        if (ActualWidth < 60 || ActualHeight < 40) return;
        Grille = fit(count, ActualWidth, ActualHeight);
        double tall = Grille.Top * 2 + (count + Grille.Columns - 1) / Grille.Columns * Grille.StepY;
        // What fits does not scroll, not even by the part of a pixel that is lost when rounding.
        Plane.Height = tall <= ActualHeight ? double.NaN : tall;
        Refresh();
    }

    internal void Refresh()
    {
        if (ActualHeight < 40) return;
        double top = VerticalOffset - Grille.Top;
        int first = Math.Max(0, (int)Math.Floor(top / Grille.StepY) - 1) * Grille.Columns;
        int last = Math.Min(count, ((int)Math.Ceiling((top + ActualHeight) / Grille.StepY) + 1) * Grille.Columns) - 1;
        FirstVisible = count == 0 ? 0 : Math.Clamp(first, 0, count - 1);
        LastVisible = count == 0 ? -1 : Math.Clamp(last, 0, count - 1);
        foreach (var (index, gone) in live.Where(p => p.Key < first || p.Key > last).ToArray())
        {
            // The one with the keyboard is kept, or the arrows would be lost when the wheel takes it out of sight.
            if (index < count && gone.IsKeyboardFocusWithin) { Put(gone, index); continue; }
            live.Remove(index); gone.Visibility = Visibility.Collapsed; spare.Push(gone);
        }
        for (int i = first; i <= last; i++)
        {
            if (!live.TryGetValue(i, out var tile))
            {
                if (!spare.TryPop(out tile)) Plane.Children.Add(tile = make());
                tile.Visibility = Visibility.Visible;
                live[i] = tile;
            }
            Put(tile, i);
        }
        void Put(T tile, int index)
        {
            var at = Grille.At(index);
            Canvas.SetLeft(tile, at.X); Canvas.SetTop(tile, at.Y);
            fill(tile, index);
        }
    }

    internal void Reveal(int index)
    {
        if (index < 0 || index >= count) return;
        double top = Grille.At(index).Y, room = ViewportHeight > 0 ? ViewportHeight : ActualHeight;
        if (top - Grille.Top < VerticalOffset) ScrollToVerticalOffset(top - Grille.Top);
        else if (top + Grille.StepY > VerticalOffset + room) ScrollToVerticalOffset(top + Grille.StepY + Grille.Top - room);
        else return;
        UpdateLayout();
    }

    /// <summary>How many rows are seen at once.</summary>
    internal int Rows => Math.Max(1, (int)(ActualHeight / Grille.StepY));
}

/// <summary>A folder on the shelf.</summary>
internal sealed class ShelfTile : Border
{
    internal Image Now { get; } = Picture();
    internal Image Before { get; } = Picture();
    internal Grid Art { get; }
    internal TextBlock Title { get; } = new() { FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
    // Two folders can have the same name. Only then it matters where they are.
    internal TextBlock Place { get; } = new() { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
    internal TextBlock Pin { get; } = new() { Text = "\uE840", FontSize = 11, FontFamily = Platform.UiFonts.Icons, Margin = new(0, 2, 5, 0), VerticalAlignment = VerticalAlignment.Center };
    /// <summary>The name of its design, which follows the design while it is edited.</summary>
    internal TextBlock Look { get; } = new() { FontSize = 12 };
    internal string Path { get; private set; } = "";
    internal int Index { get; private set; } = -1;
    internal bool Chosen { get; private set; }
    /// <summary>What a screen reader does with it.</summary>
    internal Action<ShelfTile, bool?>? Asked;

    static Image Picture() => new() { Stretch = Stretch.Uniform, RenderTransformOrigin = new(.5, .5), Visibility = Visibility.Collapsed };

    internal ShelfTile()
    {
        Art = new Grid { Children = { Now, Before } };
        var name = new DockPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 6, 0, 0), Children = { Pin, Title } };
        Child = new StackPanel { Children = { Art, name, Place } };
        CornerRadius = new(10); BorderThickness = new(1.5); Padding = new(6, 8, 6, 6);
        Background = BorderBrush = Brushes.Transparent; Cursor = Cursors.Hand;
        Focusable = true; FocusVisualStyle = null;
        MouseEnter += (_, _) => Paint(); MouseLeave += (_, _) => Paint();
        GotKeyboardFocus += (_, _) => Paint(); LostKeyboardFocus += (_, _) => Paint();
        AutomationProperties.SetAutomationId(this, "FolderTile");
    }

    /// <summary>Which folder it is from now on, and whether it is chosen.</summary>
    internal void Become(string path, int index, bool chosen)
    {
        bool same = path == Path, was = Chosen;
        if (!same) { Now.Source = null; Now.Visibility = Before.Visibility = Visibility.Collapsed; }
        (Path, Index, Chosen) = (path, index, chosen);
        Paint();
        if (!same || was == chosen || UIElementAutomationPeer.FromElement(this) is not { } peer) return;
        peer.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, was, chosen);
        peer.RaiseAutomationEvent(chosen ? AutomationEvents.SelectionItemPatternOnElementAddedToSelection : AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
    }

    /// <summary>What it looks like. If it looked otherwise, one melts into the other.</summary>
    internal void Show(BitmapSource? face)
    {
        if (face == null || ReferenceEquals(face, Now.Source)) return;
        if (Now.Source is { } previous && IsVisible) Motion.Blend(Before, previous);
        Now.Source = face; Now.Visibility = Visibility.Visible;
    }

    void Paint()
    {
        bool contrast = Appearance.IsHighContrast;
        // The place of the keyboard matters to those who use it. With the mouse it would be one more frame.
        bool ring = IsKeyboardFocused && InputManager.Current.MostRecentInputDevice is KeyboardDevice;
        Background = Chosen ? App.BrushFor("Field") : IsMouseOver ? App.BrushFor("Hover") : Brushes.Transparent;
        BorderBrush = ring ? App.BrushFor(contrast && Chosen ? "Text" : "Accent") : contrast && Chosen ? App.BrushFor("Accent") : Brushes.Transparent;
        Title.Foreground = App.BrushFor("Text"); Place.Foreground = Look.Foreground = App.BrushFor("Muted");
        Pin.Foreground = App.BrushFor(contrast ? "Text" : "Accent");
        // In high contrast the grounds are alike: what is chosen is told by its frame and by the weight of its name.
        Title.FontWeight = contrast && Chosen ? FontWeights.Bold : FontWeights.Normal;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(ShelfTile tile) : FrameworkElementAutomationPeer(tile), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override string GetClassNameCore() => "FolderTile";
        protected override bool IsControlElementCore() => tile.IsVisible;
        public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.SelectionItem ? this : base.GetPattern(pattern);
        public bool IsSelected => tile.Chosen;
        public IRawElementProviderSimple? SelectionContainer
        {
            get
            {
                DependencyObject? up = tile;
                while (up is not (null or FolderShelf)) up = VisualTreeHelper.GetParent(up);
                return up is FolderShelf shelf && CreatePeerForElement(shelf) is { } peer ? ProviderFromPeer(peer) : null;
            }
        }
        public void Select() => tile.Asked?.Invoke(tile, null);
        public void AddToSelection() => tile.Asked?.Invoke(tile, true);
        public void RemoveFromSelection() => tile.Asked?.Invoke(tile, false);
    }
}

/// <summary>A shelf with the folders that somebody is working with. They are chosen as in the Explorer, and only the ones in sight exist.</summary>
internal sealed class FolderShelf : Grid
{
    readonly IReadOnlyList<string> order;
    readonly HashSet<string> chosen;
    readonly Tiles<ShelfTile> tiles;
    internal Picks Picks { get; }
    /// <summary>Another choice has been made.</summary>
    internal Action? Changed;
    /// <summary>The chosen ones are not wanted here.</summary>
    internal Action? Remove;
    /// <summary>What can be done with them has been asked for, on this tile or, without one, under the mouse.</summary>
    internal Action<ShelfTile?>? Menu;
    /// <summary>What is shown when the mouse rests on a folder.</summary>
    internal Func<ShelfTile, FrameworkElement>? Tip;
    /// <summary>Some folders share a name, so tiles keep room for the parent subtitle.</summary>
    internal bool Tagged { get; set; }

    /// <param name="dress">Gives a tile its pictures and its words.</param>
    internal FolderShelf(IReadOnlyList<string> order, HashSet<string> chosen, Brush ground, Action<ShelfTile> dress)
    {
        (this.order, this.chosen) = (order, chosen);
        Picks = new(order, chosen);
        bool contrast = Appearance.IsHighContrast;
        // The same ground as in the time machine.
        Children.Add(new Border { Background = contrast ? App.BrushFor("Canvas") : ground, CornerRadius = new(Desk.Round), BorderThickness = new(contrast ? 2 : 0), BorderBrush = App.BrushFor("Line") });
        tiles = new(Tile, (tile, i) =>
        {
            tile.Width = Math.Max(0, tiles!.Grille.StepX - 10); tile.VerticalAlignment = VerticalAlignment.Top; tile.Height = double.NaN;
            tile.Art.Width = tile.Art.Height = tiles.Grille.Side;
            tile.Become(order[i], i, Picks.Has(i));
            // One stop for the tab key: the last one that was used or, if it is out of sight, the first one that is seen.
            int tab = Picks.At >= tiles.FirstVisible && Picks.At <= tiles.LastVisible ? Picks.At : tiles.FirstVisible;
            KeyboardNavigation.SetIsTabStop(tile, i == tab);
            AutomationProperties.SetPositionInSet(tile, i + 1); AutomationProperties.SetSizeOfSet(tile, order.Count);
            dress(tile);
        }, Fit) { Margin = new(0, 6, 4, 6) };
        Children.Add(tiles);
        tiles.Plane.MouseLeftButtonDown += Draw;
        tiles.Plane.MouseMove += (_, _) => Stretch();
        tiles.Plane.MouseLeftButtonUp += (_, _) => tiles.Plane.ReleaseMouseCapture();
        tiles.Plane.LostMouseCapture += (_, _) => Drawn();
        tiles.Plane.MouseRightButtonUp += (_, e) => { if (!e.Handled) Menu?.Invoke(null); e.Handled = true; };
        AutomationProperties.SetAutomationId(this, "FolderShelf");
    }

    /// <summary>The tiles that exist. With hundreds of folders they are only a few more than the ones that are seen.</summary>
    internal IReadOnlyList<ShelfTile> Seen => [.. tiles.Live];
    internal double Offset { get => tiles.VerticalOffset; set => tiles.ScrollToVerticalOffset(value); }

    /// <summary>There are other folders.</summary>
    internal void Show() { tiles.Show(order.Count); }
    /// <summary>They are the same ones, but they may look otherwise.</summary>
    internal void Refresh() => tiles.Refresh();

    // A few are as large as fits. When they are many they keep a good size and the wheel brings the rest.
    Grille Fit(int count, double wide, double tall)
    {
        double extra = Tagged ? 14 : 0;
        const double Air = 26, Least = 64, Most = 116;
        double w = wide - 2 * Air, h = tall - 2 * 14;
        int columns = Enumerable.Range(1, 8).MaxBy(Large);
        double side = Math.Floor(Math.Min(Large(columns), Most));
        double Large(int c) => Math.Min(w / c / 1.5, h / Rows(c) - (56 + extra));
        int Rows(int c) => Math.Max(1, (count + c - 1) / c);
        if (side < Least)
        {
            columns = Math.Max(1, (int)(w / 124));
            return new(columns, Math.Floor(w / columns), Least + 54 + extra, Air + (w - Math.Floor(w / columns) * columns) / 2, 12, Least);
        }
        double stepX = Math.Floor(Math.Min(side * 1.62, w / columns)), stepY = Math.Min(Math.Floor(side * 1.18) + 54 + extra, Math.Floor(h / Rows(columns)));
        return new(columns, stepX, stepY, Math.Round((wide - columns * stepX) / 2), Math.Max(6, Math.Floor((tall - Rows(columns) * stepY) / 2)), side);
    }

    ShelfTile Tile()
    {
        var tile = new ShelfTile();
        var tip = new ToolTip();
        tile.ToolTip = tip;
        tile.ToolTipOpening += (_, e) =>
        {
            if (Tip?.Invoke(tile) is { } content) tip.Content = content;
            else e.Handled = true;
        };
        tile.MouseLeftButtonDown += (_, e) => { tile.Focus(); Press(tile.Index, Keyboard.Modifiers); e.Handled = true; };
        tile.MouseRightButtonDown += (_, e) => { tile.Focus(); if (!tile.Chosen) Press(tile.Index, ModifierKeys.None); e.Handled = true; };
        tile.MouseRightButtonUp += (_, e) => { Menu?.Invoke(null); e.Handled = true; };
        tile.Asked = (t, add) => { if (!t.IsVisible || t.Index < 0 || t.Index >= order.Count) return; if (add == null) Press(t.Index, ModifierKeys.None); else if (add != t.Chosen) Press(t.Index, ModifierKeys.Control); };
        return tile;
    }

    internal void Press(int index, ModifierKeys with)
    {
        typed = "";
        Picks.Press(index, with.HasFlag(ModifierKeys.Control), with.HasFlag(ModifierKeys.Shift));
        Chose(IsKeyboardFocusWithin);
    }

    /// <summary>A key. It says whether it was for the shelf.</summary>
    internal bool Strike(Key key, ModifierKeys with)
    {
        if (order.Count == 0 || with.HasFlag(ModifierKeys.Alt) || with.HasFlag(ModifierKeys.Windows)) return false;
        bool ctrl = with.HasFlag(ModifierKeys.Control), shift = with.HasFlag(ModifierKeys.Shift);
        int at = Picks.At, last = order.Count - 1, row = tiles.Grille.Columns;
        switch (key)
        {
            case Key.A when ctrl && !shift: Picks.All(); break;
            case Key.Delete when !ctrl && !shift: if (chosen.Count == 0) return false; Remove?.Invoke(); return true;
            case Key.Apps: case Key.F10 when shift: Menu?.Invoke(at < 0 ? null : tiles[at]); return true;
            // It is enough by itself: with the arrows alone there is always one chosen, and Ctrl walks without choosing.
            case Key.Space when at >= 0: Picks.Press(at, !shift || ctrl, shift); break;
            case Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown:
                Picks.Go(at < 0 ? 0 : key switch
                {
                    Key.Left => Math.Max(0, at - 1),
                    Key.Right => Math.Min(last, at + 1),
                    Key.Up => at < row ? at : at - row,
                    // Under it there may be nothing, but there is still a row.
                    Key.Down => at + row <= last ? at + row : at / row < last / row ? last : at,
                    Key.PageUp => Math.Max(at % row, at - row * tiles.Rows),
                    Key.PageDown => Math.Min(last, at + row * tiles.Rows),
                    Key.Home => 0,
                    _ => last
                }, ctrl, shift);
                break;
            default: return false;
        }
        typed = "";
        Chose(true, key is not (Key.A or Key.Space));
        return true;
    }

    void Chose(bool focus, bool reveal = true)
    {
        if (reveal) tiles.Reveal(Picks.At);
        tiles.Refresh();
        if (focus && Picks.At >= 0) tiles[Picks.At]?.Focus();
        Changed?.Invoke();
    }

    /// <summary>The keyboard goes to the shelf, where it was.</summary>
    internal void Take() => (tiles[Math.Max(0, Picks.At)] ?? tiles.Live.FirstOrDefault())?.Focus();
    /// <summary>One of them is brought into sight.</summary>
    internal void Reveal(int index) => tiles.Reveal(index);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // In the middle of a name, a space is one more letter.
        bool letter = e.Key == Key.Space && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift && Typing;
        if (!e.Handled && !letter && Strike(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers)) e.Handled = true;
        base.OnKeyDown(e);
    }

    // ---- By its first letters

    string typed = "";
    long typedAt;
    bool Typing => typed.Length > 0 && Environment.TickCount64 - typedAt <= 1000;
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || e.Text.Length == 0 || char.IsControl(e.Text[0])) return;
        if (e.Text == " " && !Typing) return;
        Type(e.Text, Environment.TickCount64);
        e.Handled = true;
    }
    internal void Type(string text, long when)
    {
        if (order.Count == 0) return;
        typed = when - typedAt > 1000 ? text : typed + text;
        typedAt = when;
        // The same letter again goes to the next one that starts with it.
        bool again = typed.Length > 1 && typed.All(c => c == typed[0]);
        string start = again ? typed[..1] : typed;
        int from = Math.Max(0, Picks.At + (again || typed.Length == 1 ? 1 : 0));
        for (int i = 0; i < order.Count; i++)
        {
            int index = (from + i) % order.Count;
            if (!System.IO.Path.GetFileName(order[index]).StartsWith(start, StringComparison.CurrentCultureIgnoreCase)) continue;
            Picks.Go(index); Chose(true);
            return;
        }
    }

    // ---- With a frame

    Point? start;
    string[] kept = [];
    readonly System.Windows.Shapes.Rectangle frame = new() { StrokeThickness = 1, IsHitTestVisible = false, RadiusX = 3, RadiusY = 3 };
    DispatcherTimer? walk;

    void Draw(object sender, MouseButtonEventArgs e)
    {
        bool more = Keyboard.Modifiers.HasFlag(ModifierKeys.Control) || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        Take();
        kept = more ? [.. chosen] : [];
        start = e.GetPosition(tiles.Plane);
        frame.Width = frame.Height = 0;
        frame.Stroke = App.BrushFor("Accent"); frame.Fill = Appearance.IsHighContrast ? Brushes.Transparent : App.BrushFor("Hover");
        Panel.SetZIndex(frame, 5);
        if (!tiles.Plane.Children.Contains(frame)) tiles.Plane.Children.Add(frame);
        tiles.Plane.CaptureMouse();
        // While the mouse waits beyond the edge, the shelf keeps going.
        walk ??= new(TimeSpan.FromMilliseconds(30), DispatcherPriority.Input, (_, _) =>
        {
            double y = Mouse.GetPosition(tiles).Y, by = y < 0 ? y : y > tiles.ActualHeight ? y - tiles.ActualHeight : 0;
            if (by == 0) return;
            tiles.ScrollToVerticalOffset(tiles.VerticalOffset + by / 2); tiles.UpdateLayout(); Stretch();
        }, Dispatcher);
        walk.Start();
        Encircle(new(start.Value, start.Value));
        e.Handled = true;
    }

    void Stretch()
    {
        if (start is not { } from || !tiles.Plane.IsMouseCaptured) return;
        var to = Mouse.GetPosition(tiles.Plane);
        to = new(Math.Clamp(to.X, 0, tiles.Plane.ActualWidth), Math.Clamp(to.Y, 0, tiles.Plane.ActualHeight));
        if ((to - from).Length < 4 && frame.Width == 0) return;
        var area = new Rect(from, to);
        Canvas.SetLeft(frame, area.X); Canvas.SetTop(frame, area.Y); (frame.Width, frame.Height) = (area.Width, area.Height);
        Encircle(area);
    }

    /// <summary>Those that the frame touches are chosen. Without a size, none.</summary>
    internal void Encircle(Rect area)
    {
        var g = tiles.Grille;
        IEnumerable<int> Touched()
        {
            if (area.Width == 0 && area.Height == 0 || g.StepX <= 10 || g.StepY <= 8) yield break;
            for (int row = Math.Max(0, (int)((area.Top - g.Top) / g.StepY)); row <= (area.Bottom - g.Top) / g.StepY; row++)
                for (int column = 0; column < g.Columns && row * g.Columns + column is var i && i < order.Count; column++)
                    if (new Rect(g.At(i), new Size(Math.Max(0, g.StepX - 10), Math.Max(0, g.StepY - 8))).IntersectsWith(area)) yield return i;
        }
        Picks.Frame(Touched(), kept);
        Chose(false, false);
    }

    void Drawn() { start = null; kept = []; walk?.Stop(); tiles.Plane.Children.Remove(frame); }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(FolderShelf shelf) : FrameworkElementAutomationPeer(shelf), ISelectionProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
        protected override string GetClassNameCore() => "FolderShelf";
        // In the order in which they are seen, whatever tile each one uses.
        protected override List<AutomationPeer> GetChildrenCore() => [.. shelf.Seen.Select(CreatePeerForElement)];
        public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.Selection ? this : pattern == PatternInterface.Scroll ? CreatePeerForElement(shelf.tiles)?.GetPattern(pattern) : base.GetPattern(pattern);
        public bool CanSelectMultiple => true;
        public bool IsSelectionRequired => false;
        public IRawElementProviderSimple[] GetSelection() => [.. shelf.Seen.Where(t => t.Chosen).Select(t => ProviderFromPeer(CreatePeerForElement(t)))];
    }
}
