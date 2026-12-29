using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;
using System.Globalization;
using System.Xml.Linq;

namespace System.Windows.Media;

/// <summary>Replays a recorded drawing on Avalonia's own Skia canvas, at any scale.</summary>
sealed class SkiaDrawing(DrawingGroup drawing, Rect bounds, Rect source, Rect target) : ICustomDrawOperation
{
    public Rect Bounds => bounds;
    public bool HitTest(Point p) => bounds.Contains(p);
    public IntersectionResult HitTest(Avalonia.Media.Geometry geometry) => geometry.Bounds.Intersects(bounds) ? IntersectionResult.Intersects : IntersectionResult.Empty;
    public void Dispose() { }
    public bool Equals(ICustomDrawOperation? other) => ReferenceEquals(this, other);
    public void Render(ImmediateDrawingContext context)
    {
        if (drawing.Picture is not { } picture || context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } feature) return;
        using var lease = feature.Lease();
        var canvas = lease.SkCanvas;
        int save = canvas.Save();
        canvas.Translate((float)target.X, (float)target.Y);
        if (source.Width > 0 && source.Height > 0) canvas.Scale((float)(target.Width / source.Width), (float)(target.Height / source.Height));
        canvas.Translate((float)-source.X, (float)-source.Y);
        canvas.DrawPicture(picture);
        canvas.RestoreToCount(save);
    }
}

public sealed class DrawingImage(DrawingGroup drawing, double width, double height) : ImageSource
{
    public override double Width => width;
    public override double Height => height;
    private protected override void Render(Avalonia.Media.DrawingContext context, Rect source, Rect target) =>
        context.Custom(new SkiaDrawing(drawing, target, source, target));

    // Reads the small DrawingImage vocabulary of BrandCompact.xaml, so both systems share one logo file.
    public static DrawingImage Load(Stream xaml)
    {
        static double N(string? s) => double.Parse(s ?? "0", CultureInfo.InvariantCulture);
        static Point P(string? s) { var v = s!.Split(','); return new(N(v[0]), N(v[1])); }
        static Color C(string? s) => Avalonia.Media.Color.Parse(s!);
        static Brush? Paint(XElement? holder, string? literal)
        {
            if (literal != null) return new SolidColorBrush(C(literal));
            if (holder?.Elements().First() is not { } g) return null;
            var brush = new LinearGradientBrush { StartPoint = P(g.Attribute("StartPoint")?.Value), EndPoint = P(g.Attribute("EndPoint")?.Value) };
            foreach (var stop in g.Elements()) brush.GradientStops.Add(new(C(stop.Attribute("Color")?.Value), N(stop.Attribute("Offset")?.Value)));
            return brush;
        }
        var group = new DrawingGroup();
        Rect total = Rect.Empty;
        using (var dc = group.Open())
            foreach (var item in XDocument.Load(xaml).Descendants().Where(e => e.Name.LocalName == "GeometryDrawing"))
            {
                XElement? Part(string name) => item.Elements().FirstOrDefault(e => e.Name.LocalName == "GeometryDrawing." + name);
                Geometry shape = item.Attribute("Geometry") is { } path ? Geometry.Parse(path.Value)
                    : Part("Geometry")!.Elements().First() is var e ? new EllipseGeometry(P(e.Attribute("Center")?.Value), N(e.Attribute("RadiusX")?.Value), N(e.Attribute("RadiusY")?.Value)) : null!;
                var pen = Part("Pen")?.Elements().First() is { } ink ? new Pen(new SolidColorBrush(C(ink.Attribute("Brush")?.Value)), N(ink.Attribute("Thickness")?.Value)) : null;
                dc.DrawGeometry(Paint(Part("Brush"), item.Attribute("Brush")?.Value), pen, shape);
                total = total.IsEmpty ? shape.Bounds : total.Union(shape.Bounds);
            }
        return new(group, total.Right, total.Bottom);
    }
}

public sealed class GeometryDrawing(Brush? brush, Pen? pen, Geometry geometry) : Drawing
{
    internal void Draw(DrawingContext dc) => dc.DrawGeometry(brush, pen, geometry);
}

