using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Globalization;

namespace Studio.Art;

public static class Painter
{
    public static ReadOnlySpan<int> Sizes => [16, 24, 32, 48, 64, 128, 256];
    private static readonly Rect FullRect = new(0, 0, 256, 256);
    private static readonly Typeface LabelTypeface = new(new FontFamily("Segoe UI, Segoe UI Emoji"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Pen BadgePen = Freeze(new Pen(Brushes.White, 5));
    private static readonly Pen TexturePen = Freeze(new Pen(Freeze(new SolidColorBrush(Colors.White) { Opacity = .17 }), 1.7));
    private static readonly Dictionary<string, Geometry> GlyphGeometries = BuildGlyphGeometries();
    private static readonly Geometry DefaultBack = BuildBack(0);
    private static readonly Geometry DefaultClassicFront = BuildClassicFront(79);
    private static readonly Geometry DefaultCutFront = BuildCutFront(79);
    private static readonly Geometry DefaultCardFront = Freeze(new RectangleGeometry(new Rect(8, 79, 240, 147), 9, 9));
    private static readonly Geometry DefaultSoftFront = Freeze(new RectangleGeometry(new Rect(8, 79, 240, 147), 34, 34));
    private static readonly Geometry StripesGeometry = BuildStripes(false);
    private static readonly Geometry MeshGeometry = BuildStripes(true);
    private static readonly Lazy<BitmapSource> DotsBitmap = new(BuildDots);
    private static readonly Lazy<BitmapSource> GrainBitmap = new(BuildGrain);

    private static T Freeze<T>(T item) where T : Freezable { item.Freeze(); return item; }
    private static Dictionary<string, Geometry> BuildGlyphGeometries()
    {
        var map = new Dictionary<string, Geometry>(Catalog.Glyphs.Count, StringComparer.Ordinal);
        foreach (var (k, v) in Catalog.Glyphs) map[k] = Freeze(Geometry.Parse(v));
        return map;
    }
    public static Geometry GlyphGeometry(string key) => GlyphGeometries[key];

    private static Geometry BuildBack(double tab)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(13, 57), true, true);
            c.QuadraticBezierTo(new Point(13, 32), new Point(37, 32), true, true);
            c.LineTo(new Point(86 + tab, 32), true, true);
            c.QuadraticBezierTo(new Point(95 + tab, 32), new Point(103 + tab, 40), true, true);
            c.LineTo(new Point(120 + tab, 56), true, true);
            c.LineTo(new Point(220, 56), true, true);
            c.QuadraticBezierTo(new Point(243, 56), new Point(243, 79), true, true);
            c.LineTo(new Point(243, 200), true, true);
            c.QuadraticBezierTo(new Point(243, 220), new Point(222, 220), true, true);
            c.LineTo(new Point(34, 220), true, true);
            c.QuadraticBezierTo(new Point(13, 220), new Point(13, 200), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildClassicFront(double y)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(8, y + 23), true, true);
            c.QuadraticBezierTo(new Point(7, y), new Point(30, y), true, true);
            c.LineTo(new Point(226, y), true, true);
            c.QuadraticBezierTo(new Point(249, y), new Point(248, y + 23), true, true);
            c.LineTo(new Point(241, 205), true, true);
            c.QuadraticBezierTo(new Point(240, 226), new Point(218, 226), true, true);
            c.LineTo(new Point(38, 226), true, true);
            c.QuadraticBezierTo(new Point(16, 226), new Point(15, 205), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildCutFront(double y)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(9, y + 10), true, true);
            c.LineTo(new Point(19, y), true, true);
            c.LineTo(new Point(230, y), true, true);
            c.LineTo(new Point(247, y + 17), true, true);
            c.LineTo(new Point(247, 213), true, true);
            c.LineTo(new Point(234, 226), true, true);
            c.LineTo(new Point(22, 226), true, true);
            c.LineTo(new Point(9, 213), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildStripes(bool mesh)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            for (int x = -256; x < 512; x += 13)
            {
                c.BeginFigure(new Point(x, 0), false, false);
                c.LineTo(new Point(x + 192, 256), true, false);
                if (mesh)
                {
                    c.BeginFigure(new Point(x, 0), false, false);
                    c.LineTo(new Point(x - 192, 256), true, false);
                }
            }
        }
        return Freeze(g);
    }

    private static BitmapSource BuildDots() => SafeImage.Rasterize(dc =>
    {
        for (int i = 0; i < 256; i += 14)
            for (int j = 0; j < 256; j += 14)
                dc.DrawEllipse(TexturePen.Brush, null, new Point(i, j), 2, 2);
    }, 256);

    private static BitmapSource BuildGrain() => SafeImage.Rasterize(dc =>
    {
        var rng = new Random(791);
        for (int i = 0; i < 1100; i++)
            dc.DrawEllipse(TexturePen.Brush, null, new Point(rng.Next(256), rng.Next(70, 230)), .85, .85);
    }, 256);

