using Avalonia;
using SkiaSharp;

namespace System.Windows.Media;

public enum BrushMappingMode { Absolute, RelativeToBoundingBox }

// One brush for icons and controls: Skia paints it here, and Avalonia reads it as an immutable brush.
public abstract class Brush : Freezable, Avalonia.Media.IImmutableBrush
{
    double opacity = 1;
    public double Opacity { get => opacity; set { Write(); opacity = value; } }
    public Transform? Transform { get; set { Write(); field = value; } }
    public Transform? RelativeTransform { get; set { Write(); field = value; } }
    public Brush Clone() => (Brush)CloneCore();
    protected virtual object CloneCore() => Copy();
    Avalonia.Media.ITransform? Avalonia.Media.IBrush.Transform => Transform == null ? null : new Avalonia.Media.Immutable.ImmutableTransform(Transform.Value);
    Avalonia.Media.ITransform? Avalonia.Media.IBrush.RelativeTransform => RelativeTransform == null ? null : new Avalonia.Media.Immutable.ImmutableTransform(RelativeTransform.Value);
    RelativePoint Avalonia.Media.IBrush.TransformOrigin => RelativePoint.TopLeft;

    /// <summary>Configures the paint. False when there is nothing to draw.</summary>
    internal abstract bool Apply(SKPaint paint, SKRect bounds);
    internal static SKColor Sk(Color c) => new(c.R, c.G, c.B, c.A);
    internal byte Alpha => (byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255);
}

public sealed class SolidColorBrush : Brush, Avalonia.Media.IImmutableSolidColorBrush
{
    public SolidColorBrush() { }
    public SolidColorBrush(Color color) => Color = color;
    public Color Color { get; set { Write(); field = value; } }
    internal override bool Apply(SKPaint paint, SKRect bounds)
    {
        paint.Shader = null;
        paint.Color = Sk(Color).WithAlpha((byte)Math.Round(Color.A * Math.Clamp(Opacity, 0, 1)));
        return paint.Color.Alpha != 0;
    }
}

public sealed record GradientStop(Color Color, double Offset) : Avalonia.Media.IGradientStop;

public abstract class GradientBrush : Brush, Avalonia.Media.IGradientBrush
{
    public List<GradientStop> GradientStops { get; private protected set; } = [];
    public BrushMappingMode MappingMode { get; set { Write(); field = value; } } = BrushMappingMode.RelativeToBoundingBox;
    IReadOnlyList<Avalonia.Media.IGradientStop> Avalonia.Media.IGradientBrush.GradientStops => Ordered();
    Avalonia.Media.GradientSpreadMethod Avalonia.Media.IGradientBrush.SpreadMethod => Avalonia.Media.GradientSpreadMethod.Pad;
    protected override object CloneCore() { var copy = (GradientBrush)Copy(); copy.GradientStops = [.. GradientStops]; return copy; }
    protected RelativeUnit Unit => MappingMode == BrushMappingMode.Absolute ? RelativeUnit.Absolute : RelativeUnit.Relative;

    GradientStop[]? ordered;
    GradientStop[] Ordered()
    {
        if (IsFrozen && ordered != null) return ordered;
        var stops = GradientStops.OrderBy(s => s.Offset).ToArray();
        return IsFrozen ? ordered = stops : stops;
    }

    internal override bool Apply(SKPaint paint, SKRect bounds)
    {
        var stops = Ordered();
        if (stops.Length == 0 || Opacity <= 0) return false;
        var box = SKMatrix.Identity;
        if (MappingMode == BrushMappingMode.RelativeToBoundingBox)
            box = new SKMatrix(Math.Max(bounds.Width, 1e-3f), 0, bounds.Left, 0, Math.Max(bounds.Height, 1e-3f), bounds.Top, 0, 0, 1);
        var local = SKMatrix.Identity;
        if (RelativeTransform is { } relative && box.TryInvert(out var unbox)) local = box.PreConcat(relative.Value.Skia).PreConcat(unbox);
        if (Transform is { } absolute) local = local.PostConcat(absolute.Value.Skia);
        var colors = new SKColor[stops.Length];
        var offsets = new float[stops.Length];
        for (int i = 0; i < stops.Length; i++) { colors[i] = Sk(stops[i].Color); offsets[i] = (float)stops[i].Offset; }
        paint.Color = SKColors.Black.WithAlpha(Alpha);
        paint.Shader = Shader(colors, offsets, box, local);
        return true;
    }
    internal abstract SKShader Shader(SKColor[] colors, float[] offsets, SKMatrix box, SKMatrix local);
}

