using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Studio.App;
using Studio.App.Platform;
using Studio.Art;
using Studio.Core;

internal static partial class Program
{
    static void VerifyClassicUi(MainWindow main, Workspace vm, string temp, Action<string> click,
        Action<int> wait, Func<Button, string> label, Action<string> snapshot)
    {
        if (main.FontFamily.Source != "Segoe UI" || UiFonts.Icons.Source != "Segoe MDL2 Assets" ||
            main.FindResource("IconTypeface") != UiFonts.Icons ||
            !new Typeface(UiFonts.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
                .TryGetGlyphTypeface(out var font))
            throw new InvalidOperationException("Classic Windows typefaces");
        void CheckIcons()
        {
            var glyphs = Descendants<TextBlock>(main).Where(t => t.FontFamily.Source == UiFonts.Icons.Source)
                .SelectMany(t => t.Text).Where(c => c >= 0xE000).Distinct().ToArray();
            if (glyphs.Length == 0 || glyphs.Any(c => !font.CharacterToGlyphMap.TryGetValue(c, out ushort index) || index == 0))
                throw new InvalidOperationException("Missing MDL2 glyphs");
        }
        CheckIcons();
        click("Settings");
        CheckIcons();
        if (!Installation.IsPackaged)
        {
            var hint = Descendants<TextBlock>(main).Single(t => t.Text.Contains("right-click empty space"));
            if (hint.Text.Contains("Show more options")) throw new InvalidOperationException("Wrong Explorer menu hint");
        }
        snapshot("classic-settings");

        var area = new Rect(0, 0, 1024, 480);
        var topLeft = WindowFrame.PopupPosition(area, new Size(448, 650), new Point(800, 470), 48);
        if (topLeft.Y != 12 || topLeft.X > 1024 - 448 - 12) throw new InvalidOperationException("Short desktop");
        var folder = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(temp, "Fotos")).FullName;
        void CheckPopup(Window popup, string action)
        {
            popup.WindowStartupLocation = WindowStartupLocation.Manual;
            popup.Left = -3800; popup.Top = 30; popup.ShowInTaskbar = false; popup.ShowActivated = false;
            popup.Topmost = false;
            popup.MaxHeight = 360;
            popup.Show();
            try
            {
                wait(160);
                var scroll = Descendants<ScrollViewer>(popup).First();
                var button = Descendants<Button>(popup).Single(b => label(b) == action);
                button.BringIntoView();
                wait(160);
                var origin = button.TranslatePoint(new Point(), scroll);
                if (popup.ActualHeight > 361 || scroll.ScrollableHeight <= 0 ||
                    origin.Y < -1 || origin.Y + button.ActualHeight > scroll.ActualHeight + 1 ||
                    !button.IsEnabled || !button.IsVisible)
                    throw new InvalidOperationException($"Inaccessible footer: {action}");
            }
            finally { popup.Close(); }
        }
        CheckPopup(new QuickWindow(vm, folder, null, false), "Apply");
        CheckPopup(new NewFolderWindow(vm, folder, null, null, false), "Create folder");
        Console.WriteLine($"OK · UI policy {App.WindowsBuild}, real host {Environment.OSVersion.Version.Build} · classic menu, MDL2, short popups");
    }