    public static byte[] Png(BitmapSource source)
    {
        using var buffer = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        encoder.Save(buffer);
        return buffer.ToArray();
    }

    public static byte[] Ico(Design design)
    {
        design.Validate();
        var sizes = Sizes;
        var frames = new byte[sizes.Length][];
        int total = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; ++i)
        {
            frames[i] = Png(Draw(design, sizes[i]));
            total += frames[i].Length;
        }
        using var buffer = new MemoryStream(total);
        using var w = new BinaryWriter(buffer);
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)frames.Length);
        int offset = 6 + 16 * frames.Length;
        for (int i = 0; i < frames.Length; ++i)
        {
            w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((ushort)0);
            w.Write((ushort)1); w.Write((ushort)32);
            w.Write(frames[i].Length); w.Write(offset); offset += frames[i].Length;
        }
        for (int i = 0; i < frames.Length; ++i) w.Write(frames[i]);
        return buffer.ToArray();
    }

    private static Brush B(Color color, double opacity = 1) => new SolidColorBrush(color) { Opacity = opacity };
    private static LinearGradientBrush Fade(Color a, Color b, double angle = 90) => new(a, b, angle);
    public static BitmapSource Draw(Design d, int size)
    {
        if (size is < 8 or > 1024) throw new ArgumentOutOfRangeException(nameof(size));
        return SafeImage.Rasterize(dc =>
        {
            dc.PushTransform(new ScaleTransform(size / 256d, size / 256d));
            dc.PushOpacity(d.Opacity);
            if (d.FullImage && d.Image != null)
            {
                var image = SafeImage.LoadPng(d.Image);
                dc.DrawImage(image, SafeImage.Fit(image, 256));
            }
            else Folder(dc, d, size);
            foreach (var layer in d.Order)
            {
                var p = d.Positions[(int)layer];
                if (!p.Visible || (layer == Layer.Image && (d.FullImage || d.CoverArt))) continue;
                dc.PushOpacity(p.Opacity);
                dc.PushTransform(new TranslateTransform(p.X + (layer == Layer.Badge ? 201 : 128), p.Y + (layer == Layer.Badge ? 193 : 151)));
                dc.PushTransform(new RotateTransform(p.Angle));
                dc.PushTransform(new ScaleTransform(p.Scale, p.Scale));
                var ink = ColorsEx.Parse(d.Ink);
                if (layer == Layer.Symbol && d.Effect != Embellish.Cutout)
                {
                    double f = size <= 24 ? 4.9 : 4;
                    if (d.Effect is Embellish.Raised or Embellish.Engraved)
                    {
                        dc.PushTransform(new TranslateTransform(0, d.Effect == Embellish.Raised ? 3 : -3));
                        Glyph(dc, d.Symbol, B(Colors.Black, .23), f, size);
                        dc.Pop();
                    }
                    Glyph(dc, d.Symbol, B(ink, d.Effect == Embellish.Engraved ? .5 : 1), f, size);
                }
                if (layer == Layer.Badge && d.Badge != "")
                {
                    dc.DrawEllipse(B(ColorsEx.Parse(d.End)), BadgePen, new Point(), 36, 36);
                    Glyph(dc, d.Badge, Brushes.White, 2.1, size);
                }
                if (layer == Layer.Text && !string.IsNullOrWhiteSpace(d.Label))
                {
                    var text = new FormattedText(d.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        LabelTypeface, 74, B(ink), 1);
                    if (text.Width > 188) text.SetFontSize(74 * 188 / text.Width);
                    dc.DrawText(text, new Point(-text.Width / 2, -text.Height / 2));
                }
                if (layer == Layer.Image && d.Image != null)
                    dc.DrawImage(SafeImage.LoadPng(d.Image), new Rect(-63, -63, 126, 126));
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
            dc.Pop(); dc.Pop();
        }, size);
    }

    private static void Glyph(DrawingContext dc, string key, Brush brush, double factor, int size)
    {
        dc.PushTransform(new ScaleTransform(factor, factor));
        dc.PushTransform(new TranslateTransform(-12, -12));
        dc.DrawGeometry(key is "spark" or "play" or "heart" or "bolt" or "star" ? brush : null,
            new Pen(brush, size <= 32 ? 2.55 : 2.05) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
            GlyphGeometries[key]);
        dc.Pop(); dc.Pop();
    }

    private static void Folder(DrawingContext dc, Design d, int size)
    {
        var a = ColorsEx.Parse(d.Color);
        var b = d.Fill == Fill.Solid ? a : ColorsEx.Parse(d.End);
        var dark = ColorsEx.Mix(b, Colors.Black, .32);
        var light = ColorsEx.Mix(a, Colors.White, .48);
        var tab = d.Tab;
        var back = tab == 0 ? DefaultBack : BuildBack(tab);
        if (size > 24 && d.Shadow > 0)
        {
            var shadowBrush = B(Colors.Black, d.Shadow * .105);
            for (int i = 1; i <= 7; i++) dc.DrawRoundedRectangle(shadowBrush, null, new Rect(20 - i, 182 + i, 216 + 2 * i, 45 + i * .55), 20, 20);
        }
        back = Sculpt.Compose(d, true, back);
        dc.DrawGeometry(Fade(a, dark), new Pen(B(light, .6), 1.6), back);
        Sculpt.Relief(dc, d, true, back);
        if (d.Paper)
        {
            dc.DrawRoundedRectangle(B(dark, .38), null, new Rect(24, 67, 208, 120), 13, 13);
            dc.DrawRoundedRectangle(Fade(Colors.White, light), null, new Rect(26, 69, 204, 120), 11, 11);
        }
        double y = 79 + d.Flap;
        var front = d.Shape switch
        {
            Shape.Custom => SafeImage.PathGeometry(d.Outline),
            Shape.Card => d.Flap == 0 ? DefaultCardFront : new RectangleGeometry(new Rect(8, y, 240, 226 - y), 9, 9),
            Shape.Soft => d.Flap == 0 ? DefaultSoftFront : new RectangleGeometry(new Rect(8, y, 240, 226 - y), 34, 34),
            Shape.Cut => d.Flap == 0 ? DefaultCutFront : BuildCutFront(y),
            _ => d.Flap == 0 ? DefaultClassicFront : BuildClassicFront(y)
        };
        front = Sculpt.Compose(d, false, front);
        if (d.Effect == Embellish.Cutout && d.Positions[0].Visible)
        {
            var p = d.Positions[0];
            Geometry mark = GlyphGeometries[d.Symbol].GetWidenedPathGeometry(new Pen(Brushes.Black, 2.5) { LineJoin = PenLineJoin.Round });
            var m = Matrix.Identity;
            m.Translate(-12, -12); m.Scale(4 * p.Scale, 4 * p.Scale); m.Rotate(p.Angle); m.Translate(128 + p.X, 151 + p.Y);
            mark.Transform = new MatrixTransform(m);
            front = new CombinedGeometry(GeometryCombineMode.Exclude, front, mark);
        }
        GradientBrush fill = d.Fill == Fill.Radial ? new RadialGradientBrush { Center = new Point(.35, .25), GradientOrigin = new Point(.35, .25), RadiusX = .78, RadiusY = 1.05 }
            : new LinearGradientBrush(a, b, d.Angle);
        fill.GradientStops.Clear();
        fill.GradientStops.Add(new GradientStop(a, 0));
        if (d.Middle != null && d.Fill != Fill.Solid) fill.GradientStops.Add(new GradientStop(ColorsEx.Parse(d.Middle), d.Stop));
        fill.GradientStops.Add(new GradientStop(b, 1));
        dc.DrawGeometry(fill, null, front);
        dc.PushClip(front);
        if (d.CoverArt && d.Image != null)
        {
            var p = d.Positions[(int)Layer.Image];
            if (p.Visible)
            {
                var cover = SafeImage.LoadPng(d.Image);
                var bounds = front.Bounds;
                double scale = Math.Max(bounds.Width / cover.PixelWidth, bounds.Height / cover.PixelHeight);
                double w = cover.PixelWidth * scale, h = cover.PixelHeight * scale;
                double cx = bounds.X + bounds.Width / 2, cy = bounds.Y + bounds.Height / 2;
                dc.PushOpacity(p.Opacity);
                dc.PushTransform(new TranslateTransform(cx + p.X, cy + p.Y));
                dc.PushTransform(new RotateTransform(p.Angle));
                dc.PushTransform(new ScaleTransform(p.Scale, p.Scale));
                dc.DrawImage(cover, new Rect(-w / 2, -h / 2, w, h));
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }
        if (d.Finish != Finish.Matte)
        {
            var shine = Fade(Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255));
            shine.Opacity = d.Light;
            if (d.Finish == Finish.Metal)
            {
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(65, 0, 0, 0), .38));
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(160, 255, 255, 255), .58));
            }
            dc.DrawRectangle(shine, null, new Rect(0, y, 256, 142));
            if (d.Finish == Finish.Glass) dc.DrawEllipse(B(Colors.White, d.Light * .38), null, new Point(45, 34), 225, 105);
        }
        if (size >= 48 && d.Texture != Texture.Smooth)
        {
            switch (d.Texture)
            {
                case Texture.Stripes: dc.DrawGeometry(null, TexturePen, StripesGeometry); break;
                case Texture.Mesh: dc.DrawGeometry(null, TexturePen, MeshGeometry); break;
                case Texture.Dots: dc.DrawImage(DotsBitmap.Value, FullRect); break;
                case Texture.Grain: dc.DrawImage(GrainBitmap.Value, FullRect); break;
            }
        }
        dc.DrawGeometry(null, new Pen(Fade(Color.FromArgb(185, 255, 255, 255), Color.FromArgb(40, 0, 0, 0)), d.Edge), front);
        Sculpt.Relief(dc, d, false, front);
        dc.Pop();
    }
}
