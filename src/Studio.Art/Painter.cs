using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Globalization;

namespace Studio.Art;

public static class Painter
{
    public static ReadOnlySpan<int> Sizes => [16, 24, 32, 48, 64, 128, 256];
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
        var frames = Sizes.ToArray().Select(n => Png(Draw(design, n))).ToList();
        using var buffer = new MemoryStream();
        using var w = new BinaryWriter(buffer);
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)frames.Count);
        int offset = 6 + 16 * frames.Count;
        for (int i = 0; i < frames.Count; ++i)
        {
            w.Write((byte)Sizes[i]); w.Write((byte)Sizes[i]); w.Write((ushort)0);
            w.Write((ushort)1); w.Write((ushort)32);
            w.Write(frames[i].Length); w.Write(offset); offset += frames[i].Length;
        }
        foreach (var frame in frames) w.Write(frame);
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
                if (!p.Visible || (layer == Layer.Image && d.FullImage)) continue;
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
                    dc.DrawEllipse(B(ColorsEx.Parse(d.End)), new Pen(Brushes.White, 5), new Point(), 36, 36);
                    Glyph(dc, d.Badge, Brushes.White, 2.1, size);
                }
                if (layer == Layer.Text && !string.IsNullOrWhiteSpace(d.Label))
                {
                    var text = new FormattedText(d.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface(new FontFamily("Segoe UI, Segoe UI Emoji"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 74, B(ink), 1);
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
            Geometry.Parse(Catalog.Glyphs[key]));
        dc.Pop(); dc.Pop();
    }

    private static void Folder(DrawingContext dc, Design d, int size)
    {
        var a = ColorsEx.Parse(d.Color);
        var b = d.Fill == Fill.Solid ? a : ColorsEx.Parse(d.End);
        var dark = ColorsEx.Mix(b, Colors.Black, .32);
        var light = ColorsEx.Mix(a, Colors.White, .48);
        var tab = d.Tab;
        var back = Geometry.Parse(FormattableString.Invariant($"M13 57 Q13 32 37 32 H{86 + tab} Q{95 + tab} 32 {103 + tab} 40 L{120 + tab} 56 H220 Q243 56 243 79 V200 Q243 220 222 220 H34 Q13 220 13 200 Z"));
        if (size > 24)
            for (int i = 1; i <= 7; i++) dc.DrawRoundedRectangle(B(Colors.Black, d.Shadow * .105), null, new Rect(20 - i, 182 + i, 216 + 2 * i, 45 + i * .55), 20, 20);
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
            Shape.Card => new RectangleGeometry(new Rect(8, y, 240, 226 - y), 9, 9),
            Shape.Soft => new RectangleGeometry(new Rect(8, y, 240, 226 - y), 34, 34),
            Shape.Cut => Geometry.Parse(FormattableString.Invariant($"M9 {y + 10} L19 {y} H230 L247 {y + 17} V213 L234 226 H22 L9 213Z")),
            _ => Geometry.Parse(FormattableString.Invariant($"M8 {y + 23} Q7 {y} 30 {y} H226 Q249 {y} 248 {y + 23} L241 205 Q240 226 218 226 H38 Q16 226 15 205 Z"))
        };
        front = Sculpt.Compose(d, false, front);
        if (d.Effect == Embellish.Cutout && d.Positions[0].Visible)
        {
            var p = d.Positions[0];
            Geometry mark = Geometry.Parse(Catalog.Glyphs[d.Symbol]).GetWidenedPathGeometry(new Pen(Brushes.Black, 2.5) { LineJoin = PenLineJoin.Round });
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
        if (size >= 48)
        {
            var line = new Pen(B(Colors.White, .17), 1.7);
            if (d.Texture == Texture.Stripes || d.Texture == Texture.Mesh)
                for (int x = -256; x < 512; x += 13)
                {
                    dc.DrawLine(line, new Point(x, 0), new Point(x + 192, 256));
                    if (d.Texture == Texture.Mesh) dc.DrawLine(line, new Point(x, 0), new Point(x - 192, 256));
                }
            if (d.Texture == Texture.Dots)
                for (int i = 0; i < 256; i += 14) for (int j = 0; j < 256; j += 14)
                    dc.DrawEllipse(line.Brush, null, new Point(i, j), 2, 2);
            if (d.Texture == Texture.Grain)
            {
                var rng = new Random(791);
                for (int i = 0; i < 1100; i++) dc.DrawEllipse(line.Brush, null, new Point(rng.Next(256), rng.Next(70, 230)), .85, .85);
            }
        }
        dc.DrawGeometry(null, new Pen(Fade(Color.FromArgb(185, 255, 255, 255), Color.FromArgb(40, 0, 0, 0)), d.Edge), front);
        Sculpt.Relief(dc, d, false, front);
        dc.Pop();
    }
}
