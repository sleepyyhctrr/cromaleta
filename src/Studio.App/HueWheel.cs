using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

namespace Studio.App;

// The disc is built once. Moving the cursor repaints only its marker and the lightness tint.
internal sealed class HueWheel : FrameworkElement
{
    static readonly Lazy<BitmapSource> Disc = new(Build);
    public double Hue { get; private set; }
    public double Saturation { get; private set; }
    public double Lightness { get; private set; }
    public event Action? Changed;
    public HueWheel(string label)
    {
        Width = Height = 190;
        Cursor = Cursors.Cross;
        Focusable = true;
        AutomationProperties.SetName(this, label);
        ToolTip = label;
    }

    // Without a peer of its own, a drawn element does not exist for a screen reader, nor does its name.
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    static BitmapSource Build()
    {
        const int n = 384;
        var pixels = new int[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                double dx = (x + .5) / (n / 2) - 1, dy = (y + .5) / (n / 2) - 1;
                Color c = ColorsEx.FromHsl(Angle(dx, dy), Math.Min(1, Math.Sqrt(dx * dx + dy * dy)), .5);
                pixels[y * n + x] = (255 << 24) | c.R << 16 | c.G << 8 | c.B;
            }
        var image = BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, pixels, n * 4);
        image.Freeze();
        return image;
    }
    static double Angle(double dx, double dy) => (Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360;
    public void Set(double h, double s, double l)
    {
        (Hue, Saturation, Lightness) = (h, s, l);
        AutomationProperties.SetHelpText(this, $"H {h:0}°   S {s:P0}   L {l:P0}");
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        double radius = ActualWidth / 2 - 9;
        if (radius <= 0) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawEllipse(new ImageBrush(Disc.Value), null, center, radius, radius);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(Math.Abs(Lightness - .5) * 510),
            Lightness > .5 ? (byte)255 : (byte)0, Lightness > .5 ? (byte)255 : (byte)0,
            Lightness > .5 ? (byte)255 : (byte)0)), null, center, radius, radius);
        double angle = Hue * Math.PI / 180;
        var point = center + new Vector(Math.Cos(angle), Math.Sin(angle)) * (radius * Saturation);
        dc.DrawEllipse(null, new Pen(Brushes.Black, 4), point, 6, 6);
        dc.DrawEllipse(null, new Pen(Brushes.White, 2.5), point, 6, 6);
        if (IsKeyboardFocused) dc.DrawEllipse(null, new Pen((Brush)FindResource("Accent"), 1.5), center, radius + 5, radius + 5);
    }
    protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusedChanged(e); InvalidateVisual();
    }
    void Pick(MouseEventArgs e)
    {
        var p = e.GetPosition(this) - new Point(ActualWidth / 2, ActualHeight / 2);
        Set(Angle(p.X, p.Y), Math.Min(1, p.Length / (ActualWidth / 2 - 9)), Lightness);
        Changed?.Invoke();
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus(); CaptureMouse(); Pick(e); e.Handled = true;
    }
    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Pick(e); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (IsMouseCaptured) ReleaseMouseCapture(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down)) return;
        double delta = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
        double hue = Hue + (e.Key == Key.Left ? -delta : e.Key == Key.Right ? delta : 0);
        double sat = Saturation + (e.Key == Key.Down ? -delta : e.Key == Key.Up ? delta : 0) / 100;
        Set((hue + 360) % 360, Math.Clamp(sat, 0, 1), Lightness);
        Changed?.Invoke(); e.Handled = true;
    }
}
