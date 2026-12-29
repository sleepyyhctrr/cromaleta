using SkiaSharp;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

public sealed class DrawingContext : IDisposable
{
    readonly SKCanvas canvas;
    readonly Action? closed;
    readonly SKSamplingOptions sampling;
    readonly Stack<int> saves = new();
    internal DrawingContext(SKCanvas canvas, Action? closed = null, bool highQuality = false)
    {
        this.canvas = canvas;
        this.closed = closed;
        sampling = highQuality ? HighQuality : Linear;
    }
    // WPF scales with plain bilinear sampling unless an element asks for more.
    static readonly SKSamplingOptions Linear = new(SKFilterMode.Linear, SKMipmapMode.None);
    static readonly SKSamplingOptions HighQuality = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public void PushTransform(Transform t) { saves.Push(canvas.Save()); canvas.Concat(t.Value.Skia); }
    public void PushClip(Geometry g) { saves.Push(canvas.Save()); canvas.ClipPath(g.Path, SKClipOperation.Intersect, true); }
    public void PushOpacity(double opacity)
    {
        using var paint = new SKPaint { Color = SKColors.Black.WithAlpha((byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255)) };
        saves.Push(canvas.SaveLayer(paint));
    }
    public void Pop() => canvas.RestoreToCount(saves.Pop());

    void Draw(SKPath path, Brush? brush, Pen? pen)
    {
        if (brush != null)
        {
            using var paint = new SKPaint { IsAntialias = true };
            if (brush.Apply(paint, brush is SolidColorBrush ? default : path.TightBounds)) canvas.DrawPath(path, paint);
            paint.Shader?.Dispose();
        }
        if (pen is { Brush: { } ink, Thickness: > 0 })
        {
            // Fill the outline. Skia draws strokes under one pixel as hairlines, which moves small glyphs.
            using var stroke = pen.Stroke();
            using var outline = new SKPath();
            if (!stroke.GetFillPath(path, outline, canvas.TotalMatrix)) return;
            using var paint = new SKPaint { IsAntialias = true };
            // A gradient on a pen spans the stroke, not the shape under it.
            if (ink.Apply(paint, ink is SolidColorBrush ? default : outline.TightBounds)) canvas.DrawPath(outline, paint);
            paint.Shader?.Dispose();
        }
    }
    public void DrawGeometry(Brush? brush, Pen? pen, Geometry geometry) => Draw(geometry.Path, brush, pen);
    public void DrawRectangle(Brush? brush, Pen? pen, Rect rect) => DrawRoundedRectangle(brush, pen, rect, 0, 0);
    public void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rect, double radiusX, double radiusY)
    {
        using var path = new SKPath();
        RectangleGeometry.Rounded(path, rect, radiusX, radiusY);
        Draw(path, brush, pen);
    }
    public void DrawEllipse(Brush? brush, Pen? pen, Point center, double radiusX, double radiusY)
    {
        using var path = new SKPath();
        path.AddOval(new SKRect((float)(center.X - radiusX), (float)(center.Y - radiusY), (float)(center.X + radiusX), (float)(center.Y + radiusY)));
        Draw(path, brush, pen);
    }
    public void DrawLine(Pen pen, Point from, Point to)
    {
        using var path = new SKPath();
        path.MoveTo((float)from.X, (float)from.Y); path.LineTo((float)to.X, (float)to.Y);
        Draw(path, null, pen);
    }
    public void DrawImage(BitmapSource? image, Rect rect)
    {
        if (image == null) return;
        canvas.DrawImage(image.Pixels, SKRect.Create(image.PixelWidth, image.PixelHeight), RectangleGeometry.Sk(rect), sampling);
    }
    public void DrawDrawing(DrawingGroup drawing) { if (drawing.Picture is { } picture) canvas.DrawPicture(picture); }
    public void DrawText(FormattedText text, Point origin) => text.Draw(canvas, origin);
    public void Close() => Dispose();
    public void Dispose() { while (saves.Count > 0) Pop(); closed?.Invoke(); }
}

public abstract class Drawing : Freezable
{
    internal SKPicture? Picture { get; private protected set; }
    public virtual Rect Bounds => Rect.Empty;
}
public class DrawingGroup : Drawing
{
    public IReadOnlyList<Drawing> Children { get; } = [];
    public DrawingContext Open() => Open(false);
    internal DrawingContext Open(bool highQuality)
    {
        var recorder = new SKPictureRecorder();
        var canvas = recorder.BeginRecording(new SKRect(-16384, -16384, 16384, 16384));
        return new(canvas, () => { Picture = recorder.EndRecording(); recorder.Dispose(); }, highQuality);
    }
}
public sealed class DrawingVisual
{
    bool highQuality;
    internal DrawingGroup Drawing { get; } = new();
    public DrawingContext RenderOpen() => Drawing.Open(highQuality);
    // Allows RenderOptions.SetBitmapScalingMode(visual, ...) from Compat/Ui/Windows.cs without making every DrawingVisual an Avalonia.Visual.
    public static implicit operator Avalonia.Visual(DrawingVisual visual) { visual.highQuality = true; return new Avalonia.Visual(); }
}
