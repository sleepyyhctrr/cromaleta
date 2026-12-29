using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.App;

internal static partial class Shots
{
    [STAThread]
    static int Main(string[] args)
    {
        var app = new App { Hosted = true };
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        if (args[0] == "metrics") { Metrics(args[1]); return 0; }
        Tour(args[0], args.Length > 1 ? args[1] : "", args.Length > 2 ? Enum.Parse<UiLanguage>(args[2], true) : UiLanguage.Spanish);
        return 0;
    }
    static void Press(System.Windows.Controls.Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    static double Baseline(System.Windows.Controls.TextBlock t) => t.BaselineOffset;
    static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start(); Dispatcher.PushFrame(frame);
    }
    static void Open(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual; window.Left = -6000; window.Top = 0;
        window.ShowInTaskbar = false; window.ShowActivated = false; window.Show(); Pump(400);
    }
    static void Save(Window window, string file)
    {
        Pump(150);
        var root = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)Math.Round(root.ActualWidth * 1.5), (int)Math.Round(root.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
        bitmap.Render(root);
        File.WriteAllBytes(file, Studio.Art.Painter.Png(bitmap));
    }
    static (double, double, double, double, string, double) Place(object node, FrameworkElement root)
    {
        if (node is not FrameworkElement e) return default;
        var p = e == root ? new Point() : e.TransformToAncestor(root).Transform(new Point());
        return (p.X, p.Y, e.ActualWidth, e.ActualHeight, FormattableString.Invariant($"{e.Margin.Left},{e.Margin.Top},{e.Margin.Right},{e.Margin.Bottom}"), e.DesiredSize.Height);
    }
    static IEnumerable<object> Children(object node)
    {
        var v = (DependencyObject)node;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(v); i++) yield return VisualTreeHelper.GetChild(v, i);
    }
}
