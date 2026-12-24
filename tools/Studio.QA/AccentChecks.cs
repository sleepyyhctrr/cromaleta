using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.App;
using Studio.Art;

internal static partial class Program
{
    static Color Solid(Brush? brush) => brush is SolidColorBrush solid
        ? solid.Color : throw new InvalidOperationException("Expected a solid UI color");

    static void CheckSliderColors(MainWindow window)
    {
        var accent = Solid(App.BrushFor("Accent"));
        var sliders = Descendants<Slider>(window).Where(s => s.IsVisible &&
            !AutomationProperties.GetAutomationId(s).StartsWith("Inspector", StringComparison.Ordinal)).ToArray();
        if (sliders.Length < 4) throw new InvalidOperationException("Missing studio sliders");
        foreach (var slider in sliders)
        {
            var track = Descendants<Track>(slider).Single();
            var thumb = Descendants<System.Windows.Shapes.Ellipse>(track.Thumb).Single();
            if (Solid(thumb.Fill) != accent || Solid(slider.Foreground) != accent ||
                !Descendants<Border>(track.DecreaseRepeatButton).Any(b => Solid(b.Background) == accent))
                throw new InvalidOperationException("Wrong slider color: " + AutomationProperties.GetName(slider));
        }
    }

    static void CheckStudioAccent(MainWindow window, Workspace vm, Action<int> wait)
    {
        void Check()
        {
            CheckSliderColors(window);
            var lights = Descendants<Border>(window).Where(b => b.IsVisible &&
                AutomationProperties.GetAutomationId(b) == "PreviewLight").ToArray();
            if (lights.Length != 1) throw new InvalidOperationException("Missing studio preview");
            foreach (var light in lights)
            {
                if (!vm.Prefs.LiveChroma && light.Background == null) continue;
                if (!vm.Prefs.LiveChroma || light.Background is not RadialGradientBrush glow ||
                    ColorsEx.Hex(glow.GradientStops[0].Color) != vm.Current.Color)
                    throw new InvalidOperationException("Preview illumination out of sync");
            }
        }
        Check();
        var next = vm.Current.Color == "#D23998" ? "#17AB92" : "#D23998";
        vm.Edit(vm.Current with { Color = next });
        wait(100);
        Check();
    }

