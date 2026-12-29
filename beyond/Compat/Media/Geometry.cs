using SkiaSharp;

namespace System.Windows.Media;

public enum FillRule { EvenOdd, Nonzero }
public enum GeometryCombineMode { Union, Intersect, Xor, Exclude }
public enum SweepDirection { Counterclockwise, Clockwise }
public enum ToleranceType { Absolute, Relative }

public abstract class PathSegment : Freezable { }
public sealed class LineSegment(Point point, bool isStroked = true) : PathSegment
{
    public Point Point { get; set; } = point;
    public bool IsStroked { get; set; } = isStroked;
}
public sealed class PolyLineSegment : PathSegment
{
    public PolyLineSegment() { }
    public PolyLineSegment(IEnumerable<Point> points, bool isStroked = true) { Points = [.. points]; IsStroked = isStroked; }
    public List<Point> Points { get; } = [];
    public bool IsStroked { get; set; } = true;
}
public sealed class PathFigure
{
    public PathFigure() { }
    public PathFigure(Point start, IEnumerable<PathSegment> segments, bool closed) { StartPoint = start; Segments = [.. segments]; IsClosed = closed; }
    public Point StartPoint { get; set; }
    public List<PathSegment> Segments { get; } = [];
    public bool IsClosed { get; set; }
}

public abstract class Geometry : Freezable
{
    SKPath? path;
    Avalonia.Media.Geometry? control;
    public Transform? Transform { get; set { Write(); field = value; path = null; control = null; } }
    private protected abstract SKPath Build();
    private protected void Invalidate() { path = null; control = null; }

    internal SKPath Path
    {
        get
        {
            if (path != null) return path;
            var built = Build();
            if (Transform is { } t && !t.Value.IsIdentity) { var moved = new SKPath(); built.Transform(t.Value.Skia, moved); moved.FillType = built.FillType; built = moved; }
            _ = built.Bounds; // Computed once here, so frozen geometries can be drawn from any thread.
            return path = built;
        }
    }
    public Rect Bounds
    {
        get
        {
            if (Path.PointCount == 0) return Rect.Empty;
            var b = Path.TightBounds;
            return new Rect(b.Left, b.Top, b.Width, b.Height);
        }
    }
    public static Geometry Empty { get; } = MakeEmpty();
    static PathGeometry MakeEmpty() { var g = new PathGeometry(); g.Freeze(); return g; }

    public Geometry Clone() => (Geometry)Copy();
    public bool FillContains(Point p) => Path.Contains((float)p.X, (float)p.Y);
    public PathGeometry GetWidenedPathGeometry(Pen pen)
    {
        using var paint = pen.Stroke();
        var outline = new SKPath();
        paint.GetFillPath(Path, outline);
        return new PathGeometry(outline);
    }
    public PathGeometry GetOutlinedPathGeometry(double tolerance = 0.25, ToleranceType type = ToleranceType.Absolute) =>
        new(Path.Simplify() ?? new SKPath(Path));
    public PathGeometry GetFlattenedPathGeometry(double tolerance = 0.25, ToleranceType type = ToleranceType.Absolute)
    {
        double tol = Math.Max(1e-4, type == ToleranceType.Relative ? tolerance * Math.Max(Bounds.Width, Bounds.Height) : tolerance);
        var figures = Flatten(Path, tol);
        var flat = new SKPath { FillType = Path.FillType };
        foreach (var fig in figures)
        {
            flat.MoveTo((float)fig.StartPoint.X, (float)fig.StartPoint.Y);
            foreach (var seg in fig.Segments)
            {
                if (seg is PolyLineSegment poly) foreach (var pt in poly.Points) flat.LineTo((float)pt.X, (float)pt.Y);
                else if (seg is LineSegment line) flat.LineTo((float)line.Point.X, (float)line.Point.Y);
            }
            if (fig.IsClosed) flat.Close();
        }
        return new PathGeometry(flat, figures);
    }
    public static PathGeometry Combine(Geometry a, Geometry b, GeometryCombineMode mode, Transform? transform) => new(Op(a.Path, b.Path, mode)) { Transform = transform };
    public static PathGeometry Combine(Geometry a, Geometry b, GeometryCombineMode mode, Transform? transform, double tolerance, ToleranceType type) => Combine(a, b, mode, transform);

