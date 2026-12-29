using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.App;

/// <summary>A folder shown on the time machine shelf. The same key is the same folder at another moment.</summary>
internal sealed record DeskThing(string Key, string Name, BitmapSource? Picture, bool Bright = true, string Path = "", bool Picked = false);

/// <summary>A shelf of folders in miniature. It shows how folders looked, and touches nothing.
/// When it is given another look, only what is different changes, so the eye finds it.</summary>
internal sealed class Desk : Grid
{
    // Up to here they are all in sight. With more, the shelf scrolls.
    internal const int Shelf = 24, Most = 400;
    internal const double Round = 16;
    readonly Border ground = new(), edge = new() { BorderThickness = new(1) };
    readonly Canvas stand = new() { Background = Brushes.Transparent };
    readonly ScrollViewer room;
    /// <summary>A folder has been pressed, or, without one, the shelf.</summary>
    internal Action<string?>? Pick;
    readonly List<string> order = [];
    readonly Dictionary<string, (Button Tile, Grid Art, Image Now, Image Before, TextBlock Name)> tiles = [];

    internal Desk(Brush ground)
    {
        this.ground.Background = Contrast ? App.BrushFor("Canvas") : ground;
        foreach (var layer in new[] { this.ground, edge }) layer.CornerRadius = new(Round);
        edge.BorderThickness = new(Contrast ? 2 : 1); edge.BorderBrush = Contrast ? App.BrushFor("Line") : null;
        room = new() { Content = stand, Focusable = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        edge.IsHitTestVisible = false;
        foreach (UIElement layer in new UIElement[] { this.ground, room, edge }) Children.Add(layer);
        stand.MouseLeftButtonDown += (_, _) => Pick?.Invoke(null);
        SizeChanged += (_, _) => Settle();
        AutomationProperties.SetAutomationId(this, "Desk");
    }
    static bool Contrast => Appearance.IsHighContrast;
    // What stays as it is steps back, but its name can still be read.
    const double Quiet = .56;

    internal void Show(IReadOnlyList<DeskThing> things)
    {
        // One that no longer fits leaves too, or it would stay where it was, over the others.
        if (things.Count > Most) things = [.. things.Take(Most)];
        // Folders keep their place while they are there: a shelf that shuffles itself cannot be compared.
        foreach (var gone in tiles.Keys.Except(things.Select(t => t.Key)).ToArray()) { stand.Children.Remove(tiles[gone].Tile); tiles.Remove(gone); }
        order.Clear();
        foreach (var thing in things)
        {
            if (!tiles.TryGetValue(thing.Key, out var tile)) stand.Children.Add((tiles[thing.Key] = tile = Tile(thing.Key)).Tile);
            order.Add(thing.Key);
            tile.Name.Text = thing.Name;
            tile.Tile.ToolTip = thing.Path.Length > 0 ? thing.Path : null;
            tile.Tile.IsHitTestVisible = tile.Tile.Focusable = Pick != null && thing.Path.Length > 0;
            tile.Tile.Background = thing.Picked ? App.BrushFor("Tint") : Brushes.Transparent;
            tile.Tile.BorderBrush = thing.Picked ? App.BrushFor("Accent") : Brushes.Transparent;
            AutomationProperties.SetName(tile.Tile, thing.Name);
            AutomationProperties.SetItemStatus(tile.Tile, thing.Picked ? "✓" : "");
            // In high contrast nothing is faint: what would change is told by the weight and the colour of its name.
            if (Contrast) { bool told = thing.Bright && things.Any(t => !t.Bright); tile.Name.FontWeight = told ? FontWeights.Bold : FontWeights.Normal; tile.Name.Foreground = App.BrushFor(thing.Bright ? "Text" : "Muted"); }
            if (IsVisible) Motion.Fade(tile.Tile, thing.Bright || Contrast ? 1 : Quiet, 160); else tile.Tile.Opacity = thing.Bright || Contrast ? 1 : Quiet;
            if (ReferenceEquals(tile.Now.Source, thing.Picture)) continue;
            if (tile.Now.Source is { } previous) Motion.Blend(tile.Before, previous);
            tile.Now.Source = thing.Picture;
            if (IsVisible) Motion.Select(tile.Now);
        }
        Settle();
    }

    // Everything is placed at its real size, so that the names are as sharp as any other text of the window.
    void Settle()
    {
        double wide = this.ActualWidth, tall = this.ActualHeight;
        if (wide < 60 || tall < 60 || order.Count == 0) return;
        // As many in a row as makes them largest.
        bool many = order.Count > Shelf;
        int columns = many ? Math.Max(1, (int)((wide - 48) / 122)) : Enumerable.Range(1, 6).MaxBy(c => Math.Min((wide - 48) / c / 1.5, (tall - 40) / ((order.Count + c - 1) / c) / 1.62));
        int rows = (order.Count + columns - 1) / columns;
        // They no longer fit at a glance: they keep a good size, and the wheel brings the rest.
        if (many) tall = rows * 122 + 40;
        stand.Height = many ? tall : double.NaN;
        double art = many ? 76 : Math.Clamp(Math.Min((wide - 48) / columns / 1.5, (tall - 40) / rows / 1.62), 40, 116);
        double stepX = many ? (wide - 48) / columns : Math.Min(art * 1.62, (wide - 48) / columns), stepY = Math.Min(art * 1.62, (tall - 40) / rows);
        double left = (wide - columns * stepX) / 2, top = (tall - rows * stepY) / 2 + 6;
        for (int i = 0; i < order.Count; i++)
        {
            var tile = tiles[order[i]];
            tile.Tile.Width = stepX - 6; tile.Art.Width = tile.Art.Height = Math.Round(art);
            Canvas.SetLeft(tile.Tile, Math.Round(left + i % columns * stepX) + 3); Canvas.SetTop(tile.Tile, Math.Round(top + i / columns * stepY));
        }
    }

    (Button, Grid, Image, Image, TextBlock) Tile(string key)
    {
        Image Picture() => new() { Stretch = Stretch.Uniform, RenderTransformOrigin = Platform.Desktop.Origin(.5, .5) };
        var (now, before) = (Picture(), Picture());
        before.Visibility = Visibility.Collapsed;
        var name = new TextBlock { FontSize = 13, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new(0, 5, 0, 0), Foreground = App.BrushFor("Text") };
        var art = new Grid { Children = { now, before } };
        var tile = new Button { Content = new StackPanel { Children = { art, name } }, Padding = new(2, 6, 2, 6), HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent };
        AutomationProperties.SetAutomationId(tile, "DeskThing");
        tile.Click += (_, _) => Pick?.Invoke(key);
        return (tile, art, now, before, name);
    }
}
