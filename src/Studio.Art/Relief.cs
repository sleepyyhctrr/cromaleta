using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Lumen;

namespace Studio.Art;

/// <summary>Builds the folder of a design as solid pieces for Lumen: back panel, contents, front panel and hardware.
/// Symbols, stickers, text and pictures go on top, painted exactly as on any other folder.</summary>
public static class Relief
{
    /// <summary>A picture that replaces the folder has no panels to be made of anything.</summary>
    public static bool Handles(Design d) => d.Matter != null && !(d.FullImage && d.Image != null);

    public static BitmapSource Draw(Design d, int size) => Picture(Build(d, size).Render(Rest(d), (float)d.Shadow), size, d);

    /// <summary>The pose that is exported.</summary>
    public static Pose Rest(Design d) => d.Lamp is { } lamp ? At(lamp) : Pose.Default;
    public static Pose At(Lamp lamp) => new(Vector3.Normalize(new((float)lamp.X, (float)lamp.Y, .6f)));

    public static BitmapSource Picture(byte[] bgra, int size)
    {
        var straight = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, bgra, size * 4);
        var result = new FormatConvertedBitmap(straight, PixelFormats.Pbgra32, null, 0);
        result.Freeze();
        return result;
    }

    /// <summary>The lit folder with everything that is stuck on it.</summary>
    public static BitmapSource Picture(byte[] bgra, int size, Design d)
    {
        var folder = Picture(bgra, size);
        return SafeImage.Rasterize(dc =>
        {
            if (d.Opacity < 1) dc.PushOpacity(d.Opacity);
            dc.DrawImage(folder, new Rect(0, 0, size, size));
            dc.PushTransform(new ScaleTransform(size / 256d, size / 256d));
            Painter.Decorate(dc, d, size);
            dc.Pop();
            if (d.Opacity < 1) dc.Pop();
        }, size);
    }

    /// <param name="cancel">Leaves between pieces, when nobody waits for the result any more.</param>
    public static Stage Build(Design d, int size, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(d.Matter);
        var matter = d.Matter.Value;
        var (rawBack, rawFront) = Painter.Panels(d);
        Geometry back = Sculpt.Compose(d, true, rawBack), front = Painter.Punch(d, Sculpt.Compose(d, false, rawFront));
        Color a = ColorsEx.Parse(d.Color), b = d.Fill == Fill.Solid ? a : ColorsEx.Parse(d.End);
        Color dark = ColorsEx.Mix(b, Colors.Black, .34), light = ColorsEx.Mix(a, Colors.White, .48);
        bool v2 = TactileV2.IsV2(d.Shape), tactile = TactileModels.IsTactile(d.Shape) && !v2, craft = d.Shape >= Shape.Vault && !tactile && !v2;
        Vector3 top = Linear(a), bottom = Linear(b);
        float depth = matter == Matter.Glass ? .92f : .66f;
        var pieces = new List<Piece>
        {
            new(Trace(back, Painter.Widened(d)), matter == Matter.Glass ? Matter.Satin : matter, top * depth, bottom * depth, -15, 4, 5) { Angle = (float)d.Angle }
        };
        int detail = Math.Clamp(size * 3, 320, 640);
        // The four generic folders are drawn a little larger than their geometry. The marks on them are not.
        bool widened = Painter.Widened(d);
        Action<DrawingContext> Fitted(Action<DrawingContext> draw) => widened ? dc => { dc.PushTransform(Painter.Expand); draw(dc); dc.Pop(); } : draw;
        void Sheet(Matter of, float z, float bevel, float thickness, Action<DrawingContext> draw)
        {
            cancel.ThrowIfCancellationRequested();
            if (Rasterize(detail, draw) is not { } sheet) return;
            pieces.Add(new(null, of, Vector3.One, Vector3.One, z, bevel, thickness) { Sheet = sheet });
        }
        Sheet(Matter.Paper, -9, 1.4f, 1.5f, Fitted(dc =>
        {
            if (v2) TactileV2.DrawBackDetails(dc, d, a, b, dark, light, size);
            else if (tactile) TactileModels.DrawBackDetails(dc, d, a, b, dark, light);
            else if (craft) CraftModels.DrawBackDetails(dc, d, a, b, dark, light);
            else if (d.Paper && d.Shape <= Shape.Custom) dc.DrawRoundedRectangle(Painter.Solid(Color.FromRgb(250, 249, 245)), null, new Rect(26, 62, 204, 126), 9, 9);
        }));
        // Origami draws its fold as a straight white line, which no rock would have.
        var inlay = matter == Matter.Magma && d.Shape == Shape.Origami ? null : Rasterize(detail, Fitted(dc =>
        {
            dc.PushClip(front);
            Painter.Cover(dc, d, front);
            if (v2) TactileV2.DrawFrontInterior(dc, d, a, b, dark, light, size);
            else if (tactile) TactileModels.DrawFrontInterior(dc, d, a, b, dark, light, size);
            else if (craft) CraftModels.DrawFrontInterior(dc, d, a, b, dark, light, size);
            Sculpt.Relief(dc, d, false, front);
            dc.Pop();
        }));
        pieces.Add(new(Trace(front, widened), matter, top, bottom, 0, 7, 9) { Angle = (float)d.Angle, Inlay = inlay });
        Sheet(Matter.Satin, 2, 2.6f, 4, Fitted(dc =>
        {
            if (v2) TactileV2.DrawFrontOverlay(dc, d, a, b, dark, light, size);
            else if (tactile) TactileModels.DrawFrontOverlay(dc, d, a, b, dark, light, size);
            else if (craft) CraftModels.DrawFrontOverlay(dc, d, a, b, dark, light, size);
        }));
        return new(pieces, size, cancel);
    }

    private static Vector3 Linear(Color c) => Stage.Linear(c.R, c.G, c.B);

    private static Outline Trace(Geometry geometry, bool widened)
    {
        if (widened) geometry = Geometry.Combine(geometry, Geometry.Empty, GeometryCombineMode.Union, Painter.Expand, .01, ToleranceType.Absolute);
        // A custom outline may hold thousands of curves. Trade precision for a bounded cost.
        for (double tolerance = .05; ; tolerance *= 3)
        {
            var contours = Trace(geometry, tolerance);
            if (contours.Sum(c => c.Length) <= 4000) return new(contours);
            if (tolerance < 4) continue;
            // Thousands of slivers remain where the line crosses itself. Only the largest can be seen.
            int points = 0;
            return new([.. contours.OrderByDescending(Extent).TakeWhile(c => (points += c.Length) <= 4000)]);
        }
    }

    private static float Extent(Vector2[] contour)
    {
        Vector2 low = contour[0], high = contour[0];
        foreach (var p in contour) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
        return (high.X - low.X) * (high.Y - low.Y);
    }

    private static List<Vector2[]> Trace(Geometry geometry, double tolerance)
    {
        var flat = geometry.GetOutlinedPathGeometry(tolerance, ToleranceType.Absolute).GetFlattenedPathGeometry(tolerance, ToleranceType.Absolute);
        var contours = new List<Vector2[]>();
        foreach (var figure in flat.Figures)
        {
            var points = new List<Vector2> { new((float)figure.StartPoint.X, (float)figure.StartPoint.Y) };
            foreach (var segment in figure.Segments)
                if (segment is PolyLineSegment many) points.AddRange(many.Points.Select(p => new Vector2((float)p.X, (float)p.Y)));
                else if (segment is LineSegment one) points.Add(new((float)one.Point.X, (float)one.Point.Y));
            if (points.Count > 2) contours.Add([.. points]);
        }
        return contours;
    }

    /// <summary>Null when nothing was drawn, so that an empty layer costs nothing.</summary>
    private static Sheet? Rasterize(int pixels, Action<DrawingContext> draw)
    {
        double scale = (pixels - 1) / Sheet.Extent;
        var bitmap = SafeImage.Rasterize(dc =>
        {
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, Sheet.Margin * scale + .5, Sheet.Margin * scale + .5));
            draw(dc);
            dc.Pop();
        }, pixels);
        var data = new byte[pixels * pixels * 4];
        bitmap.CopyPixels(data, pixels * 4, 0);
        int peak = 0;
        for (int i = 3; i < data.Length; i += 4) peak = Math.Max(peak, data[i]);
        if (peak == 0) return null;
        // A picture that is translucent everywhere still has a shape.
        return new(data, pixels) { Edge = peak >= 160 ? 128 : Math.Max(1, peak / 2) };
    }
}
