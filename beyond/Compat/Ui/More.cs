using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using System.Windows.Media;

namespace System.Windows
{
    public static class PointExtensions
    {
        extension(Rect rect) { public bool IntersectsWith(Rect other) => rect.Intersects(other); }
        extension(Point p)
        {
            public double Length => Math.Sqrt(p.X * p.X + p.Y * p.Y);
            public double LengthSquared => p.X * p.X + p.Y * p.Y;
        }
        extension(Vector v)
        {
            public double LengthSquared => v.X * v.X + v.Y * v.Y;
            public static double AngleBetween(Vector a, Vector b) => Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y) * 180 / Math.PI;
        }
    }

    public static class ThumbExtensions
    {
        static readonly AttachedProperty<bool> Dragging = AvaloniaProperty.RegisterAttached<Thumb, bool>("Dragging", typeof(ThumbExtensions));
        static bool canceled;
        internal static void Register()
        {
            Thumb.DragStartedEvent.AddClassHandler<Thumb>((t, _) => t.SetValue(Dragging, true));
            Thumb.DragCompletedEvent.AddClassHandler<Thumb>((t, _) => t.SetValue(Dragging, false));
        }
        extension(Thumb thumb)
        {
            public bool IsDragging => thumb.GetValue(Dragging);
            public void CancelDrag()
            {
                canceled = true;
                try { Input.Mouse.Release(thumb); } finally { canceled = false; }
            }
        }
        extension(VectorEventArgs e)
        {
            public bool Canceled => canceled;
            public double HorizontalOffset => e.Vector.X;
            public double VerticalOffset => e.Vector.Y;
        }
    }
    public static class ListExtensions
    {
        extension(ScrollViewer) { public static void SetCanContentScroll(Control target, bool value) { } }
        extension(ListBox list) { public Avalonia.Layout.HorizontalAlignment HorizontalContentAlignment { get => default; set { } } }
        extension(KeyEventArgs e) { public bool IsRepeat => Input.Keyboard.IsRepeat(e.Key); }
    }
}

namespace System.Windows.Controls
{
    public enum VirtualizationMode { Standard, Recycling }
    // ListBox already recycles its rows here.
    public static class VirtualizingPanel
    {
        public static void SetIsVirtualizing(Control target, bool value) { }
        public static void SetVirtualizationMode(Control target, VirtualizationMode mode) { }
    }
}

namespace System.Windows.Automation.Peers
{
    public enum AutomationEvents { LiveRegionChanged }
    public class FrameworkElementAutomationPeer(Control owner)
    {
        // Screen readers follow LiveSetting here: publishing the name again is what triggers the announcement.
        public void RaiseAutomationEvent(AutomationEvents what)
        {
            var name = AutomationProperties.GetName(owner);
            AutomationProperties.SetName(owner, "");
            AutomationProperties.SetName(owner, name ?? "");
        }
    }
    public static class UIElementAutomationPeer { public static object? FromElement(Control element) => new FrameworkElementAutomationPeer(element); }
}

namespace System.Windows.Media
{
    public sealed class GradientStopCollection : List<GradientStop>;
}

namespace System.Windows.Media
{
    /// <summary>Raised once per frame while someone listens.</summary>
    public static class CompositionTarget
    {
        static Avalonia.Threading.DispatcherTimer? timer;
        static EventHandler? handlers;
        public static event EventHandler? Rendering
        {
            add
            {
                handlers += value;
                timer ??= new(TimeSpan.FromMilliseconds(16), Avalonia.Threading.DispatcherPriority.Render, (_, e) => handlers?.Invoke(null, e));
                timer.Start();
            }
            remove { handlers -= value; if (handlers == null) timer?.Stop(); }
        }
    }
}