    static List<PathFigure> Flatten(SKPath source, double tol)
    {
        var figures = new List<PathFigure>();
        using var iter = source.CreateRawIterator();
        var pts = new SKPoint[4];
        PathFigure? current = null;
        List<Point>? line = null;
        void Flush()
        {
            if (current != null && line is { Count: > 0 }) { current.Segments.Add(new PolyLineSegment(line)); line = null; }
        }
        void AddPoint(Point p)
        {
            line ??= [];
            line.Add(p);
        }
        void Quad(Point p0, Point p1, Point p2, int depth)
        {
            double mx = (p0.X + p2.X) * 0.5, my = (p0.Y + p2.Y) * 0.5;
            double dx = p1.X - mx, dy = p1.Y - my;
            if (depth >= 12 || dx * dx + dy * dy <= 4 * tol * tol) { AddPoint(p2); return; }
            var a = Mid(p0, p1); var b = Mid(p1, p2); var m = Mid(a, b);
            Quad(p0, a, m, depth + 1);
            Quad(m, b, p2, depth + 1);
        }
        void Cubic(Point p0, Point p1, Point p2, Point p3, int depth)
        {
            double dx = p3.X - p0.X, dy = p3.Y - p0.Y;
            double d2 = Math.Abs((p1.X - p3.X) * dy - (p1.Y - p3.Y) * dx);
            double d3 = Math.Abs((p2.X - p3.X) * dy - (p2.Y - p3.Y) * dx);
            double lenSq = dx * dx + dy * dy;
            double flatEnough = (d2 + d3) * (d2 + d3);
            bool straight = lenSq > 1e-12
                ? flatEnough <= 16 * tol * tol * lenSq
                : Math.Max(DistSq(p0, p1), DistSq(p0, p2)) <= tol * tol;
            if (depth >= 12 || straight) { AddPoint(p3); return; }
            var p01 = Mid(p0, p1); var p12 = Mid(p1, p2); var p23 = Mid(p2, p3);
            var p012 = Mid(p01, p12); var p123 = Mid(p12, p23); var p0123 = Mid(p012, p123);
            Cubic(p0, p01, p012, p0123, depth + 1);
            Cubic(p0123, p123, p23, p3, depth + 1);
        }
        static Point Mid(Point a, Point b) => new((a.X + b.X) * 0.5, (a.Y + b.Y) * 0.5);
        static double DistSq(Point a, Point b) { double dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy; }
        static Point P(SKPoint s) => new(s.X, s.Y);

        SKPathVerb verb;
        while ((verb = iter.Next(pts)) != SKPathVerb.Done)
        {
            switch (verb)
            {
                case SKPathVerb.Move:
                    Flush();
                    current = new PathFigure { StartPoint = P(pts[0]) };
                    figures.Add(current);
                    break;
                case SKPathVerb.Line:
                    if (current != null) AddPoint(P(pts[1]));
                    break;
                case SKPathVerb.Quad:
                    if (current != null) Quad(P(pts[0]), P(pts[1]), P(pts[2]), 0);
                    break;
                case SKPathVerb.Conic:
                    if (current != null)
                    {
                        var quads = SKPath.ConvertConicToQuads(pts[0], pts[1], pts[2], iter.ConicWeight(), 3);
                        for (int i = 0; i + 2 < quads.Length; i += 2) Quad(P(quads[i]), P(quads[i + 1]), P(quads[i + 2]), 0);
                    }
                    break;
                case SKPathVerb.Cubic:
                    if (current != null) Cubic(P(pts[0]), P(pts[1]), P(pts[2]), P(pts[3]), 0);
                    break;
                case SKPathVerb.Close:
                    if (current != null) { Flush(); current.IsClosed = true; current = null; }
                    break;
            }
        }
        Flush();
        return figures;
    }

    internal static SKPath Op(SKPath a, SKPath b, GeometryCombineMode mode)
    {
        var op = mode switch
        {
            GeometryCombineMode.Union => SKPathOp.Union, GeometryCombineMode.Intersect => SKPathOp.Intersect,
            GeometryCombineMode.Xor => SKPathOp.Xor, _ => SKPathOp.Difference
        };
        return a.Op(b, op) ?? new SKPath(a);
    }

    public static Geometry Parse(string text)
    {
        var data = text.AsSpan().Trim();
        var rule = FillRule.EvenOdd;
        if (data.Length > 1 && data[0] == 'F' && data[1] is '0' or '1') { if (data[1] == '1') rule = FillRule.Nonzero; data = data[2..]; }
        var parsed = SKPath.ParseSvgPathData(data.ToString()) ?? throw new FormatException("Vector path");
        parsed.FillType = rule == FillRule.Nonzero ? SKPathFillType.Winding : SKPathFillType.EvenOdd;
        return new PathGeometry(parsed);
    }

    public static implicit operator Avalonia.Media.Geometry?(Geometry? g)
    {
        if (g == null) return null;
        return g.control ??= Avalonia.Media.StreamGeometry.Parse((g.Path.FillType == SKPathFillType.Winding ? "F1 " : "F0 ") + g.Path.ToSvgPathData());
    }
}

