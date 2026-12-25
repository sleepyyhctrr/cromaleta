using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Studio.App;
using Studio.Art;

internal static partial class Program
{
    static void VerifyAtelier(MainWindow window, Workspace w, Action<string> click, Action<int> wait, Action<string> shot, string part = "all")
    {
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
        T Find<T>(string id) where T : FrameworkElement =>
            Descendants<T>(window).FirstOrDefault(t => t.IsVisible && AutomationProperties.GetAutomationId(t) == id)
            ?? throw new InvalidOperationException("Missing " + id);
        void PressId(string id)
        {
            Find<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(240);
        }
        void Send(UIElement sender, Key key)
        {
            // WPF shares device modifiers with the active desktop, even for a routed test event.
            for (int i = 0; i < 50 && Keyboard.Modifiers != ModifierKeys.None; i++) wait(60);
            Require(Keyboard.Modifiers == ModifierKeys.None, "Physical modifier held during key test");
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, key)
                { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            sender.RaiseEvent(args);
            wait(170);
        }
        void Layout(int index)
        {
            click("Ajustes");
            PressId("Layout-" + index);
            Require(w.Prefs.WorkspaceLayout == index, "Layout picker");
            click("Biblioteca");
            wait(200);
        }
        bool all = part == "all";
        bool runA = all || part == "a";
        bool runB = all || part == "b";
        bool runC = all || part == "c";
        Image artwork = null!;
        Point anchor = default;
        Point Origin() => artwork.TranslatePoint(new Point(), window);
        Button Tile(Design design) => Descendants<Button>(window).First(b => b.IsVisible && b.Tag is Design value && value == design);
        void Drag(string name, bool cancel, double dx, double dy)
        {
            var thumb = Find<Thumb>(name.StartsWith("Gradient-", StringComparison.Ordinal) ? name : "Handle-" + name);
            thumb.RaiseEvent(new DragStartedEventArgs(thumb.Width / 2, thumb.Height / 2) { RoutedEvent = Thumb.DragStartedEvent });
            for (int i = 0; i < 2; i++)
                thumb.RaiseEvent(new DragDeltaEventArgs(dx, dy) { RoutedEvent = Thumb.DragDeltaEvent });
            if (cancel) Send(thumb, Key.Escape);
            thumb.RaiseEvent(new DragCompletedEventArgs(dx, dy, false) { RoutedEvent = Thumb.DragCompletedEvent });
            wait(130);
        }
        // Delete, the menu of the other button and an emoji stuck from the layers, in whatever layout.
        void VerifyStickerKeys()
        {
            var start = w.Current;
            int count = start.Stickers.Length;
            Send(window, Key.Delete);
            Require(w.Current.Stickers.Length == count - 1, "Delete takes the sticker in hand");
            click("Deshacer · Ctrl Z");
            Require(w.Current == start, "One undo for Delete");
            var box = Descendants<TextBox>(window).FirstOrDefault(t => t.IsVisible);
            if (box != null) { Send(box, Key.Delete); Require(w.Current == start, "Delete in a text box is of the text"); }
            var board = (Grid)Find<Image>("CanvasArtwork").Parent;
            board.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = UIElement.PreviewMouseRightButtonUpEvent });
            wait(200);
            Require(Popups().Any(b => AutomationProperties.GetAutomationId(b) == "StickerMenuAdd"), "Menu of the canvas");
            foreach (var popup in PresentationSource.CurrentSources.OfType<HwndSource>().Select(s => s.RootVisual).OfType<FrameworkElement>().Select(f => f.Parent).OfType<Popup>().ToArray()) popup.IsOpen = false;
            wait(400);
            PressId("Tool-4");
            click("Símbolo"); click("Emojis"); PressId("Symbol-" + Emoji.Common[0]);
            Require(w.Current.Stickers.Length == count + 1 && w.Current.Stickers[^1].IsEmoji, "Emoji stuck from the layers");
            var stuck = w.Current;
            Drag("Move", false, -7, 4);
            Require(w.Current.Stickers[^1].Position.X == stuck.Stickers[^1].Position.X - 7 && w.Current.Positions[0] == stuck.Positions[0], "The emoji itself is moved");
            Drag("Resize", false, 8, 8);
            Require(w.Current.Stickers[^1].Position.Scale > stuck.Stickers[^1].Position.Scale, "The emoji itself is resized");
            shot("sticker-emoji-" + w.Prefs.WorkspaceLayout);
            var one = w.Current;
            window.DuplicateSticker(); wait(200);
            Require(w.Current.Stickers.Length == count + 2 && w.Current.Stickers[^1].IsEmoji && w.Current.Stickers[^1].Position != one.Stickers[^1].Position, "Duplicate the one in hand");
            Send(window, Key.Delete);
            Require(w.Current.Stickers.SequenceEqual(one.Stickers), "The copy was the one in hand");
            while (w.Current != start) click("Deshacer · Ctrl Z");
        }
        IEnumerable<Button> Popups() => PresentationSource.CurrentSources.OfType<HwndSource>().Select(s => s.RootVisual).OfType<DependencyObject>().Where(r => r != window).SelectMany(Descendants<Button>);
        void PrepareStudio()
        {
            w.Prefs.Welcomed = true;
            w.Prefs.StudioFloating = true;
            w.Prefs.Accent = 6;
            w.Prefs.StartAtHome = false;
            w.Prefs.SmartDock = true;
            w.Prefs.SuperDock = false;
            App.Theme(1, 6);
            Layout(1);
            var initial = Catalog.All.First(d => d.English == "Boarding Pass");
            Tile(initial).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(240);
            click("Estudio de diseño");
            wait(200);
        }
        void AddTwoStickers()
        {
            PressId("Tool-1");
            PressId("Sticker-heart");
            Drag("Move", false, -18, 5);
            Drag("Rotate", false, 6, 12);
            Drag("Resize", false, 10, 10);
            PressId("StickerAdd");
            PressId("Sticker-star");
            PressId("StickerLock");
            PressId("StickerLock");
            PressId("StickerDown");
            PressId("StickerUp");
            PressId("StickerAdd");
            PressId("Sticker-music");
            PressId("StickerDown");
            PressId("StickerColor");
            Descendants<TextBox>(window).Single(t => t.IsVisible && t.MaxLength == 7).Text = "#CA304E";
            wait(160);
            click("Usar color");
            PressId("Tool-0");
        }
        if (runA)
        {
        w.Prefs.Welcomed = true;
        w.Prefs.StudioFloating = true;
        w.Prefs.Accent = 6;
        App.Theme(1, 6);
        Layout(1);
        click("Inicio");
        shot("home");
        void StartHere(bool value)
        {
            var toggle = Find<CheckBox>("HomeStartup");
            toggle.IsChecked = value;
            toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            wait(160);
            if (value)
            {
                var check = Find<CheckBox>("HomeStartup");
                var box = (Border)check.Template.FindName("box", check);
                Require(box.Background == App.BrushFor("Accent"), "Startup switch ignored accent");
            }
            Require(new Workspace(new Studio.Core.Journal(w.Engine.History.Root)).Prefs.StartAtHome == value, "Remember startup");
        }
        StartHere(true);
        StartHere(false);
        var first = Find<UniformGrid>("HomeShelf").Children.Cast<Button>().First().Tag;
        PressId("ShelfNext");
        Require(Find<UniformGrid>("HomeShelf").Children.Cast<Button>().First().Tag != first, "Home paging");
        PressId("ShelfPrevious");
        var home = w.Current;
        PressId("HomeResume");
        Require(w.Current == home, "Opening the current design changed it");
        click("Inicio");
        shot("home-session");
        click("Biblioteca");
        var selected = Catalog.All.First(d => d.English == "Boarding Pass");
        Tile(selected).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        wait(240);
        shot("atelier-library");
        var search = Descendants<TextBox>(window).First(t => t.IsVisible);
        search.Text = "Boarding Pass";
        wait(180);
        Send(search, Key.Space);
        Require(!Descendants<DockPanel>(window).Any(t => AutomationProperties.GetAutomationId(t) == "QuickLookView"), "Space in search");
        Send(Tile(selected), Key.Space);
        Require(Descendants<TextBlock>(Find<DockPanel>("QuickLookView")).Any(t => t.Text == "1  /  1"), "Quick Look ignored a filter");
        Send(window, Key.Escape);
        search.Text = "";
        wait(200);
        Send(Tile(selected), Key.Space);
        Find<DockPanel>("QuickLookView");
        Send(window, Key.Right);
        shot("quick-look");
        Send(window, Key.Escape);
        Require(w.Current == selected, "Quick Look changed the design");
        click("Estudio de diseño");
        shot("atelier");
        artwork = Find<Image>("CanvasArtwork");
        anchor = Origin();
        PressId("EditGradient");
        PressId("ToggleMiddle");
        var gradient = w.Current;
        Require(gradient.Middle != null, "Missing middle color");
        Find<Slider>("InspectorHue").Value = 262;
        wait(180);
        Require(w.Current.Middle != gradient.Middle && w.Current.Color == selected.Color && w.Current.End == selected.End, "Middle HSL");
        shot("atelier-gradient");
        Send(window, Key.F);
        Find<DockPanel>("FocusView");
        var focusEnd = Descendants<Thumb>(Find<DockPanel>("FocusView")).Single(b => AutomationProperties.GetAutomationId(b) == "Gradient-2");
        var angle = w.Current.Angle;
        focusEnd.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, Key.Right)
            { RoutedEvent = Keyboard.KeyDownEvent });
        Require(w.Current.Angle != angle, "Focus gradient keyboard");
        Send(window, Key.Escape);
        click("Deshacer · Ctrl Z");
        click("Deshacer · Ctrl Z");
        Require(w.Current == gradient, "Middle undo");
        PressId("ColorChip-F8B84D");
        Require(w.Current == (gradient with { Middle = "#F8B84D" }), "Swatch must affect only the selected stop");
        click("Deshacer · Ctrl Z");
        Drag("Gradient-2", true, 16, 5);
        Require(w.Current == gradient, "Gradient cancel");
        Drag("Gradient-2", false, 16, 5);
        Require(w.Current.Angle != gradient.Angle, "Gradient rotation");
        click("Deshacer · Ctrl Z");
        Require(w.Current == gradient, "Undo rotation in one step");
        Drag("Gradient-1", false, 4, 25);
        Require(w.Current.Stop != gradient.Stop && Find<TextBlock>("GradientValue").Text.Contains('%'), "Stop movement");
        click("Deshacer · Ctrl Z");
        Require(w.Current == gradient, "Undo stop in one step");
        PressId("ReverseGradient");
        Require(w.Current.Color == gradient.End && w.Current.End == gradient.Color, "Reversed colors");
        click("Deshacer · Ctrl Z");
        PressId("EditGradient");
        click("Deshacer · Ctrl Z");
        Require(w.Current == selected, "Undo inserted stop");
        PressId("Tool-3");
        shot("atelier-models");
        PressId("Model-Vinyl");
        Require(w.Current.Shape == Shape.Vinyl, "Model selection");
        shot("atelier-vinyl");
        PressId("AllShapes");
        Require(Descendants<Button>(Find<ScrollViewer>("InspectorScroll")).Count(b =>
            AutomationProperties.GetAutomationId(b).StartsWith("Shape-", StringComparison.Ordinal)) == Enum.GetValues<Shape>().Length, "All shapes");
        PressId("FeaturedModels");
        click("Deshacer · Ctrl Z");
        Require(w.Current == selected, "Model undo");
        void KeepColors(bool value)
        {
            var toggle = Find<CheckBox>("KeepModelColors");
            toggle.IsChecked = value;
            toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }
        KeepColors(true);
        wait(200);
        PressId("Model-Calendar");
        Require(w.Current.Shape == Shape.Calendar && w.Current.Color == selected.Color && w.Current.End == selected.End, "Keep model colors");
        click("Deshacer · Ctrl Z");
        KeepColors(false);
        PressId("Tool-0");
        PressId("HslStop-2");
        Find<Slider>("InspectorHue").Value = 15;
        wait(150);
        Require(w.Current.Color == selected.Color && w.Current.End != selected.End, "HSL overwrote the wrong gradient stop");
        click("Deshacer · Ctrl Z");
        Require(w.Current == selected, "HSL undo");
        PressId("HslStop-0");
        Send(window, Key.F);
        Find<DockPanel>("FocusView");
        shot("focus");
        Send(window, Key.Escape);
        }
        if (runB)
        {
        if (!runA)
        {
            PrepareStudio();
            artwork = Find<Image>("CanvasArtwork");
            anchor = Origin();
        }
        PressId("Tool-1");
        PressId("Sticker-heart");
        shot("sticker");
        var before = w.Current;

        Drag("Move", true, 12, 14);
        Require(w.Current == before, "Escape did not cancel the gesture");
        Drag("Move", false, -18, 5);
        var p = w.Current.Positions[0];
        Require(p.X == before.Positions[0].X - 18 && p.Y == before.Positions[0].Y + 5, "Movement at 512 px");
        click("Deshacer · Ctrl Z");
        Require(w.Current == before, "Single undo");
        click("Rehacer · Ctrl Y");
        Drag("Rotate", false, 6, 12);
        Require(w.Current.Positions[0].Angle != p.Angle, "Rotation");
        Drag("Resize", false, 10, 10);
        Require(w.Current.Positions[0].Scale > p.Scale, "Scale");
        var resized = w.Current;
        Send(window, Key.F);
        var focusGrip = Descendants<Thumb>(Find<DockPanel>("FocusView")).Single(t => AutomationProperties.GetAutomationId(t) == "Handle-Move");
        focusGrip.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, Key.Left)
            { RoutedEvent = Keyboard.KeyDownEvent });
        Send(window, Key.Escape);
        Require(w.Current.Positions[0].X == resized.Positions[0].X - 1, "Keyboard nudge in focus mode");
        click("Deshacer · Ctrl Z");
        Require(w.Current == resized, "Undo focus gesture");
        PressId("StickerAdd");
        PressId("Sticker-star");
        Require(w.Current.Stickers.Length == 1 && w.Current.Stickers[0].Symbol == "star" && w.Current.Symbol == "heart", "Independent symbol");
        var star = w.Current;
        Drag("Move", false, 9, 3);
        Require(w.Current.Stickers[0].Position.X == star.Stickers[0].Position.X + 9 && w.Current.Positions[0] == star.Positions[0], "Moving second sticker");
        click("Deshacer · Ctrl Z");
        Require(w.Current == star, "Undo additional sticker gesture");
        PressId("StickerLock");
        Require(w.Current.Stickers[0].Locked && !Find<Button>("StickerRemove").IsEnabled && !Find<Button>("Sticker-heart").IsEnabled, "Lock sticker");
        PressId("StickerLock");
        PressId("StickerDown");
        Require(w.Current.Symbol == "star" && w.Current.Stickers[0].Symbol == "heart", "Sticker down");
        PressId("StickerUp");
        Require(w.Current.Symbol == "heart" && w.Current.Stickers[0].Symbol == "star", "Sticker up");
        PressId("StickerAdd");
        PressId("Sticker-music");
        PressId("StickerDown");
        Require(w.Current.Stickers[0].Symbol == "music" && w.Current.Stickers[1].Symbol == "star", "Extra order");
        var beforeInk = w.Current;
        PressId("StickerColor");
        Descendants<TextBox>(window).Single(t => t.IsVisible && t.MaxLength == 7).Text = "#CA304E";
        wait(160);
        click("Usar color");
        Require(w.Current.Stickers[0].Ink.Equals("#CA304E", StringComparison.OrdinalIgnoreCase) && w.Current.Ink == beforeInk.Ink, "Independent sticker ink");
        shot("atelier-stickers");
        var beforeSlider = w.Current;
        var scale = Descendants<Slider>(Find<ScrollViewer>("InspectorScroll")).First(t => t.IsVisible);
        scale.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        scale.Value += 3;
        scale.Value += 8;
        scale.RaiseEvent(new DragCompletedEventArgs(11, 0, false) { RoutedEvent = Thumb.DragCompletedEvent });
        Require(w.Current.Stickers[0].Position.Scale > beforeSlider.Stickers[0].Position.Scale, "Scale slider");
        click("Deshacer · Ctrl Z");
        Require(w.Current == beforeSlider, "One undo per slider drag");
        PressId("StickerRemove");
        Require(w.Current.Stickers.Length == 1, "Remove sticker");
        click("Deshacer · Ctrl Z");
        Require(w.Current.Stickers.Length == 2, "Undo remove");
        VerifyStickerKeys();
        for (int i = 2; i < 6; i++)
        {
            PressId("Tool-" + i);
            shot("tool-" + i);
        }
        PressId("Tool-0");
        PressId("Tool-4");
        PressId("LayerLock-Symbol");
        Require(w.Current.IsPinned(Layer.Symbol), "Layer position pin");
        click("Deshacer · Ctrl Z");
        Require(!w.Current.IsPinned(Layer.Symbol), "Undo pin");
        PressId("Tool-6");
        foreach (int size in new[] { 16, 24, 32, 48, 64, 96, 128 })
            Require(Find<Image>("Raster-" + size).Source is System.Windows.Media.Imaging.BitmapSource bmp &&
                bmp.PixelWidth == size && bmp.PixelHeight == size, "Raster size " + size);
        shot("atelier-sizes");
        var compared = w.Current;
        click("Comparar y ver tamaños");
        var widths = new[] { 128, 48, 24, 16 };
        foreach (var (index, pixels) in widths.Index())
        {
            PressId("ExplorerMode-" + index);
            Require(Find<Image>("ExplorerSample-0").Source is System.Windows.Media.Imaging.BitmapSource bitmap &&
                bitmap.PixelWidth == pixels, "Explorer preview size");
            if (index == 0) shot("atelier-explorer");
        }
        PressId("ExplorerTheme-1");
        shot("atelier-details");
        click("Cerrar");
        Require(w.Current == compared, "Simulation must be read-only");
        PressId("Tool-2");
        PressId("Texture-Brushed");
        Require(w.Current.Texture == Texture.Brushed, "Brushed sample");
        click("Deshacer · Ctrl Z");
        PressId("Tool-0");
        Require(ReferenceEquals(artwork, Find<Image>("CanvasArtwork")) && (Origin() - anchor).Length < 1.5, "Tool switch detached or moved the canvas");
        }
        if (runC)
        {
        if (!runB)
        {
            PrepareStudio();
            AddTwoStickers();
        }
        var edited = w.Current;
        var width = window.Width;
        var height = window.Height;
        window.Width = 980; window.Height = 640;
        wait(260);
        foreach (int tool in new[] { 0, 1, 3 })
        {
            PressId("Tool-" + tool);
            shot("atelier-compact-" + tool);
            var overflow = Find<ScrollViewer>("InspectorScroll").ScrollableHeight;
            Require(overflow < 1, $"Compact Atelier {tool} overflow {overflow}");
        }
        w.Prefs.Language = UiLanguage.English;
        w.Prefs.Theme = 2;
        App.Theme(2, 1);
        window.RefreshAll();
        wait(240);
        shot("atelier-light-en");
        click("Home");
        shot("home-compact-en");
        click("Design studio");
        w.Prefs.Language = UiLanguage.SimplifiedChinese;
        window.RefreshAll();
        wait(240);
        PressId("Tool-0");
        shot("atelier-light-zh");
        w.Prefs.Language = UiLanguage.Spanish;
        w.Prefs.Theme = 1;
        App.Theme(1, 6);
        window.RefreshAll();
        wait(240);
        click("Dock inteligente");
        Find<Border>("ToolStrip");
        PressId("Tool-6");
        Find<Image>("Raster-16");
        click("Dock inteligente");
        PressId("Tool-0");
        window.Width = width; window.Height = height;
        wait(240);
        Layout(2);
        shot("obsidian");
        click("Estudio de diseño");
        shot("obsidian-studio");
        Layout(3);
        shot("orbit");
        click("Estudio de diseño");
        shot("orbit-studio");
        PressId("Tool-1"); PressId("StickerAdd"); PressId("StickerAdd");
        VerifyStickerKeys();
        while (w.Current != edited) click("Deshacer · Ctrl Z");
        click("Ajustes");
        shot("atelier-settings");
        click("Estudio de diseño");
        click("Dock inteligente");
        Find<Border>("ToolStrip");
        PressId("Tool-1");
        window.Width = 980; window.Height = 640;
        wait(240);
        shot("compact");
        Require(Find<ScrollViewer>("InspectorScroll").ScrollableHeight < 1, "Compact sticker controls overflow");
        PressId("Tool-0");
        Require(Find<ScrollViewer>("InspectorScroll").ScrollableHeight < 1, "Compact color controls overflow");
        PressId("Tool-1");
        w.Prefs.Language = UiLanguage.English;
        w.Prefs.Theme = 2;
        App.Theme(2, 1);
        window.RefreshAll();
        wait(250);
        shot("light-en");
        Require(Find<ScrollViewer>("InspectorScroll").ScrollableHeight < 1, "Compact English sticker overflow");
        w.Prefs.Language = UiLanguage.SimplifiedChinese;
        window.RefreshAll();
        wait(250);
        shot("light-zh");
        w.Prefs.Language = UiLanguage.Spanish;
        window.RefreshAll();
        wait(250);
        w.Prefs.SuperDock = true;
        window.RefreshAll();
        wait(180);
        click("Biblioteca");
        click("Estudio de diseño");
        Find<ScrollViewer>("InspectorScroll");
        w.Prefs.SuperDock = false;
        Layout(1);
        Require(w.Current == edited, "Switching layouts lost the design");
        Find<Button>("LayoutMenu");
        Console.WriteLine("Studio interaction checks passed");
        }
    }
}