    static void VerifyAccent(MainWindow window, Workspace vm, string temp, Action<string> click,
        Action<int> wait, Func<Button, string> label, Action<string> snapshot)
    {
        static void Require(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException(description);
        }

        static T ById<T>(DependencyObject root, string id) where T : FrameworkElement =>
            Descendants<T>(root).Single(e => e.IsVisible && AutomationProperties.GetAutomationId(e) == id);

        void Press(Button b)
        {
            Require(b.IsVisible && b.IsEnabled, "Inaccessible " + label(b));
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(65);
        }
        Button NamedButton(string name) => Descendants<Button>(window).First(b => b.IsVisible && label(b) == name);
        void Toggle(string id)
        {
            var check = ById<CheckBox>(window, id);
            var peer = new System.Windows.Automation.Peers.CheckBoxAutomationPeer(check);
            ((System.Windows.Automation.Provider.IToggleProvider)peer).Toggle();
            wait(100);
        }
        void CheckPrimary(Window view, string action)
        {
            var button = Descendants<Button>(view).Last(b => b.IsVisible && label(b) == action);
            var expected = Solid(App.BrushFor("Accent"));
            Require(Solid(button.Background) == expected &&
                Solid(button.Foreground) == Solid(App.BrushFor("CtaFg")), "Wrong primary color: " + action);
        }
        void Popup(Window view, string action)
        {
            view.WindowStartupLocation = WindowStartupLocation.Manual;
            view.Left = -3800; view.Top = 30; view.Topmost = false;
            view.ShowInTaskbar = view.ShowActivated = false;
            view.Show();
            try { wait(130); CheckPrimary(view, action); }
            finally { view.Close(); }
        }
        void Fits()
        {
            var scroll = ById<ScrollViewer>(window, "InspectorScroll");
            Require(scroll.ScrollableHeight < 1, $"Inspector overflow {scroll.ScrollableHeight} at {window.ActualHeight}");
        }

        click("Estudio de diseño");
        click("Capas");
        click("Ajustes");
        var original = vm.Current;
        for (int theme = 0; theme <= 5; theme++)
        {
            Press(ById<Button>(window, "Theme-" + theme));
            for (int accent = 0; accent < Appearance.Accents.Count; accent++)
            {
                Press(ById<Button>(window, "Accent-" + accent));
                var expected = ColorsEx.Parse(Appearance.Accents[accent].Hex(App.Dark));
                var saved = new Workspace(vm.Engine.History).Prefs;
                Require(saved.Theme == theme && saved.Accent == accent && App.CurrentTheme == theme &&
                    App.CurrentAccent == accent && Solid(App.BrushFor("Accent")) == expected, "Theme was not applied or persisted");
                var checkedBoxes = Descendants<CheckBox>(window).Where(c => c.IsChecked == true && c.IsVisible).ToArray();
                Require(checkedBoxes.Length > 0 && checkedBoxes.All(c =>
                    c.Template.FindName("box", c) is Border mark && Solid(mark.Background) == expected),
                    "Stale checkbox accent");
                Press(NamedButton("Estudio de diseño"));
                CheckSliderColors(window);
                CheckPrimary(window, "Aplicar a carpeta");
                if (theme == 1 && accent == 4) snapshot("accent-coral");
                Press(NamedButton("Ajustes"));
                Require(vm.Current == original && !vm.CanUndo, "Changing the UI modified the artwork");
            }
        }
        click("AMOLED");
        snapshot("accent-settings");
        click("Biblioteca");
        CheckPrimary(window, "Estudio de diseño");
        click("Aurora");
        var tile = NamedButton("Aurora");
        Require(Solid(tile.Background) == Solid(App.BrushFor("Tint")), "Thumbnail selection accent");
        snapshot("accent-library");
        click("Estudio de diseño");
        snapshot("accent-studio");
        CheckStudioAccent(window, vm, wait);
        Popup(new QuickWindow(vm, temp, null, false), "Aplicar");
        Popup(new NewFolderWindow(vm, temp, null, null, false), "Crear carpeta");

        // Change just the chrome from the real title-bar popup, with an edit in progress.
        var edited = vm.Current;
        Press(ById<Button>(window, "QuickAppearance"));
        var popup = PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Select(s => s.RootVisual).Where(v => v != null && v != window)
            .SelectMany(v => Descendants<Button>(v!)).Single(b => AutomationProperties.GetAutomationId(b) == "Accent-1");
        Press(popup);
        Require(App.CurrentAccent == 1 && vm.Current == edited, "Quick accent lost current design");
        CheckStudioAccent(window, vm, wait);
        click("Ajustes"); click("Rojo"); Toggle("LiveChroma");
        Require(!new Workspace(vm.Engine.History).Prefs.LiveChroma, "Preview setting not persisted");
        click("Estudio de diseño");
        CheckStudioAccent(window, vm, wait);
        click("Ajustes"); Toggle("LiveChroma"); Toggle("SuperDock"); click("Biblioteca");
        CheckPrimary(window, "Elegir carpeta para aplicar");
        click("Ajustes"); Toggle("SuperDock"); click("Biblioteca");
        click("Fotos"); click("Aurora");
        click("Estudio de diseño"); click("Color");
        Slider Channel(string key) => ById<Slider>(window, "Inspector" + key);
        var hsl = ColorsEx.Hsl(ColorsEx.Parse(vm.Current.Color));
        Require(Math.Abs(Channel("Hue").Value - hsl.H) < .01 &&
            Math.Abs(Channel("Saturation").Value - 100 * hsl.S) < .01 &&
            Math.Abs(Channel("Lightness").Value - 100 * hsl.L) < .01, "Stale HSL after gallery selection");
        var gradient = vm.Current with { Middle = "#7C994F" };
        vm.Edit(gradient);
        Channel("Hue").Value = 146;
        Require(vm.Current.Color != gradient.Color && vm.Current.Middle == gradient.Middle && vm.Current.End == gradient.End,
            "HSL editing damaged another stop");
        click("Deshacer · Ctrl Z");
        Require(vm.Current == gradient && Math.Abs(Channel("Hue").Value - hsl.H) < .01, "HSL undo out of sync");
        click("Rehacer · Ctrl Y");
        Require(Math.Abs(Channel("Hue").Value - 146) < 1, "HSL redo out of sync");
        click("Biblioteca");
        click("Fotos");
        click("Estudio de diseño");
        click("Sticker");
        var cutout = vm.Current with { Effect = Embellish.Cutout };
        vm.Edit(cutout);
        Press(ById<Button>(window, "Sticker-heart"));
        Require(vm.Current.Symbol == "heart" && vm.Current.Effect == Embellish.Ink &&
            vm.Current.Positions[0] is { Visible: true, Scale: < .5, X: > 0, Y: > 0 }, "Hidden or obscuring sticker");
        click("Deshacer · Ctrl Z");
        Require(vm.Current == cutout, "Sticker undo must also recover the cutout");
        click("Rehacer · Ctrl Y");
        Press(ById<Button>(window, "StickerPosition-4"));
        Require(vm.Current.Positions[0] is { X: < 0, Y: < 0, Visible: true } &&
            vm.Current.GlyphStyle == GlyphStyle.Sticker, "Top left sticker");
        snapshot("accent-sticker");
        Press(ById<Button>(window, "StickerPosition-0"));
        Require(!vm.Current.Positions[0].Visible, "Remove sticker");
        window.Width = 980; window.Height = 640; wait(170);
        Fits(); click("Color"); Fits();
        snapshot("accent-compact");
        foreach (var h in new[] { 716, 812, 862 }) { window.Height = h; wait(130); Fits(); }
        window.Width = 1340;
        click("Ajustes"); click("Claro"); click("English"); click("Design studio");
        click("Layers");
        CheckStudioAccent(window, vm, wait);
        CheckPrimary(window, "Apply to folder");
        snapshot("accent-light");
        click("Settings"); click("Monochrome");
        Popup(new QuickWindow(vm, temp, null, false), "Apply");
        Popup(new NewFolderWindow(vm, temp, null, null, false), "Create folder");
        click("Settings"); click("Forest"); click("Emerald"); click("简体中文");
        Require(label(ById<Button>(window, "Accent-6")) == "红色", "Accent translation");
        click("设计工作室"); click("贴纸"); Fits(); snapshot("accent-zh");
        Console.WriteLine($"OK · {Appearance.Accents.Count * 6} persisted theme combinations, previews, HSL, popups, stickers and compact inspector");
    }
}
