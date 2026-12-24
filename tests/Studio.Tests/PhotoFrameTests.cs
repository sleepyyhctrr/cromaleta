using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhotoFrameTests
{
    private static readonly Rect Front = new(8, 79, 240, 147);

    private static byte[] SolidPng(Color c)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
            dc.DrawRectangle(new SolidColorBrush(c), null, new Rect(0, 0, 128, 128));
        var rtb = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(v);
        rtb.Freeze();
        return Painter.Png(rtb);
    }

    [Fact]
    public void FillAlwaysCoversFrontBoundsWithZeroGapsEvenWhenPanned()
    {
        var layout = PhotoFrame.Fill(Front, 400, 200, focusX: 0.9, focusY: 0.1, zoom: 1.5, panX: 500, panY: -500);
        Assert.True(layout.Rect.Left <= Front.Left + 0.001);
        Assert.True(layout.Rect.Top <= Front.Top + 0.001);
        Assert.True(layout.Rect.Right >= Front.Right - 0.001);
        Assert.True(layout.Rect.Bottom >= Front.Bottom - 0.001);
        Assert.InRange(layout.Placement.Scale, 0.1, 3.0);
    }

    [Fact]
    public void FitKeepsEntireImageInsideFrontBounds()
    {
        var layout = PhotoFrame.Fit(Front, 200, 600);
        Assert.True(layout.Rect.Left >= Front.Left - 0.001);
        Assert.True(layout.Rect.Top >= Front.Top - 0.001);
        Assert.True(layout.Rect.Right <= Front.Right + 0.001);
        Assert.True(layout.Rect.Bottom <= Front.Bottom + 0.001);
    }

    [Fact]
    public void ZoomAtMaintainsGapFreeCoverageInFillMode()
    {
        var initial = PhotoFrame.Fill(Front, 300, 400);
        var zoomed = PhotoFrame.ZoomAt(initial, Front, 300, 400, PhotoFrameMode.Fill, new Point(190, 190), 2.0);
        Assert.True(zoomed.Rect.Left <= Front.Left + 0.001);
        Assert.True(zoomed.Rect.Top <= Front.Top + 0.001);
        Assert.True(zoomed.Rect.Right >= Front.Right - 0.001);
        Assert.True(zoomed.Rect.Bottom >= Front.Bottom - 0.001);
    }

    [Fact]
    public void PopOutRestsOnBottomAndPopsAboveTopInsideCanvas()
    {
        var layout = PhotoFrame.PopOut(Front, 180, 260);
        Assert.Equal(Front.Bottom, layout.Rect.Bottom, 1);
        Assert.True(layout.Rect.Top < Front.Top);
        Assert.True(layout.Rect.Top >= 6.0);
        Assert.True(layout.Rect.Left >= 6.0);
        Assert.True(layout.Rect.Right <= 250.0);
    }

    [Fact]
    public void TintProducesSoberContrastingNonNeonColors()
    {
        var bright = PhotoFrame.Tint(SolidPng(Color.FromRgb(255, 240, 60))); // Neon yellow
        var dark = PhotoFrame.Tint(SolidPng(Color.FromRgb(22, 28, 40)));

        var (bTop, bBot) = (ColorsEx.Parse(bright.Color), ColorsEx.Parse(bright.End));
        var (dTop, dBot) = (ColorsEx.Parse(dark.Color), ColorsEx.Parse(dark.End));

        // Saturation capped soberly (no neon!)
        Assert.True(ColorsEx.Hsl(bTop).S < 0.55);
        Assert.True(ColorsEx.Hsl(bBot).S < 0.55);
        Assert.True(ColorsEx.Hsl(dTop).S < 0.55);
        // Bright photo gets darker folder; dark photo gets lighter folder
        Assert.True(ColorsEx.Hsl(bTop).L < ColorsEx.Hsl(dTop).L);
    }

    static byte[] Band(int w, int h)
    {
        var px = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++) { px[i * 4] = (byte)(i % w * 255 / w); px[i * 4 + 1] = 90; px[i * 4 + 2] = (byte)(i / w * 255 / h); px[i * 4 + 3] = 255; }
        return Painter.Png(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4));
    }

    [Fact]
    public void APictureOnlyChangesThePicture()
    {
        Sticker[] stuck = [new("heart", "#D0304A", new(50, -30, .8, -12)), new("star", "#FFC83D", new(-52, 20, .7, 15))];
        var own = StickerStack.Stuck(Catalog.All[4] with { Stickers = stuck, Label = "MIO", Badge = "star", Symbol = "music", Positions = [new(10, 20, .5), new(), new(), new()] });
        foreach (var mode in Enum.GetValues<PhotoFrameMode>())
            foreach (var (w, h) in new[] { (512, 288), (288, 512), (512, 512), (512, 40) })
            {
                var made = Photo.Put(own, Band(w, h), mode).Validate();
                Assert.Equal((own.Label, own.Badge, own.Symbol, own.Shape, own.GlyphStyle, own.Positions[0], own.Color), (made.Label, made.Badge, made.Symbol, made.Shape, made.GlyphStyle, made.Positions[0], made.Color));
                Assert.Equal(stuck, made.Stickers);
                Assert.Equal(mode == PhotoFrameMode.Fill, made.CoverArt);
            }
    }

    [Fact]
    public void WhereverItIsMovedTheFrontIsFull()
    {
        var made = Photo.Put(Catalog.All[0] with { Shape = Shape.Soft, Positions = [new(Visible: false), new(), new(), new()] }, Band(512, 300), PhotoFrameMode.Fill);
        foreach (var (dx, dy, zoom) in new[] { (900d, 0d, 1d), (-900, -900, 1), (0, 900, 2.5), (-900, 900, 9), (0, 0, .1) })
        {
            var p = Photo.Slide(made, made.Positions[2], dx, dy, zoom);
            Assert.InRange(p.Scale, 1, 3);
            var positions = made.Positions.ToArray(); positions[2] = p;
            var moved = made with { Positions = positions, Shadow = 0, Light = 0, Paper = false };
            // The colour of the folder must not be seen anywhere in the front: with another one, the same picture.
            byte[] Pixels(Design d) { var data = new byte[256 * 256 * 4]; Painter.Draw(d, 256).CopyPixels(data, 1024, 0); return data; }
            byte[] a = Pixels(moved with { Color = "#FF0000", End = "#FF0000" }), b = Pixels(moved with { Color = "#0000FF", End = "#0000FF" });
            var front = Photo.Front(made);
            foreach (var (fx, fy) in new[] { (.5, .5), (.12, .2), (.88, .2), (.12, .8), (.88, .8) })
            {
                int i = ((int)(front.Y + front.Height * fy) * 256 + (int)(front.X + front.Width * fx)) * 4;
                Assert.True(Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 2] - b[i + 2]) < 24, $"A gap at {fx},{fy} after {dx},{dy},{zoom}");
            }
        }
    }

    [Fact]
    public void APictureIsOneMoreStickerAndSurvivesAFile()
    {
        var own = Catalog.All[4] with { Stickers = [new("heart", "#D0304A", new(50, -30, .8, -12)), Photo.Cut(Band(512, 288), new(-40, 10, .6))] };
        byte[] file = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(own.Validate());
        var back = System.Text.Json.JsonSerializer.Deserialize<Design>(file)!.Validate();
        Assert.Equal(own.Stickers[1].Picture, back.Stickers[1].Picture);
        Assert.InRange(back.Stickers[1].Picture!.Length, 100, StickerStack.MaxPicture);
        // The others weigh in the file what they did.
        Assert.DoesNotContain("Picture", System.Text.Json.JsonSerializer.Serialize(own with { Stickers = [own.Stickers[0]] }).Replace("\"Picture\":null", "?"));
        Assert.Equal(Painter.Png(Painter.Draw(own, 128)), Painter.Png(Painter.Draw(back, 128)));
        Assert.Throws<InvalidDataException>(() => (own with { Stickers = [own.Stickers[0] with { Picture = new byte[StickerStack.MaxPicture + 1] }] }).Validate());
    }
}
