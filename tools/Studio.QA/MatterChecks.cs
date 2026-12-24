using System.Numerics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Studio.App;
using Studio.Lumen;

internal static partial class Program
{
    static void VerifyMatter(MainWindow window, Workspace w, Action<string> click, Action<int> wait, Action<string> snapshot)
    {
        w.Prefs.WorkspaceLayout = 1;
        w.Prefs.MotionMode = Motion.Mode = 1;
        window.RefreshAll(); wait(300);
        click("Estudio de diseño"); wait(300);

        // A symbol is always a sticker. The badge of earlier versions is only seen where it already was, and can be taken off.
        var had = w.Current; bool Offers(string name) => Descendants<Button>(window).Any(b => b.IsVisible && AutomationProperties.GetName(b) == name);
        click("Capas"); wait(200); if (Offers("Insignia") || Offers("Línea")) throw new Exception("A flat mark is still offered");
        w.Edit(had with { Badge = "music" }); window.RefreshAll(); wait(200); click("Capas"); wait(200); click("Insignia"); wait(150); click("Quitar"); wait(200);
        if (w.Current.Badge != "" || Offers("Insignia")) throw new Exception("The old badge cannot be taken off");
        w.Edit(had); window.RefreshAll(); wait(200);
        click("Material"); wait(500);
        Button Pick(string id) => Descendants<Button>(window).Single(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == "Matter-" + id);
        foreach (var matter in Enum.GetValues<Matter>())
        {
            Pick(matter.ToString()).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(350);
            if (w.Current.Matter != matter) throw new Exception("Matter " + matter);
        }
        Pick("Leather").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(500);
        snapshot("matter-leather");
        var art = Descendants<Image>(window).Single(i => AutomationProperties.GetAutomationId(i) == "CanvasArtwork");
        var exact = Studio.Art.Painter.Png((System.Windows.Media.Imaging.BitmapSource)art.Source);
        var light = window.liveLight ?? throw new Exception("No live light");
        light.Aim(new(.1f, 0)); wait(700);
        int before = light.Frames;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 40; i++) { light.Aim(new(MathF.Sin(i * .2f), MathF.Cos(i * .2f))); wait(25); }
        double fps = (light.Frames - before) / clock.Elapsed.TotalSeconds;
        snapshot("matter-turned");
        Console.WriteLine(FormattableString.Invariant($"Live light {fps:F1} frames/s, worst {light.WorstFrame:F1} ms"));
        if (light.Frames - before < 5) throw new Exception("The piece did not move");
        light.Aim(Vector2.Zero);
        for (int i = 0; i < 40 && !light.Resting; i++) wait(50);
        if (!light.Resting) throw new Exception("The light never rests");
        if (!Studio.Art.Painter.Png((System.Windows.Media.Imaging.BitmapSource)art.Source).SequenceEqual(exact)) throw new Exception("The resting picture must be the exported one");
        w.Prefs.MotionMode = 2; Motion.Mode = 2;
        int still = light.Frames;
        light.Aim(Vector2.One); wait(200);
        if (light.Frames != still) throw new Exception("Reduced motion");
        // Without motion, a deliberate key press still turns the piece, in one step.
        light.Aim(new(.5f, 0), true);
        for (int i = 0; i < 60 && (light.Frames == still || !light.Resting); i++) wait(50);
        if (light.Frames == still || !light.Resting) throw new Exception("Keyboard turn with reduced motion");
        light.Aim(Vector2.Zero, true); wait(700);
        if (!Studio.Art.Painter.Png((System.Windows.Media.Imaging.BitmapSource)art.Source).SequenceEqual(exact)) throw new Exception("Return from the keyboard");
        // A design that cannot be drawn is reported once and never retried.
        var broken = w.Current with { Shape = Studio.Art.Shape.Custom, Outline = "not a path" };
        int errors = 0;
        var trial = new LiveLight(new Grid(), new Image(), () => broken, () => 512, _ => errors++);
        trial.Aim(new(.4f, 0), true); wait(400); trial.Aim(new(.6f, 0), true); wait(300);
        if (errors != 1 || !trial.Resting) throw new Exception($"Failed frames: {errors} errors, resting {trial.Resting}");
        Pick("Classic").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(300);
        if (w.Current.Matter != null) throw new Exception("Back to classic");
        Console.WriteLine("OK · nine matters, live light, exact rest, reduced motion, classic");
    }
}