public sealed class LinearGradientBrush : GradientBrush, Avalonia.Media.ILinearGradientBrush
{
    public LinearGradientBrush() { }
    public LinearGradientBrush(Color start, Color end, double angle)
    {
        GradientStops = [new(start, 0), new(end, 1)];
        var (sin, cos) = Math.SinCos(angle * Math.PI / 180);
        EndPoint = new Point(cos, sin);
    }
    public LinearGradientBrush(GradientStopCollection stops, double angle) : this(default, default, angle) => GradientStops = [.. stops];
    public LinearGradientBrush(Color start, Color end, Point from, Point to)
    {
        GradientStops = [new(start, 0), new(end, 1)];
        StartPoint = from; EndPoint = to;
    }
    public Point StartPoint { get; set { Write(); field = value; } }
    public Point EndPoint { get; set { Write(); field = value; } } = new(1, 1);
    RelativePoint Avalonia.Media.ILinearGradientBrush.StartPoint => new(StartPoint, Unit);
    RelativePoint Avalonia.Media.ILinearGradientBrush.EndPoint => new(EndPoint, Unit);
    internal override SKShader Shader(SKColor[] colors, float[] offsets, SKMatrix box, SKMatrix local) =>
        // WPF places both ends in the box first, so the bands stay perpendicular in a wide shape.
        SKShader.CreateLinearGradient(box.MapPoint((float)StartPoint.X, (float)StartPoint.Y), box.MapPoint((float)EndPoint.X, (float)EndPoint.Y), colors, offsets, SKShaderTileMode.Clamp, local);
}

public sealed class RadialGradientBrush : GradientBrush, Avalonia.Media.IRadialGradientBrush
{
    public RadialGradientBrush() { }
    public RadialGradientBrush(IEnumerable<GradientStop> stops) => GradientStops = [.. stops];
    public RadialGradientBrush(Color start, Color end) => GradientStops = [new(start, 0), new(end, 1)];
    public Point Center { get; set { Write(); field = value; } } = new(.5, .5);
    public Point GradientOrigin { get; set { Write(); field = value; } } = new(.5, .5);
    public double RadiusX { get; set { Write(); field = value; } } = .5;
    public double RadiusY { get; set { Write(); field = value; } } = .5;
    RelativePoint Avalonia.Media.IRadialGradientBrush.Center => new(Center, Unit);
    RelativePoint Avalonia.Media.IRadialGradientBrush.GradientOrigin => new(GradientOrigin, Unit);
    RelativeScalar Avalonia.Media.IRadialGradientBrush.RadiusX => new(RadiusX, Unit);
    RelativeScalar Avalonia.Media.IRadialGradientBrush.RadiusY => new(RadiusY, Unit);
    internal override SKShader Shader(SKColor[] colors, float[] offsets, SKMatrix box, SKMatrix local)
    {
        // A unit circle stretched to the ellipse keeps both radii independent.
        local = local.PreConcat(box).PreConcat(new SKMatrix((float)RadiusX, 0, (float)Center.X, 0, (float)RadiusY, (float)Center.Y, 0, 0, 1));
        var focus = new SKPoint((float)((GradientOrigin.X - Center.X) / RadiusX), (float)((GradientOrigin.Y - Center.Y) / RadiusY));
        return focus == SKPoint.Empty
            ? SKShader.CreateRadialGradient(focus, 1, colors, offsets, SKShaderTileMode.Clamp, local)
            : SKShader.CreateTwoPointConicalGradient(focus, 0, SKPoint.Empty, 1, colors, offsets, SKShaderTileMode.Clamp, local);
    }
}

public static class Brushes
{
    static SolidColorBrush Make(Color color) { var b = new SolidColorBrush(color); b.Freeze(); return b; }
    public static SolidColorBrush Transparent { get; } = Make(Colors.Transparent);
    public static SolidColorBrush White { get; } = Make(Colors.White);
    public static SolidColorBrush Black { get; } = Make(Colors.Black);
    public static SolidColorBrush DimGray { get; } = Make(Colors.DimGray);
    public static SolidColorBrush Gray { get; } = Make(Colors.Gray);
}

public sealed class DashStyle(IEnumerable<double> dashes, double offset) : Freezable
{
    public IReadOnlyList<double> Dashes { get; } = [.. dashes];
    public double Offset { get; } = offset;
}

public sealed class Pen : Freezable
{
    public Pen(Brush? brush, double thickness) { Brush = brush; Thickness = thickness; }
    public Brush? Brush { get; }
    public double Thickness { get; }
    public PenLineCap StartLineCap { get; set { Write(); field = value; } }
    public PenLineCap EndLineCap { get; set { Write(); field = value; } }
    public PenLineCap DashCap { get; set { Write(); field = value; } } = PenLineCap.Square;
    public PenLineJoin LineJoin { get; set { Write(); field = value; } } = PenLineJoin.Miter;
    public double MiterLimit { get; set { Write(); field = value; } } = 10;
    public DashStyle? DashStyle { get; set { Write(); field = value; } }

    internal SKPaint Stroke()
    {
        var cap = DashStyle == null ? StartLineCap : DashCap;
        var paint = new SKPaint
        {
            IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = (float)Thickness, StrokeMiter = (float)MiterLimit,
            StrokeCap = cap switch { PenLineCap.Round => SKStrokeCap.Round, PenLineCap.Square => SKStrokeCap.Square, _ => SKStrokeCap.Butt },
            StrokeJoin = LineJoin switch { PenLineJoin.Round => SKStrokeJoin.Round, PenLineJoin.Bevel => SKStrokeJoin.Bevel, _ => SKStrokeJoin.Miter }
        };
        if (DashStyle is { Dashes.Count: > 0 } dash)
        {
            var lengths = dash.Dashes.Select(d => (float)(d * Thickness)).ToArray();
            if (lengths.Length % 2 == 1) lengths = [.. lengths, .. lengths];
            using var effect = SKPathEffect.CreateDash(lengths, (float)(dash.Offset * Thickness));
            paint.PathEffect = effect;
        }
        return paint;
    }
}
