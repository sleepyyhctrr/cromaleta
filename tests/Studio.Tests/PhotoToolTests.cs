using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhotoToolTests
{
    private static BitmapSource Paint(int w, int h, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) draw(dc);
        var made = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        made.Render(v);
        made.Freeze();
        return made;
    }

    private static Brush Colour(byte r, byte g, byte b) => new SolidColorBrush(Color.FromRgb(r, g, b));

    private static byte[] Mark(Point at) => Painter.Png(Paint(512, 512, dc =>
    {
        dc.DrawRectangle(Colour(120, 124, 128), null, new Rect(0, 0, 512, 512));
        dc.DrawEllipse(Colour(230, 10, 10), null, at, 22, 22);
    }));

    /// <summary>The middle of the mark as it is seen on the folder, in the units of a design.</summary>
    private static Point Seen(Design d, Placement at)
    {
        var positions = d.Positions.ToArray();
        positions[(int)Layer.Image] = at;
        var picture = Painter.Draw(d with { Positions = positions }, 512);
        var px = new byte[512 * 512 * 4];
        picture.CopyPixels(px, 2048, 0);
        double x = 0, y = 0, n = 0;
        for (int i = 0; i < 512 * 512; i++)
            if (px[i * 4 + 2] > 170 && px[i * 4 + 1] < 60 && px[i * 4] < 60) { x += i % 512; y += i / 512; n++; }
        Assert.True(n > 200, "The mark is not seen");
        return new Point((x / n + .5) / 2, (y / n + .5) / 2);
    }

    private static Design Bare(Shape shape) => Catalog.All[0] with
    {
        Shape = shape, Color = "#808080", End = "#808080", Middle = null, Finish = Finish.Matte, Light = 0, Shadow = 0, Texture = Texture.Smooth, Positions = [new(Visible: false), new(), new(), new()]
    };

    // Four of them are drawn larger than they are measured. The picture goes with the pointer on all of them.
    [Theory]
    [InlineData(Shape.Classic)]
    [InlineData(Shape.Soft)]
    [InlineData(Shape.Cut)]
    [InlineData(Shape.Card)]
    [InlineData(Shape.Native)]
    [InlineData(Shape.Minimal)]
    [InlineData(Shape.Notebook)]
    public void ThePictureGoesExactlyWithThePointer(Shape shape)
    {
        var d = Photo.Put(Bare(shape), Mark(new Point(256, 256)), PhotoFrameMode.Fill);
        var near = Photo.Slide(d, new Placement(), 0, 0, 2);
        var from = Seen(d, near);
        var moved = MainWindow.Slid(d, near, new Vector(24, -15));
        var to = Seen(d, moved);
        Assert.InRange(to.X - from.X, 23.4, 24.6);
        Assert.InRange(to.Y - from.Y, -15.6, -14.4);

        // The wheel brings nearer what is under the pointer, without moving it.
        var closer = MainWindow.Nearer(d, moved, 1.25, to);
        Assert.Equal(2.5, closer.Scale, 6);
        var still = Seen(d, closer);
        Assert.InRange(still.X - to.X, -.6, .6);
        Assert.InRange(still.Y - to.Y, -.6, .6);
    }

    [Fact]
    public void WhateverIsPulledTheFrontOfEveryShapeIsFull()
    {
        var png = Mark(new Point(60, 60));
        foreach (var shape in Enum.GetValues<Shape>())
        {
            var d = Photo.Put(Bare(shape), png, PhotoFrameMode.Fill);
            foreach (var by in new[] { new Vector(900, 900), new Vector(-900, 300), new Vector(0, -900) })
            {
                var p = MainWindow.Slid(d, MainWindow.Nearer(d, d.Positions[2], 1.4, new Point(200, 120)), by);
                Assert.Equal(p, MainWindow.Slid(d, p, by));
                Assert.InRange(p.Scale, 1, 3);
            }
        }
    }

    [Fact]
    public void EachPictureGoesFirstAsItSuitsItBest()
    {
        void Thing(DrawingContext dc) => dc.DrawRoundedRectangle(Colour(200, 90, 50), null, new Rect(150, 60, 180, 320), 60, 60);
        var alone = new Snap(MainWindow.KeepPhoto(Paint(480, 400, Thing)));
        Assert.Equal((Worn.Rising, true, true), (alone.Best, alone.Loose, alone.Cut == null));

        var wall = new Snap(MainWindow.KeepPhoto(Paint(480, 400, dc => { dc.DrawRectangle(Colour(228, 232, 234), null, new Rect(0, 0, 480, 400)); Thing(dc); })));
        Assert.Equal((Worn.Rising, false, true), (wall.Best, wall.Loose, wall.Cut != null));
        Assert.NotEqual(wall.AsSticker(true).Picture, wall.AsSticker(false).Picture);
        Assert.All(new[] { wall.Whole, wall.Cut!, wall.AsSticker(true).Picture!, wall.AsSticker(false).Picture! }, bytes => Assert.Same(wall, Snap.Of(bytes)));

        // A page and a scene have nothing to be cut out. They go over the front, and can rise whole, with the corners and the edge of a print.
        var page = new Snap(MainWindow.KeepPhoto(Paint(400, 500, dc =>
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 400, 500));
            for (int i = 0; i < 14; i++)
                dc.DrawText(new FormattedText("Una lista de cosas por hacer", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 20, Brushes.Black, 1), new Point(50, 50 + i * 28));
        })));
        Assert.Equal(Worn.Front, page.Best);

        // A landscape is all of it background.
        var scene = new Snap(MainWindow.KeepPhoto(Paint(480, 320, dc =>
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(120, 170, 225), Color.FromRgb(225, 232, 236), 90), null, new Rect(0, 0, 480, 200));
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(50, 110, 140), Color.FromRgb(90, 150, 165), 90), null, new Rect(0, 170, 480, 90));
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(222, 202, 160), Color.FromRgb(200, 176, 130), 90), null, new Rect(0, 250, 480, 70));
        })));
        Assert.Equal((Worn.Front, true), (scene.Best, scene.Cut == null));
        Assert.Same(scene.Print, scene.Risen);
        var print = SafeImage.LoadPng(scene.Print!);
        var px = new byte[4];
        print.CopyPixels(new Int32Rect(0, 0, 1, 1), px, 4, 0);
        Assert.InRange(px[3], 0, 90);
        print.CopyPixels(new Int32Rect(print.PixelWidth / 2, 8, 1, 1), px, 4, 0);
        Assert.Equal([255, 255, 255, 255], px);
    }

    [Fact]
    public void WhatIsPastedIsKeptSmallTightAndWithWhatWasTransparent()
    {
        // Windows copies the screen with a transparency that nobody filled in.
        var screen = new byte[900 * 300 * 4];
        for (int i = 0; i < screen.Length; i += 4) (screen[i], screen[i + 1], screen[i + 2]) = (40, 90, 200);
        var kept = SafeImage.LoadPng(MainWindow.KeepPhoto(BitmapSource.Create(900, 300, 96, 96, PixelFormats.Bgra32, null, screen, 3600)));
        Assert.Equal((512, 171), (kept.PixelWidth, kept.PixelHeight));
        var px = new byte[4];
        kept.CopyPixels(new Int32Rect(200, 80, 1, 1), px, 4, 0);
        Assert.Equal([40, 90, 200, 255], px);

        var loose = SafeImage.LoadPng(MainWindow.KeepPhoto(Paint(300, 200, dc => dc.DrawRectangle(Colour(10, 120, 60), null, new Rect(100, 50, 80, 60)))));
        Assert.Equal((80, 60), (loose.PixelWidth, loose.PixelHeight));
        Assert.Equal("Transparent image", Assert.Throws<InvalidDataException>(() => MainWindow.KeepPhoto(Paint(50, 50, _ => { }))).Message);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(512, 1)]
    [InlineData(1, 512)]
    [InlineData(5, 7)]
    public void EvenTheSmallestPictureCanBeWornInTheThreeWays(int w, int h)
    {
        var snap = new Snap(MainWindow.KeepPhoto(Paint(w, h, dc => dc.DrawRectangle(Colour(200, 60, 40), null, new Rect(0, 0, w, h)))));
        foreach (var d in new[]
        {
            Photo.Put(Bare(Shape.Classic), snap.Whole, PhotoFrameMode.Fill), Photo.Put(Bare(Shape.Classic), snap.Risen, PhotoFrameMode.PopOut),
            Bare(Shape.Classic) with { Stickers = [snap.AsSticker(false)] }
        })
        {
            d.Validate();
            Painter.Draw(d, 64);
        }
    }
}
