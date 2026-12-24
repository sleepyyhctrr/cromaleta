using System.Windows;
using System.Windows.Media;

namespace Studio.Art;

/// <summary>Puts a picture of its owner on a folder. It only uses what a design already has, so nothing else of the design changes:
/// the stickers, the text and the shape stay where they are.</summary>
public static class Photo
{
    /// <summary>The front of the folder as it is seen, where the pictures go.</summary>
    public static Rect Front(Design d)
    {
        var bounds = Painter.Panels(d).Front.Bounds;
        return Painter.Widened(d) ? Painter.Expand.TransformBounds(bounds) : bounds;
    }

    public static Design Put(Design d, byte[] png, PhotoFrameMode mode)
    {
        var picture = SafeImage.LoadPng(png);
        var front = Front(d);
        var placement = mode switch
        {
            PhotoFrameMode.Fill => new Placement(),
            PhotoFrameMode.Fit => Loose(PhotoFrame.Fit(Rect.Inflate(front, -14, -14), picture.PixelWidth, picture.PixelHeight).Rect),
            _ => Loose(PhotoFrame.PopOut(front, picture.PixelWidth, picture.PixelHeight).Rect)
        };
        var positions = d.Positions.ToArray();
        positions[(int)Layer.Image] = placement;
        return d with { Image = png, CoverArt = mode == PhotoFrameMode.Fill, FullImage = false, Positions = positions };
    }

    /// <summary>Moves and enlarges the picture that covers the front, without ever leaving a gap.</summary>
    public static Placement Slide(Design d, Placement p, double dx, double dy, double zoom = 1)
    {
        if (d.Image == null) return p;
        var picture = SafeImage.LoadPng(d.Image);
        // It is painted before the panel is widened.
        var bounds = Painter.Panels(d).Front.Bounds;
        double least = Math.Max(bounds.Width / picture.PixelWidth, bounds.Height / picture.PixelHeight), scale = Math.Clamp(p.Scale * zoom, 1, 3);
        double farX = Math.Min(128, (picture.PixelWidth * least * scale - bounds.Width) / 2), farY = Math.Min(128, (picture.PixelHeight * least * scale - bounds.Height) / 2);
        return p with { X = Math.Clamp((p.X + dx) * scale / p.Scale, -farX, farX), Y = Math.Clamp((p.Y + dy) * scale / p.Scale, -farY, farY), Scale = scale, Angle = 0 };
    }

    /// <summary>A sticker with a picture, at the size of the others.</summary>
    public static Sticker Cut(byte[] png, Placement at) => new("spark", "#FFFFFF", at) { Picture = Small(png) };

    // A sticker is never seen larger than this.
    private static byte[] Small(byte[] png)
    {
        var picture = SafeImage.LoadPng(png);
        for (int side = 360; ; side = side * 3 / 4)
        {
            double f = Math.Min(1, (double)side / Math.Max(picture.PixelWidth, picture.PixelHeight));
            byte[] made = f == 1 ? png : Painter.Png(PhotoImport.ScaleBitmap(picture, Math.Max(1, (int)(picture.PixelWidth * f)), Math.Max(1, (int)(picture.PixelHeight * f))));
            if (made.Length <= StickerStack.MaxPicture || side < 100) return made;
        }
    }

    // The loose picture is measured from the middle of the front, in a box of a fixed size.
    private static Placement Loose(Rect r) => new(Math.Clamp(r.X + r.Width / 2 - 128, -128, 128), Math.Clamp(r.Y + r.Height / 2 - 151, -128, 128), Math.Clamp(Math.Max(r.Width, r.Height) / 126, .1, 3));
}
