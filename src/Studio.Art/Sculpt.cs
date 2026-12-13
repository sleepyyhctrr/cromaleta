using System.Windows;
using System.Windows.Media;
using System.IO;

namespace Studio.Art;

public enum ToolMode { Cut, Add, Raise, Etch }
public enum StampShape { Circle, Square, Star, Heart, Bolt, Hexagon }
public sealed record Stamp(bool Rear, ToolMode Mode, StampShape Shape, double X, double Y, double Size, double Rotation = 0);
public sealed record Face(double Tilt = 0, double[]? Corners = null, bool Bevel = false)
{
    internal void Validate()
    {
        if (Math.Abs(Tilt) > 12 || Corners is not null && (Corners.Length != 4 || Corners.Any(r => r < 0 || r > 36)))
            throw new InvalidDataException("Face geometry");
    }
}

internal static class Sculpt
{
    static Geometry Contour(Face f, double y, double tab, bool rear)
    {
        double left = rear ? 13 : 8, right = 256 - left, bottom = rear ? 220 : 226;
        double topRight = rear ? 56 : y;
        var r = f.Corners!;
        var g = new StreamGeometry();
        using var c = g.Open();
        void Line(double x, double yy) => c.LineTo(new Point(x, yy), true, true);
        void Corner(double x, double yy, double endX, double endY)
        {
            if (f.Bevel) Line(endX, endY);
            else c.QuadraticBezierTo(new Point(x, yy), new Point(endX, endY), true, true);
        }
        c.BeginFigure(new Point(left + r[0], y), true, true);
        if (rear)
        {
            double pos = Math.Max(54, 86 + tab);
            Line(pos, y);
            Corner(pos + 9, y, pos + 17, y + 8); Line(pos + 34, topRight);
        }
        Line(right - r[1], topRight);
        Corner(right, topRight, right, topRight + r[1]);
        Line(right, bottom - r[2]);
        Corner(right, bottom, right - r[2], bottom);
        Line(left + r[3], bottom);
        Corner(left, bottom, left, bottom - r[3]);
        Line(left, y + r[0]);
        Corner(left, y, left + r[0], y);
        return g;
    }
    private static readonly Geometry Hexagon = CreateHexagon();
    private static Geometry CreateHexagon() { var g = Geometry.Parse("M12 1 L22 6 V18 L12 23 2 18 V6Z"); g.Freeze(); return g; }
    static Geometry Stencil(Stamp stamp)
    {
        Geometry g = stamp.Shape switch
        {
            StampShape.Circle => new EllipseGeometry(new Point(12, 12), 11, 11),
            StampShape.Square => new RectangleGeometry(new Rect(1, 1, 22, 22), 2, 2),
            StampShape.Hexagon => Hexagon.Clone(),
            _ => Painter.GlyphGeometry(stamp.Shape.ToString().ToLowerInvariant()).Clone()
        };
        var m = Matrix.Identity;
        m.Translate(-12, -12); m.Scale(stamp.Size / 24, stamp.Size / 24);
        m.Rotate(stamp.Rotation); m.Translate(stamp.X, stamp.Y);
        g.Transform = new MatrixTransform(m);
        return g;
    }

    internal static Geometry Compose(Design design, bool rear, Geometry original)
    {
        var face = rear ? design.Rear : design.Front;
        if (face.Corners != null && (rear || design.Shape != Shape.Custom))
            original = Contour(face, rear ? 32 : 79 + design.Flap, design.Tab, rear);
        if (face.Tilt != 0)
        {
            original = original.Clone();
            original.Transform = new SkewTransform(0, face.Tilt, 128, 128);
        }
        foreach (var layer in design.Stamps.Where(s => s.Rear == rear && s.Mode is ToolMode.Cut or ToolMode.Add))
        {
            original = new CombinedGeometry(layer.Mode == ToolMode.Cut ? GeometryCombineMode.Exclude : GeometryCombineMode.Union,
                original, Stencil(layer));
        }
        return original;
    }

    internal static void Relief(DrawingContext dc, Design design, bool rear, Geometry face)
    {
        if (design.Stamps.Length == 0) return;
        dc.PushClip(face);
        foreach (var s in design.Stamps.Where(s => s.Rear == rear && s.Mode is ToolMode.Raise or ToolMode.Etch))
        {
            var glyph = Stencil(s);
            var light = Color.FromArgb(177, 255, 255, 255);
            var dark = Color.FromArgb(108, 20, 16, 34);
            bool raised = s.Mode == ToolMode.Raise;
            var edge = new LinearGradientBrush(raised ? light : dark, raised ? dark : light, 90);
            dc.DrawGeometry(new SolidColorBrush(raised ? light : dark) { Opacity = .29 },
                new Pen(edge, Math.Max(1, design.Edge * .73)) { LineJoin = PenLineJoin.Round }, glyph);
        }
        dc.Pop();
    }
}