    static void VerifyUi(MainWindow window, Workspace vm, Action<string> click, Action<int> wait,
        Func<Button, string> label, Action<string> snapshot)
    {
        static ScrollViewer ParentScroll(DependencyObject child)
        {
            while (child is not ScrollViewer)
                child = VisualTreeHelper.GetParent(child) ?? throw new InvalidOperationException("Missing viewport");
            return (ScrollViewer)child;
        }

        // Derive positions from the actual unfiltered view. This works at fractional DPIs too.
        void CheckFilter(bool list, bool english)
        {
            var ordered = Catalog.All.OrderBy(d => d.Collection switch
                { "Tactile" => 0, "Craft" or "Elemental" => 1, _ => 2 }).ToArray();
            var names = ordered.Select(d => d.Title(english)).ToHashSet();
            var search = Descendants<TextBox>(window).First(t => t.IsVisible && t.IsEnabled);
            var first = Descendants<Button>(window).First(b => b.IsVisible && label(b) == ordered[0].Title(english));
            var host = ParentScroll(first);
            Button[] Cards() => Descendants<Button>(host).Where(b => b.IsVisible && names.Contains(label(b))).ToArray();
            Point Position(Button b) => b.TranslatePoint(new Point(), host);
            var slots = Cards().Select(Position).ToArray();
            if (slots.Length != ordered.Length || (slots[1].Y != slots[0].Y) != list)
                throw new InvalidOperationException("Missing or misplaced tiles before search");
            host.ScrollToBottom();
            wait(150);
            foreach (var query in new[] { "f", "  FoToS ", "fotos", "f", "___no_result___", " Studio ", "" })
            {
                search.Text = query;
                wait(100);
                var expected = ordered.Where(d => $"{d.Name} {d.English} {d.Collection} {d.Color} {d.End} {d.Symbol} {d.Shape} {d.Texture}"
                    .Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)).Select(d => d.Title(english));
                var cards = Cards();
                if (host.VerticalOffset != 0 || !cards.Select(label).SequenceEqual(expected))
                    throw new InvalidOperationException($"Unexpected results or offset for '{query}'");
                for (int i = 0; i < cards.Length; i++)
                    if ((Position(cards[i]) - slots[i]).Length > 1.5)
                        throw new InvalidOperationException($"Gap at {i} for '{query}'");
                if (query == "fotos") snapshot($"search-{(list ? "list" : "grid")}-{(english ? "en" : "es")}");
            }
        }

        CheckFilter(false, false);
        click("Lista"); CheckFilter(true, false);
        click("Cuadrícula");
        click("Fotos");
        click("Estudio de diseño");
        var slider = Descendants<Slider>(window).First();
        var thumb = Descendants<System.Windows.Shapes.Ellipse>(slider).Single();
        var startingBrush = thumb.Fill;
        vm.Edit(vm.Current with { Color = "#D23998" });
        wait(100);
        if (thumb.Fill is not SolidColorBrush live || startingBrush is not SolidColorBrush old || live.Color == old.Color)
            throw new InvalidOperationException("Stale accent in the live slider");
        click("Silueta");
        var previews = Descendants<Image>(window).Where(i => i.Width == 46 && i.IsVisible).ToArray();
        if (previews.Length != Enum.GetValues<Shape>().Length) throw new InvalidOperationException("Shape count");
        var scroll = ParentScroll(previews[0]);
        for (double y = 0; y < scroll.ExtentHeight; y += Math.Max(1, scroll.ViewportHeight * .8))
        {
            scroll.ScrollToVerticalOffset(y);
            wait(150);
            foreach (var preview in previews)
            {
                double top = preview.TranslatePoint(new Point(), scroll).Y;
                if (top < scroll.ViewportHeight && top + preview.Height > 0 && preview.Source == null)
                    throw new InvalidOperationException("Empty shape in viewport");
            }
        }
        if (previews.Any(p => p.Source == null)) throw new InvalidOperationException("Missing shape after scroll");
        scroll.ScrollToHome();
        wait(120);
        snapshot("shape-scroll");
        click("Ajustes"); click("Claro"); click("English"); click("Library");
        window.Width = 1024; window.Height = 690;
        wait(200);
        CheckFilter(false, true);
        click("List"); CheckFilter(true, true);
        click("Grid"); CheckFilter(false, true);
        // Open a real popup and choose an option after the gallery has been rebuilt.
        click("Collections");
        var tactile = PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Select(s => s.RootVisual).Where(v => v != null && v != window)
            .SelectMany(v => Descendants<Button>(v!))
            .Single(b => b.IsVisible && label(b) == "Tactile");
        tactile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        wait(180);
        var titles = Catalog.All.Select(d => d.English).ToHashSet();
        var expectedNames = Catalog.All.Where(d => d.Collection == "Tactile").Select(d => d.English).ToArray();
        var tile = Descendants<Button>(window).First(b => b.IsVisible && label(b) == expectedNames[0]);
        var filtered = Descendants<Button>(ParentScroll(tile)).Where(b => b.IsVisible && titles.Contains(label(b))).Select(label);
        if (!filtered.SequenceEqual(expectedNames))
            throw new InvalidOperationException("Unexpected collection after opening menu");
        Console.WriteLine($"OK · filters, layout, accent, scroll · {Catalog.All.Count} designs and {previews.Length} shapes");
    }
}
