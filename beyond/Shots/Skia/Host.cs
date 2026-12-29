using Avalonia;
using Avalonia.Headless;
using System.Windows.Media;
using Studio.App;

internal static partial class Shots
{
    [STAThread]
    static int Main(string[] args)
    {
        AppBuilder.Configure<App>().UseSkia().UseHarfBuzz().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithCromaletaFonts().SetupWithoutStarting();
        PixelText.Scale = Density;
        if (args[0] == "metrics") { Metrics(args[1]); return 0; }
        Tour(args[0], args.Length > 1 ? args[1] : "", args.Length > 2 ? Enum.Parse<UiLanguage>(args[2], true) : UiLanguage.Spanish);
        return 0;
    }
    static void Press(Button button) => button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
    static double Density => 1.5;
    static double Baseline(TextBlock t) => t.TextLayout.Baseline;
    static void Pump(int ms)
    {
        var dispatcher = Dispatcher.UIThread;
        var frame = new Avalonia.Threading.DispatcherFrame();
        _ = Task.Delay(ms).ContinueWith(_ => dispatcher.Post(() => frame.Continue = false), TaskScheduler.Default);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        dispatcher.PushFrame(frame);
    }
    static void Open(System.Windows.Window window) { window.SetRenderScaling(Density); window.Show(); Pump(200); }
    static void Save(System.Windows.Window window, string file)
    {
        Pump(90);
        using var frame = window.CaptureRenderedFrame();
        frame!.Save(file);
    }
    static (double, double, double, double, string, double) Place(object node, FrameworkElement root)
    {
        if (node is not FrameworkElement e) return default;
        var p = e == root ? default : Avalonia.VisualExtensions.TranslatePoint(e, default, root) ?? default;
        return (p.X, p.Y, e.Bounds.Width, e.Bounds.Height, FormattableString.Invariant($"{e.Margin.Left},{e.Margin.Top},{e.Margin.Right},{e.Margin.Bottom}"), e.DesiredSize.Height);
    }
    static IEnumerable<object> Children(object node) => Avalonia.VisualTree.VisualExtensions.GetVisualChildren((Visual)node);
}
