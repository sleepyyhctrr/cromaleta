using System.Windows;
using System.Windows.Media;

namespace Studio.Art;

/// <summary>Framing modes for placing a user photograph on a folder icon.</summary>
public enum PhotoFrameMode { Fill, Fit, PopOut }

/// <summary>Computed destination rectangle on the 256×256 canvas plus a <see cref="Design"/>-compatible <see cref="Placement"/>.</summary>
public readonly record struct PhotoLayout(Rect Rect, Placement Placement);

/// <summary>Framing math (Fill, Fit, gap-free pan/zoom, PopOut) and sober two-color folder tinting for photographs.</summary>
public static class PhotoFrame
{
    public const double CanvasSize = 256.0;
    public const double DefaultOriginX = 128.0;
    public const double DefaultOriginY = 151.0;
    public const double DefaultImageBox = 126.0;

    /// <summary>Covers the entire <paramref name="bounds"/> without leaving empty gaps.
    /// <paramref name="focusX"/> and <paramref name="focusY"/> are normalized in [0..1].
    /// Pan is clamped so the image always covers <paramref name="bounds"/>.</summary>
    public static PhotoLayout Fill(
        Rect bounds,
        int imageWidth,
        int imageHeight,
        double focusX = 0.5,
        double focusY = 0.5,
        double zoom = 1.0,
        double panX = 0.0,
        double panY = 0.0)
    {
        ValidateArgs(bounds, imageWidth, imageHeight);
        zoom = Math.Clamp(zoom, 1.0, 3.0);
        focusX = Math.Clamp(focusX, 0.0, 1.0);
        focusY = Math.Clamp(focusY, 0.0, 1.0);

        double baseScale = Math.Max(bounds.Width / imageWidth, bounds.Height / imageHeight);
        double scale = baseScale * zoom;
        double w = imageWidth * scale;
        double h = imageHeight * scale;

        // Place focus point of image at center of bounds, plus optional pan offset.
        double x = bounds.X + bounds.Width / 2.0 - focusX * w + panX;
        double y = bounds.Y + bounds.Height / 2.0 - focusY * h + panY;

        // Clamp strictly so the image covers every edge of bounds with zero gaps.
        double minX = bounds.Right - w;
        double maxX = bounds.Left;
        double minY = bounds.Bottom - h;
        double maxY = bounds.Top;
        x = Math.Clamp(x, minX, maxX);
        y = Math.Clamp(y, minY, maxY);

        var rect = new Rect(x, y, w, h);
        return new PhotoLayout(rect, ToPlacement(rect, bounds));
    }

    /// <summary>Fits the entire image inside <paramref name="bounds"/>, centered with optional pan and zoom.</summary>
    public static PhotoLayout Fit(
        Rect bounds,
        int imageWidth,
        int imageHeight,
        double zoom = 1.0,
        double panX = 0.0,
        double panY = 0.0)
    {
        ValidateArgs(bounds, imageWidth, imageHeight);
        zoom = Math.Clamp(zoom, 0.1, 3.0);

        double baseScale = Math.Min(bounds.Width / imageWidth, bounds.Height / imageHeight);
        double scale = baseScale * zoom;
        double w = imageWidth * scale;
        double h = imageHeight * scale;

        double x = bounds.X + (bounds.Width - w) / 2.0 + panX;
        double y = bounds.Y + (bounds.Height - h) / 2.0 + panY;

        var rect = new Rect(x, y, w, h);
        return new PhotoLayout(rect, ToPlacement(rect, bounds));
    }

    /// <summary>Zooms around a canvas point while keeping <see cref="PhotoFrameMode.Fill"/> gap-free.</summary>
    public static PhotoLayout ZoomAt(
        PhotoLayout current,
        Rect bounds,
        int imageWidth,
        int imageHeight,
        PhotoFrameMode mode,
        Point anchor,
        double newZoom)
    {
        ValidateArgs(bounds, imageWidth, imageHeight);
        if (current.Rect.Width <= 0 || current.Rect.Height <= 0)
            return mode == PhotoFrameMode.Fit ? Fit(bounds, imageWidth, imageHeight, newZoom) : Fill(bounds, imageWidth, imageHeight, zoom: newZoom);

        double fx = Math.Clamp((anchor.X - current.Rect.X) / current.Rect.Width, 0.0, 1.0);
        double fy = Math.Clamp((anchor.Y - current.Rect.Y) / current.Rect.Height, 0.0, 1.0);

        if (mode == PhotoFrameMode.Fit)
        {
            double baseScale = Math.Min(bounds.Width / imageWidth, bounds.Height / imageHeight);
            double zoom = Math.Clamp(newZoom, 0.1, 3.0);
            double w = imageWidth * baseScale * zoom;
            double h = imageHeight * baseScale * zoom;
            double x = anchor.X - fx * w;
            double y = anchor.Y - fy * h;
            var rect = new Rect(x, y, w, h);
            return new PhotoLayout(rect, ToPlacement(rect, bounds));
        }

        double panX = anchor.X - (bounds.X + bounds.Width / 2.0);
        double panY = anchor.Y - (bounds.Y + bounds.Height / 2.0);
        return Fill(bounds, imageWidth, imageHeight, fx, fy, newZoom, panX, panY);
    }

