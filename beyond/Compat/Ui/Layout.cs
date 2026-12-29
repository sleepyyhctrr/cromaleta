// Repeated on purpose: MeasureCore and ArrangeCore can only be replaced class by class.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace System.Windows.Controls
{
    /// <summary>WPF's own measure and arrange. Avalonia rounds each side of a margin by itself, which moves a long column by
    /// several pixels on a 125 % or 150 % screen. WPF rounds the two sides together, to even, and then the final position.</summary>
    static class WpfLayout
    {
        internal static double Scale(Layoutable e) => LayoutHelper.GetLayoutScale(e);
        // Halves fall to one side or the other by the last bit of the sum. The operations below keep WPF's order for that reason.
        internal static double Round(double v, double scale) => double.IsFinite(v) ? Math.Round(v * scale) / scale : v;
        static Size Round(Size s, double scale) => new(Round(s.Width, scale), Round(s.Height, scale));

        readonly struct Limits
        {
            internal readonly double MinW, MaxW, MinH, MaxH;
            internal Limits(Layoutable e, double scale)
            {
                double h = Round(e.Height, scale), w = Round(e.Width, scale);
                MaxH = Math.Max(Math.Min(double.IsNaN(h) ? double.PositiveInfinity : h, Round(e.MaxHeight, scale)), Round(e.MinHeight, scale));
                MinH = Math.Max(Math.Min(MaxH, double.IsNaN(h) ? 0 : h), Round(e.MinHeight, scale));
                MaxW = Math.Max(Math.Min(double.IsNaN(w) ? double.PositiveInfinity : w, Round(e.MaxWidth, scale)), Round(e.MinWidth, scale));
                MinW = Math.Max(Math.Min(MaxW, double.IsNaN(w) ? 0 : w), Round(e.MinWidth, scale));
            }
        }
        static (double Width, double Height) Margin(Layoutable e, double scale) =>
            (Round(e.Margin.Left + e.Margin.Right, scale), Round(e.Margin.Top + e.Margin.Bottom, scale));

        internal static Size Measure(Layoutable e, Size available, Func<Size, Size> content)
        {
            if (!e.IsVisible) return default;
            e.ApplyStyling();
            e.ApplyTemplate();
            double scale = Scale(e);
            var margin = Margin(e, scale);
            var limits = new Limits(e, scale);
            double w = Math.Max(limits.MinW, Math.Min(Math.Max(available.Width - margin.Width, 0), limits.MaxW));
            double h = Math.Max(limits.MinH, Math.Min(Math.Max(available.Height - margin.Height, 0), limits.MaxH));
            var desired = content(Round(new Size(w, h), scale));
            desired = Round(new Size(Math.Min(Math.Max(desired.Width, limits.MinW), limits.MaxW), Math.Min(Math.Max(desired.Height, limits.MinH), limits.MaxH)), scale);
            return new(Math.Max(0, Math.Min(desired.Width + margin.Width, available.Width)), Math.Max(0, Math.Min(desired.Height + margin.Height, available.Height)));
        }

        internal static Rect Arrange(Layoutable e, Rect final, Func<Size, Size> content, Rect unchanged)
        {
            if (!e.IsVisible) return unchanged;
            double scale = Scale(e);
            var margin = Margin(e, scale);
            var limits = new Limits(e, scale);
            var client = Round(new Size(Math.Max(0, final.Width - margin.Width), Math.Max(0, final.Height - margin.Height)), scale);
            double w = client.Width, h = client.Height;
            var desired = new Size(Math.Max(0, e.DesiredSize.Width - margin.Width), Math.Max(0, e.DesiredSize.Height - margin.Height));
            if (e.HorizontalAlignment != HorizontalAlignment.Stretch) w = Math.Min(w, desired.Width);
            if (e.VerticalAlignment != VerticalAlignment.Stretch) h = Math.Min(h, desired.Height);
            w = Math.Max(limits.MinW, Math.Min(w, limits.MaxW));
            h = Math.Max(limits.MinH, Math.Min(h, limits.MaxH));
            var size = Round(content(new Size(w, h)), scale);
            // Something wider than its slot starts at the near edge, as Windows does with a stretched element.
            double Offset(double room, double used, int align) => align switch { 0 => 0, 2 => room - used, _ => used > room && align == 3 ? 0 : (room - used) * .5 };
            int across = e.HorizontalAlignment switch { HorizontalAlignment.Left => 0, HorizontalAlignment.Right => 2, HorizontalAlignment.Center => 1, _ => 3 };
            int down = e.VerticalAlignment switch { VerticalAlignment.Top => 0, VerticalAlignment.Bottom => 2, VerticalAlignment.Center => 1, _ => 3 };
            double x = Round(Offset(client.Width, size.Width, across) + (final.X + e.Margin.Left), scale);
            double y = Round(Offset(client.Height, size.Height, down) + (final.Y + e.Margin.Top), scale);
            return new(x, y, size.Width, size.Height);
        }
    }

    public class UniformGrid : Avalonia.Controls.Panel
    {
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        public int Rows { get; set; }
        public int Columns { get; set; }
        public int FirstColumn { get; set; }
        (int Rows, int Columns) Shape()
        {
            int count = Math.Max(1, Children.Count(c => c.IsVisible)), rows = Rows, columns = Columns;
            if (rows == 0) rows = columns > 0 ? (count + FirstColumn + columns - 1) / columns : (int)Math.Ceiling(Math.Sqrt(count));
            if (columns == 0) columns = Rows == 0 ? rows : (count + rows - 1) / rows;
            return (rows, columns);
        }
        protected override Size MeasureOverride(Size available)
        {
            var (rows, columns) = Shape();
            var cell = new Size(available.Width / columns, available.Height / rows);
            double w = 0, h = 0;
            foreach (var child in Children) { child.Measure(cell); w = Math.Max(w, child.DesiredSize.Width); h = Math.Max(h, child.DesiredSize.Height); }
            return new(w * columns, h * rows);
        }
        protected override Size ArrangeOverride(Size final)
        {
            var (rows, columns) = Shape();
            double w = final.Width / columns, h = final.Height / rows, x = w * FirstColumn, y = 0;
            foreach (var child in Children)
            {
                child.Arrange(new Rect(x, y, w, h));
                if (!child.IsVisible) continue;
                x += w;
                if (x >= final.Width - 1) { y += h; x = 0; }
            }
            return final;
        }
    }

    public class Border : Avalonia.Controls.Border
    {
        // In WPF the fill ends where the line begins, also when the line is transparent.
        public Border() => BackgroundSizing = Avalonia.Media.BackgroundSizing.InnerBorderEdge;
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Border);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        // The line is a whole number of pixels on each side. The padding is not rounded at all.
        Thickness Edge()
        {
            double scale = WpfLayout.Scale(this);
            var (b, p) = (BorderThickness, Padding);
            return new(WpfLayout.Round(b.Left, scale) + p.Left, WpfLayout.Round(b.Top, scale) + p.Top, WpfLayout.Round(b.Right, scale) + p.Right, WpfLayout.Round(b.Bottom, scale) + p.Bottom);
        }
        protected override Size MeasureOverride(Size available)
        {
            var edge = Edge();
            if (Child == null) return default(Size).Inflate(edge);
            Child.Measure(available.Deflate(edge));
            return Child.DesiredSize.Inflate(edge);
        }
        protected override Size ArrangeOverride(Size final) { Child?.Arrange(new Rect(final).Deflate(Edge())); return final; }
    }
    public class ContentPresenter : Avalonia.Controls.Presenters.ContentPresenter
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Presenters.ContentPresenter);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        protected override Size ArrangeOverride(Size final) { Child?.Arrange(new Rect(final)); return final; }
        protected override Size MeasureOverride(Size available)
        {
            if (Child == null) return default;
            Child.Measure(available);
            return Child.DesiredSize;
        }
    }
    public class Grid : Avalonia.Controls.Grid
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Grid);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    // Plain sums, in WPF's order. Avalonia rounds the running total, which decides some halves the other way.
    public class StackPanel : Avalonia.Controls.StackPanel
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.StackPanel);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        bool Down => Orientation == Orientation.Vertical;
        protected override Size MeasureOverride(Size available)
        {
            var slot = Down ? available.WithHeight(double.PositiveInfinity) : available.WithWidth(double.PositiveInfinity);
            double w = 0, h = 0;
            foreach (var child in Children)
            {
                child.Measure(slot);
                var d = child.DesiredSize;
                if (Down) { w = Math.Max(w, d.Width); h += d.Height; } else { w += d.Width; h = Math.Max(h, d.Height); }
            }
            return new(w, h);
        }
        protected override Size ArrangeOverride(Size final)
        {
            double at = 0, last = 0;
            foreach (var child in Children)
            {
                at += last;
                last = Down ? child.DesiredSize.Height : child.DesiredSize.Width;
                child.Arrange(Down ? new Rect(0, at, Math.Max(final.Width, child.DesiredSize.Width), last) : new Rect(at, 0, last, Math.Max(final.Height, child.DesiredSize.Height)));
            }
            return final;
        }
    }
    public class DockPanel : Avalonia.Controls.DockPanel
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.DockPanel);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        protected override Size MeasureOverride(Size available)
        {
            double w = 0, h = 0, usedW = 0, usedH = 0;
            foreach (var child in Children)
            {
                child.Measure(new Size(Math.Max(0, available.Width - usedW), Math.Max(0, available.Height - usedH)));
                var d = child.DesiredSize;
                if (GetDock(child) is Dock.Left or Dock.Right) { h = Math.Max(h, usedH + d.Height); usedW += d.Width; }
                else { w = Math.Max(w, usedW + d.Width); usedH += d.Height; }
            }
            return new(Math.Max(w, usedW), Math.Max(h, usedH));
        }
        protected override Size ArrangeOverride(Size final)
        {
            double left = 0, top = 0, right = 0, bottom = 0;
            for (int i = 0; i < Children.Count; i++)
            {
                var child = Children[i];
                var d = child.DesiredSize;
                double x = left, y = top, w = Math.Max(0, final.Width - (left + right)), h = Math.Max(0, final.Height - (top + bottom));
                if (i < Children.Count - (LastChildFill ? 1 : 0))
                    switch (GetDock(child))
                    {
                        case Dock.Left: left += d.Width; w = d.Width; break;
                        case Dock.Right: right += d.Width; x = Math.Max(0, final.Width - right); w = d.Width; break;
                        case Dock.Top: top += d.Height; h = d.Height; break;
                        case Dock.Bottom: bottom += d.Height; y = Math.Max(0, final.Height - bottom); h = d.Height; break;
                    }
                child.Arrange(new Rect(x, y, w, h));
            }
            return final;
        }
    }
    public class WrapPanel : Avalonia.Controls.WrapPanel
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.WrapPanel);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Canvas : Avalonia.Controls.Canvas
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Canvas);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Viewbox : Avalonia.Controls.Viewbox
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Viewbox);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class TextBox : Avalonia.Controls.TextBox
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.TextBox);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Button : Avalonia.Controls.Button
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Button);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class CheckBox : Avalonia.Controls.CheckBox
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.CheckBox);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Slider : Avalonia.Controls.Slider
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Slider);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class ScrollViewer : Avalonia.Controls.ScrollViewer
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.ScrollViewer);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class ListBox : Avalonia.Controls.ListBox
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.ListBox);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class ProgressBar : Avalonia.Controls.ProgressBar
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.ProgressBar);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
}

namespace System.Windows.Shapes
{
    using System.Windows.Controls;
    public class Ellipse : Avalonia.Controls.Shapes.Ellipse
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Shapes.Ellipse);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Path : Avalonia.Controls.Shapes.Path
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Shapes.Path);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Line : Avalonia.Controls.Shapes.Line
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Shapes.Line);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
    public class Rectangle : Avalonia.Controls.Shapes.Rectangle
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Shapes.Rectangle);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
    }
}