/// <summary>A repeated tile. Rasterized once at four times its size, so it stays sharp on dense screens.</summary>
public sealed class DrawingBrush(GeometryDrawing drawing) : Brush, IImageBrush
{
    const int Density = 4;
    public TileMode TileMode { get; set; }
    public Stretch Stretch { get; set; } = Stretch.Fill;
    public BrushMappingMode ViewportUnits { get; set; } = BrushMappingMode.RelativeToBoundingBox;
    public BrushMappingMode ViewboxUnits { get; set; } = BrushMappingMode.RelativeToBoundingBox;
    public Rect Viewport { get; set; } = new(0, 0, 1, 1);
    public Rect Viewbox { get; set; } = new(0, 0, 1, 1);
    Avalonia.Media.Imaging.Bitmap? tile;
    IImageBrushSource? IImageBrush.Source
    {
        get
        {
            if (tile != null) return tile;
            var info = new SKImageInfo((int)(Viewbox.Width * Density), (int)(Viewbox.Height * Density), SKColorType.Bgra8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info);
            surface.Canvas.Clear();
            surface.Canvas.Scale(Density);
            surface.Canvas.Translate((float)-Viewbox.X, (float)-Viewbox.Y);
            drawing.Draw(new DrawingContext(surface.Canvas));
            using var map = surface.PeekPixels();
            return tile = new(Avalonia.Platform.PixelFormat.Bgra8888, AlphaFormat.Premul, map.GetPixels(), new PixelSize(info.Width, info.Height), new Vector(96, 96), map.RowBytes);
        }
    }
    AlignmentX ITileBrush.AlignmentX => AlignmentX.Left;
    AlignmentY ITileBrush.AlignmentY => AlignmentY.Top;
    RelativeRect ITileBrush.DestinationRect => new(Viewport, ViewportUnits == BrushMappingMode.Absolute ? RelativeUnit.Absolute : RelativeUnit.Relative);
    RelativeRect ITileBrush.SourceRect => RelativeRect.Fill;
    internal override bool Apply(SKPaint paint, SKRect bounds) => throw new NotSupportedException();
}

public sealed class ImageBrush(Imaging.BitmapSource image) : Brush, IImageBrush
{
    public Stretch Stretch { get; set; } = Stretch.Fill;
    IImageBrushSource? IImageBrush.Source => image.ControlBitmap();
    TileMode ITileBrush.TileMode => TileMode.None;
    AlignmentX ITileBrush.AlignmentX => AlignmentX.Center;
    AlignmentY ITileBrush.AlignmentY => AlignmentY.Center;
    RelativeRect ITileBrush.SourceRect => RelativeRect.Fill;
    RelativeRect ITileBrush.DestinationRect => new(Viewport, ViewportUnits == BrushMappingMode.Absolute ? RelativeUnit.Absolute : RelativeUnit.Relative);
    public BrushMappingMode ViewportUnits { get; set; } = BrushMappingMode.RelativeToBoundingBox;
    public Rect Viewport { get; set; } = new(0, 0, 1, 1);
    internal override bool Apply(SKPaint paint, SKRect bounds)
    {
        var pixels = image.Pixels;
        var dest = ViewportUnits == BrushMappingMode.Absolute
            ? new SKRect((float)Viewport.X, (float)Viewport.Y, (float)(Viewport.X + Viewport.Width), (float)(Viewport.Y + Viewport.Height))
            : new SKRect(bounds.Left + (float)Viewport.X * bounds.Width, bounds.Top + (float)Viewport.Y * bounds.Height,
                bounds.Left + (float)(Viewport.X + Viewport.Width) * bounds.Width, bounds.Top + (float)(Viewport.Y + Viewport.Height) * bounds.Height);
        paint.Color = SKColors.Black.WithAlpha(Alpha);
        paint.Shader = pixels.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None),
            new SKMatrix(dest.Width / pixels.Width, 0, dest.Left, 0, dest.Height / pixels.Height, dest.Top, 0, 0, 1));
        return true;
    }
}
