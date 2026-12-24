using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhotoCutTests
{
    private static byte[] MakePng(int w, int h, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) draw(dc);
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(v);
        rtb.Freeze();
        return Painter.Png(rtb);
    }

    private static byte[] ReadPixels(byte[] png, out int w, out int h)
    {
        var bmp = SafeImage.LoadPng(png);
        var pbgra = bmp.Format == PixelFormats.Pbgra32
            ? bmp
            : new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
        w = pbgra.PixelWidth;
        h = pbgra.PixelHeight;
        var px = new byte[w * h * 4];
        pbgra.CopyPixels(px, w * 4, 0);
        return px;
    }

    [Fact]
    public void DetectsExistingTransparencyAndLeavesImageUntouched()
    {
        var png = MakePng(128, 128, dc =>
            dc.DrawEllipse(Brushes.SteelBlue, null, new Point(64, 64), 40, 40));

        var bg = PhotoCut.Background(png);
        Assert.True(bg.HasTransparency);
        Assert.False(bg.CanRemove);
        Assert.True(bg.Confidence >= 0.9);

        var cut = PhotoCut.Remove(png);
        Assert.True(cut.HadTransparency);
        Assert.False(cut.Removed);
        Assert.Same(png, cut.Png);
    }

    [Fact]
    public void RemovesUniformWhiteBackgroundAndPreservesInteriorWhite()
    {
        var png = MakePng(200, 200, dc =>
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 200, 200));
            // Dark ring with white interior — white center must stay opaque!
            dc.DrawEllipse(Brushes.DarkSlateBlue, null, new Point(100, 100), 62, 62);
            dc.DrawEllipse(Brushes.White, null, new Point(100, 100), 28, 28);
        });

        var bg = PhotoCut.Background(png);
        Assert.False(bg.HasTransparency);
        Assert.True(bg.CanRemove);
        Assert.True(bg.Confidence > 0.7);

        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        var px = ReadPixels(cut.Png, out int w, out int h);

        // Corners transparent after trim
        Assert.Equal(0, px[3]);
        // Center white hole inside dark ring MUST remain opaque
        int centerA = px[((h / 2) * w + (w / 2)) * 4 + 3];
        Assert.Equal(255, centerA);
    }

    [Fact]
    public void RefusesWhiteObjectOnWhiteWithoutDestroyingIt()
    {
        var png = MakePng(160, 160, dc =>
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 160, 160));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(252, 252, 252)), null, new Point(80, 80), 42, 42);
        });

        var bg = PhotoCut.Background(png);
        Assert.False(bg.CanRemove);

        var cut = PhotoCut.Remove(png);
        Assert.False(cut.Removed);
        Assert.Equal(png, cut.Png);
    }

    [Fact]
    public void RemovesSmoothGradientBackground()
    {
        var png = MakePng(220, 220, dc =>
        {
            var grad = new LinearGradientBrush(Color.FromRgb(220, 226, 236), Color.FromRgb(176, 188, 206), 90);
            dc.DrawRectangle(grad, null, new Rect(0, 0, 220, 220));
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(186, 78, 52)), null, new Rect(64, 52, 92, 116), 24, 24);
        });

        var bg = PhotoCut.Background(png);
        Assert.True(bg.CanRemove);
        Assert.True(bg.IsGradient);

        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        var loaded = SafeImage.LoadPng(cut.Png);
        Assert.InRange(loaded.PixelWidth, 86, 102);
        Assert.InRange(loaded.PixelHeight, 110, 126);
    }

    [Fact]
    public void RefusesComplexNoisyBackground()
    {
        var w = 160;
        var h = 160;
        var pixels = new byte[w * h * 4];
        var rng = new Random(42);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)rng.Next(256);
            pixels[i + 1] = (byte)rng.Next(256);
            pixels[i + 2] = (byte)rng.Next(256);
            pixels[i + 3] = 255;
        }
        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
        bmp.Freeze();
        var png = Painter.Png(bmp);

        var bg = PhotoCut.Background(png);
        Assert.False(bg.CanRemove);
        Assert.True(bg.Confidence < 0.5);

        var cut = PhotoCut.Remove(png);
        Assert.False(cut.Removed);
    }

    private static byte[] Grain(byte[] png, int amount, int cell)
    {
        var px = ReadPixels(png, out int w, out int h);
        var random = new Random(3);
        var grain = new int[(w / cell + 1) * (h / cell + 1)];
        for (int i = 0; i < grain.Length; i++) grain[i] = random.Next(-amount, amount + 1);
        for (int i = 0; i < w * h; i++)
            for (int c = 0; c < 3; c++)
                px[i * 4 + c] = (byte)Math.Clamp(px[i * 4 + c] + grain[i / w / cell * (w / cell + 1) + i % w / cell], 0, 255);
        return Painter.Png(BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4));
    }

    [Theory]
    [InlineData(217, 195, 154, 22, 1)] // Sand
    [InlineData(122, 110, 134, 20, 2)] // A carpet
    [InlineData(128, 128, 128, 20, 1)] // A wall
    public void RefusesASurfaceWithGrainInsteadOfGnawingIt(byte r, byte g, byte b, int amount, int cell)
    {
        var png = Grain(MakePng(512, 384, dc => dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(r, g, b)), null, new Rect(0, 0, 512, 384))), amount, cell);
        var cut = PhotoCut.Remove(png);
        Assert.False(cut.Removed);
        Assert.Equal(png, cut.Png);
    }

    [Fact]
    public void LeavesNoCrumbsOfAGrainyWall()
    {
        var png = Grain(MakePng(512, 512, dc =>
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(208, 216, 220)), null, new Rect(0, 0, 512, 512));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(214, 120, 52)), null, new Point(256, 256), 120, 150);
        }), 13, 1);
        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        // Without them, the margins go too.
        var subject = SafeImage.LoadPng(cut.Png);
        Assert.InRange(subject.PixelWidth, 230, 262);
        Assert.InRange(subject.PixelHeight, 290, 322);
    }

    // A tall plant or somebody cut by the lower edge cross it several times, and they are a subject.
    [Fact]
    public void ASubjectMayReachTheEdge()
    {
        var png = MakePng(512, 512, dc =>
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(240, 238, 232)), null, new Rect(0, 0, 512, 512));
            for (int i = 0; i < 9; i++)
            {
                dc.PushTransform(new RotateTransform(-90 + (i - 4) * 17, 256, 380));
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(52, 112, 66)), null, new Point(256 + 200, 380), 210, 11);
                dc.Pop();
            }
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(196, 106, 68)), null, new Rect(206, 380, 100, 132));
        });
        Assert.True(PhotoCut.Remove(png).Removed);
    }

    private static Brush Down(byte r, byte g, byte b, byte r2, byte g2, byte b2) => new LinearGradientBrush(Color.FromRgb(r, g, b), Color.FromRgb(r2, g2, b2), 90);

    [Theory]
    [InlineData("beach")]
    [InlineData("mountains")]
    [InlineData("sunset")]
    public void ALandscapeIsNotABackdrop(string which)
    {
        var png = MakePng(480, 320, dc =>
        {
            if (which == "beach")
            {
                dc.DrawRectangle(Down(120, 180, 230, 215, 232, 240), null, new Rect(0, 0, 480, 170));
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(40, 110, 150)), null, new Rect(0, 170, 480, 60));
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(226, 205, 165)), null, new Rect(0, 230, 480, 90));
            }
            else if (which == "mountains")
            {
                dc.DrawRectangle(Down(90, 150, 220, 200, 225, 240), null, new Rect(0, 0, 480, 260));
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(60, 80, 60)), null, Geometry.Parse("M0 260 L120 190 L220 250 L340 170 L480 255 L480 320 L0 320 Z"));
            }
            else
            {
                dc.DrawRectangle(Down(60, 70, 130, 245, 160, 110), null, new Rect(0, 0, 480, 230));
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(35, 40, 70)), null, new Rect(0, 230, 480, 90));
            }
        });
        Assert.False(PhotoCut.Background(png).CanRemove);
        Assert.False(PhotoCut.Remove(png).Removed);
    }

    [Theory]
    [InlineData(238, 226, 208, 196, 172, 142)] // Warm
    [InlineData(120, 160, 205, 70, 105, 150)] // Blue
    [InlineData(90, 92, 98, 30, 31, 34)] // Dark
    public void ABackdropThatGetsDarkerStillIs(byte r, byte g, byte b, byte r2, byte g2, byte b2)
    {
        var png = MakePng(480, 320, dc =>
        {
            dc.DrawRectangle(Down(r, g, b, r2, g2, b2), null, new Rect(0, 0, 480, 320));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(230, 60, 90)), null, new Point(240, 170), 90, 120);
        });
        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        var subject = SafeImage.LoadPng(cut.Png);
        Assert.InRange(subject.PixelWidth, 174, 186);
        Assert.InRange(subject.PixelHeight, 234, 246);
    }

    [Fact]
    public void TheCutNeverGoesThroughTheMiddleOfASoftLight()
    {
        // The border has one colour, but the light behind the subject fades into it: there is no outline to follow.
        var png = MakePng(480, 320, dc =>
        {
            dc.DrawRectangle(new RadialGradientBrush(Color.FromRgb(214, 226, 236), Color.FromRgb(140, 170, 195)) { RadiusX = 0.5, RadiusY = 0.5 }, null, new Rect(0, 0, 480, 320));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(20, 80, 220)), null, new Point(240, 170), 70, 80);
        });
        // By its colour, half of the light would come with it. What comes out is the subject alone.
        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        var alone = SafeImage.LoadPng(cut.Png);
        Assert.InRange(alone.PixelWidth, 136, 148);
        Assert.InRange(alone.PixelHeight, 154, 168);
    }

    /// <summary>Leaves of every colour, and a toy in front of them.</summary>
    private static void Toy(DrawingContext dc)
    {
        var chance = new Random(7);
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(70, 100, 50)), null, new Rect(0, 0, 480, 360));
        for (int i = 0; i < 900; i++)
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb((byte)chance.Next(40, 120), (byte)chance.Next(80, 150), (byte)chance.Next(30, 80))), null, new Point(chance.Next(480), chance.Next(360)), chance.Next(4, 14), chance.Next(3, 9));
        var coat = new SolidColorBrush(Color.FromRgb(236, 120, 40));
        dc.DrawEllipse(coat, null, new Point(240, 240), 78, 92);
        dc.DrawEllipse(coat, null, new Point(240, 120), 62, 56);
        dc.DrawEllipse(coat, null, new Point(188, 76), 20, 24);
        dc.DrawEllipse(coat, null, new Point(292, 76), 20, 24);
        foreach (int x in new[] { 218, 262 }) dc.DrawEllipse(Brushes.Black, null, new Point(x, 112), 8, 10);
        dc.DrawEllipse(Brushes.White, null, new Point(240, 140), 22, 16);
    }

    [Fact]
    public void WhatWasTransparentInsideASubjectIsNotPaintedBlack()
    {
        var hole = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, 480, 360)), new EllipseGeometry(new Point(240, 250), 14, 14));
        var cut = PhotoCut.Remove(MakePng(480, 360, dc => { dc.PushClip(hole); Toy(dc); dc.Pop(); }));
        Assert.True(cut.Removed);
        var px = ReadPixels(cut.Png, out int w, out int h);
        // The feet are on the lower edge of the cut, 82 points below the hole.
        int at = ((h - 82) * w + w / 2) * 4;
        Assert.Equal(0, px[at + 3]);
        Assert.Equal(255, px[at + 40 * 4 + 3]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ALooseLineIsAlreadyWithoutBackground(double thick)
    {
        var line = MakePng(512, 512, dc => dc.DrawLine(new Pen(Brushes.Crimson, thick), new Point(0, 0), new Point(512, 512)));
        var cut = PhotoCut.Remove(line);
        Assert.True(cut.HadTransparency);
        Assert.False(cut.Removed);
    }

    [Fact]
    public void ASubjectComesOutOfAnyBackground()
    {
        var png = MakePng(480, 360, Toy);
        var cut = PhotoCut.Remove(png);
        Assert.True(cut.Removed);
        var toy = SafeImage.LoadPng(cut.Png);
        Assert.InRange(toy.PixelWidth, 146, 176);
        Assert.InRange(toy.PixelHeight, 262, 300);
        Assert.Equal(cut.Png, PhotoCut.Remove(png).Png);
    }

    [Fact]
    public void IsDeterministicAndFastAt512()
    {
        var png = MakePng(512, 512, dc =>
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(242, 240, 236)), null, new Rect(0, 0, 512, 512));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(42, 92, 130)), null, new Point(256, 256), 150, 180);
        });

        // Warm JIT
        _ = PhotoCut.Remove(png);

        var sw = Stopwatch.StartNew();
        var first = PhotoCut.Remove(png);
        sw.Stop();
        var second = PhotoCut.Remove(png);

        Assert.True(first.Removed);
        Assert.Equal(first.Png, second.Png);
        Assert.True(sw.ElapsedMilliseconds < 300, $"Expected < 300 ms for 512px, got {sw.ElapsedMilliseconds} ms");
    }
}