    /// <summary>Rests the cut-out subject on the bottom edge of the front panel and rises above its top edge,
    /// guaranteed to stay inside the 256×256 canvas.</summary>
    public static PhotoLayout PopOut(
        Rect frontBounds,
        int imageWidth,
        int imageHeight,
        double canvasSize = CanvasSize,
        double margin = 6.0,
        double overflowRatio = 0.30)
    {
        ValidateArgs(frontBounds, imageWidth, imageHeight);
        double bottom = Math.Min(frontBounds.Bottom, canvasSize - margin);
        double availableHeight = Math.Max(1.0, bottom - margin);
        double targetHeight = Math.Min(frontBounds.Height * (1.0 + Math.Clamp(overflowRatio, 0.05, 0.75)), availableHeight);
        double maxWidth = Math.Max(1.0, Math.Min(frontBounds.Width * 0.86, canvasSize - 2 * margin));

        double scale = Math.Min(targetHeight / imageHeight, maxWidth / imageWidth);
        double w = imageWidth * scale;
        double h = imageHeight * scale;

        double x = frontBounds.X + (frontBounds.Width - w) / 2.0;
        x = Math.Clamp(x, margin, canvasSize - margin - w);
        double y = bottom - h;
        y = Math.Clamp(y, margin, canvasSize - margin - h);

        var rect = new Rect(x, y, w, h);
        return new PhotoLayout(rect, ToPlacement(rect, new Rect(DefaultOriginX - DefaultImageBox / 2, DefaultOriginY - DefaultImageBox / 2, DefaultImageBox, DefaultImageBox)));
    }

    /// <summary>Picks two sober, non-neon folder gradient colors (<c>Color</c>, <c>End</c>) that complement
    /// and contrast cleanly against the photograph.</summary>
    public static (string Color, string End) Tint(byte[] png)
    {
        var palette = SafeImage.Palette(png);
        if (palette.Length == 0)
            return ("#4F5D75", "#2D3142");

        var primary = ColorsEx.Parse(palette[0]);
        var (h, s, l) = ColorsEx.Hsl(primary);

        // Sober, refined saturation cap — never neon.
        double soberS = Math.Clamp(s * 0.62, 0.14, 0.44);

        // Choose folder lightness opposite to the photo's average lightness so the subject pops.
        double targetL = l > 0.56
            ? Math.Clamp(0.28 + (1.0 - l) * 0.18, 0.22, 0.40) // Dark refined backdrop for bright photos
            : Math.Clamp(0.68 - l * 0.18, 0.50, 0.74);        // Calm light backdrop for dark photos

        // A darkened orange is brown, and nobody chose brown. Warm photos sit on a cream instead.
        if (h is >= 10 and <= 50 && s > 0.3 && l is > 0.56 and < 0.74)
            targetL = 0.80;

        // Subtle analogous shift for top/bottom gradient richness.
        double topH = (h + 6.0) % 360.0;
        double botH = (h - 10.0 + 360.0) % 360.0;

        var top = ColorsEx.FromHsl(topH, soberS * 0.92, Math.Clamp(targetL + 0.08, 0.16, 0.84));
        var bot = ColorsEx.FromHsl(botH, Math.Clamp(soberS * 1.08, 0.14, 0.48), Math.Clamp(targetL - 0.14, 0.10, 0.70));

        // Guard against washed-out near-white or pure-black extremes.
        top = ColorsEx.Mix(top, Colors.White, targetL > 0.5 ? 0.06 : 0.0);
        bot = ColorsEx.Mix(bot, Colors.Black, 0.08);

        return (ColorsEx.Hex(top), ColorsEx.Hex(bot));
    }

    private static Placement ToPlacement(Rect rect, Rect reference)
    {
        double refCx = reference.X + reference.Width / 2.0;
        double refCy = reference.Y + reference.Height / 2.0;
        double dx = Math.Clamp(rect.X + rect.Width / 2.0 - refCx, -128.0, 128.0);
        double dy = Math.Clamp(rect.Y + rect.Height / 2.0 - refCy, -128.0, 128.0);
        double refMax = Math.Max(1.0, Math.Max(reference.Width, reference.Height));
        double scale = Math.Clamp(Math.Max(rect.Width, rect.Height) / refMax, 0.1, 3.0);
        return new Placement(Math.Round(dx, 2), Math.Round(dy, 2), Math.Round(scale, 3));
    }

    private static void ValidateArgs(Rect bounds, int imageWidth, int imageHeight)
    {
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(bounds));
        if (imageWidth <= 0 || imageHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(imageWidth));
    }
}
