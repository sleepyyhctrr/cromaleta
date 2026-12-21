using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    int selectedStop;
    int ActiveStop => !InStudio || D.Fill == Fill.Solid || selectedStop == 1 && D.Middle == null ? 0 : selectedStop;
    string StopColor(int stop) => stop switch { 1 => D.Middle ?? D.Color, 2 => D.End, _ => D.Color };
    Design SetStop(int stop, string hex) => stop switch
    {
        1 => D with { Middle = hex },
        2 => D with { End = hex },
        _ => D with { Color = hex }
    };

    // The ramp represents the ordered colors, independently of the direction on the folder.
    FrameworkElement StudioStops(out Action refresh)
    {
        selectedStop = ActiveStop;
        int[] stops = D.Fill == Fill.Solid ? [0] : D.Middle == null ? [0, 2] : [0, 1, 2];
        var band = new Border { CornerRadius = new CornerRadius(10), Height = InspectorDensity switch { 0 => 34, 1 => 54, _ => 78 } };
        // Keep hex labels evenly spaced, but project the middle marker onto the actual ramp.
        bool movable = InAtelier && stops.Length == 3;
        Panel markers = movable ? new Grid() : new UniformGrid { Rows = 1 };
        Button? middle = null;
        void AlignMiddle()
        {
            if (middle == null || band.ActualWidth < 150) return;
            double offset = 25 + D.Stop * (band.ActualWidth - 50);
            middle.Margin = new Thickness(Math.Clamp(offset, 70, band.ActualWidth - 70) - middle.Width / 2, 0, 0, 0);
        }
        if (movable) band.SizeChanged += (_, _) => AlignMiddle();
        var links = new UniformGrid { Rows = 1 };
        var updates = new List<Action>();
        void Sync()
        {
            if (D.Fill == Fill.Solid) band.Background = C(D.Color);
            else
            {
                var gradient = new LinearGradientBrush { EndPoint = new Point(1, 0) };
                foreach (var stop in stops)
                    gradient.GradientStops.Add(new GradientStop(ColorsEx.Parse(StopColor(stop)), stop == 1 ? D.Stop : stop / 2d));
                gradient.Freeze();
                band.Background = gradient;
            }
            foreach (var change in updates) change();
            AlignMiddle();
        }
        foreach (int i in stops)
        {
            var align = stops.Length == 1 || i == 1 ? HorizontalAlignment.Center :
                i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            var centerDot = new Border { CornerRadius = new CornerRadius(8), BorderBrush = Brushes.White,
                Width = 16, Height = 16, BorderThickness = new Thickness(2) };
            var ring = Box(centerDot, "Field", 2, false, 14);
            ring.Width = ring.Height = 20;
            var marker = B(ring, () => { selectedStop = i; Sync(); syncHsl?.Invoke(); });
            marker.Padding = M(14, 4, 14, 4);
            marker.HorizontalContentAlignment = align;
            marker.VerticalContentAlignment = VerticalAlignment.Center;
            AutomationProperties.SetAutomationId(marker, "HslStop-" + i);
            if (movable)
            {
                marker.Width = 48;
                marker.Padding = new Thickness(0);
                marker.HorizontalContentAlignment = HorizontalAlignment.Center;
                marker.HorizontalAlignment = i == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                if (i == 1) middle = marker;
            }
            markers.Children.Add(marker);
            var label = T("", 12.5, "Text", true);
            var edit = B(label, () =>
            {
                selectedStop = i;
                Sync();
                syncHsl?.Invoke();
                ColorPicker(StopColor(i), hex => Edit(SetStop(i, hex)), hex => SetStop(i, hex));
            });
            edit.Padding = M(3, 5, 3, 5);
            edit.HorizontalContentAlignment = align;
            AutomationProperties.SetAutomationId(edit, "EditStop-" + i);
            links.Children.Add(edit);
            updates.Add(() =>
            {
                bool on = i == ActiveStop;
                var hex = StopColor(i);
                label.Text = hex;
                label.Foreground = C(on ? "Accent" : "Muted");
                centerDot.Background = C(hex);
                centerDot.BorderThickness = new Thickness(on ? 4 : 2);
                ring.Background = on ? Brushes.Black : Brushes.DimGray;
                marker.ToolTip = "HSL   " + hex;
                AutomationProperties.SetName(marker, "HSL " + hex);
                AutomationProperties.SetName(edit, hex);
            });
        }
        band.Child = markers;
        refresh = Sync;
        Sync();
        return Stack(band, links);
    }
}