public sealed class PathGeometry : Geometry
{
    readonly SKPath source;
    List<PathFigure>? figures;
    public PathGeometry() : this(new SKPath { FillType = SKPathFillType.EvenOdd }) { }
    internal PathGeometry(SKPath path, List<PathFigure>? figures = null) { source = path; this.figures = figures; }
    public List<PathFigure> Figures => figures ??= GetFlattenedPathGeometry(0.25, ToleranceType.Absolute).Figures;
    private protected override SKPath Build() => source;
}
public sealed class RectangleGeometry(Rect rect, double radiusX = 0, double radiusY = 0) : Geometry
{
    public Rect Rect => rect;
    private protected override SKPath Build() { var p = new SKPath(); Rounded(p, rect, radiusX, radiusY); return p; }
    internal static SKRect Sk(Rect r) => new((float)r.X, (float)r.Y, (float)(r.X + r.Width), (float)(r.Y + r.Height));
    internal static void Rounded(SKPath p, Rect rect, double rx, double ry)
    {
        rx = Math.Min(Math.Abs(rx), rect.Width / 2); ry = Math.Min(Math.Abs(ry), rect.Height / 2);
        if (rx <= 0 || ry <= 0) { p.AddRect(Sk(rect)); return; }
        // Same start point and curves as WPF: dashes on an outline depend on both.
        const double k = 1 - .5522847498307935;
        double l = rect.X, t = rect.Y, r = l + rect.Width, b = t + rect.Height;
        void Line(double x, double y) => p.LineTo((float)x, (float)y);
        void Curve(double x1, double y1, double x2, double y2, double x, double y) => p.CubicTo((float)x1, (float)y1, (float)x2, (float)y2, (float)x, (float)y);
        p.MoveTo((float)l, (float)(t + ry));
        Curve(l, t + ry * k, l + rx * k, t, l + rx, t); Line(r - rx, t);
        Curve(r - rx * k, t, r, t + ry * k, r, t + ry); Line(r, b - ry);
        Curve(r, b - ry * k, r - rx * k, b, r - rx, b); Line(l + rx, b);
        Curve(l + rx * k, b, l, b - ry * k, l, b - ry); p.Close();
    }
}
public sealed class EllipseGeometry(Point center, double radiusX, double radiusY) : Geometry
{
    private protected override SKPath Build()
    {
        var p = new SKPath();
        p.AddOval(new SKRect((float)(center.X - radiusX), (float)(center.Y - radiusY), (float)(center.X + radiusX), (float)(center.Y + radiusY)));
        return p;
    }
}
public sealed class LineGeometry(Point from, Point to) : Geometry
{
    private protected override SKPath Build() { var p = new SKPath(); p.MoveTo((float)from.X, (float)from.Y); p.LineTo((float)to.X, (float)to.Y); return p; }
}
public sealed class CombinedGeometry(GeometryCombineMode mode, Geometry first, Geometry second) : Geometry
{
    private protected override SKPath Build() => Op(first.Path, second.Path, mode);
}
public sealed class GeometryGroup : Geometry
{
    public List<Geometry> Children { get; } = [];
    public FillRule FillRule { get; set; }
    private protected override SKPath Build()
    {
        var p = new SKPath { FillType = FillRule == FillRule.Nonzero ? SKPathFillType.Winding : SKPathFillType.EvenOdd };
        foreach (var child in Children) p.AddPath(child.Path);
        return p;
    }
}
public sealed class StreamGeometry : Geometry
{
    SKPath source = new() { FillType = SKPathFillType.EvenOdd };
    public FillRule FillRule { get; set { Write(); field = value; source.FillType = value == FillRule.Nonzero ? SKPathFillType.Winding : SKPathFillType.EvenOdd; Invalidate(); } }
    private protected override SKPath Build() => source;
    public StreamGeometryContext Open() { Write(); source = new SKPath { FillType = source.FillType }; Invalidate(); return new(source); }
}
public sealed class StreamGeometryContext(SKPath path) : IDisposable
{
    bool open;
    void End() { if (open) path.Close(); open = false; }
    static float F(double v) => (float)v;
    public void BeginFigure(Point start, bool isFilled, bool isClosed) { End(); path.MoveTo(F(start.X), F(start.Y)); open = isClosed; }
    public void LineTo(Point p, bool isStroked, bool isSmoothJoin) => path.LineTo(F(p.X), F(p.Y));
    public void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin) { foreach (var p in points) path.LineTo(F(p.X), F(p.Y)); }
    public void QuadraticBezierTo(Point c, Point p, bool isStroked, bool isSmoothJoin) => path.QuadTo(F(c.X), F(c.Y), F(p.X), F(p.Y));
    public void BezierTo(Point a, Point b, Point p, bool isStroked, bool isSmoothJoin) => path.CubicTo(F(a.X), F(a.Y), F(b.X), F(b.Y), F(p.X), F(p.Y));
    public void ArcTo(Point p, Size size, double rotation, bool isLargeArc, SweepDirection sweep, bool isStroked, bool isSmoothJoin) =>
        path.ArcTo(F(size.Width), F(size.Height), F(rotation), isLargeArc ? SKPathArcSize.Large : SKPathArcSize.Small,
            sweep == SweepDirection.Clockwise ? SKPathDirection.Clockwise : SKPathDirection.CounterClockwise, F(p.X), F(p.Y));
    public void Close() => End();
    public void Dispose() => End();
}
