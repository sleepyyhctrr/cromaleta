using Studio.Lumen;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhotoStickerTests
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

    [Fact]
    public void UsesWhiteBorderForDarkImageAndDarkBorderForBrightImage()
    {
        var dark = MakePng(128, 128, dc =>
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(40, 52, 84)), null, new Point(64, 64), 40, 40));
        var bright = MakePng(128, 128, dc =>
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(245, 240, 210)), null, new Point(64, 64), 40, 40));

        Assert.Equal(Colors.White, PhotoSticker.BorderColor(dark));
        Assert.Equal(Color.FromRgb(32, 32, 38), PhotoSticker.BorderColor(bright));
    }

    [Fact]
    public void OpaqueRectangleGetsSoftRoundedStickerCorners()
    {
        var rectPng = MakePng(200, 140, dc =>
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(56, 86, 120)), null, new Rect(0, 0, 200, 140)));

        var sticker = PhotoSticker.Draw(rectPng, 128);
        Assert.Equal(128, sticker.PixelWidth);
        Assert.Equal(128, sticker.PixelHeight);

        var px = new byte[128 * 128 * 4];
        sticker.CopyPixels(px, 128 * 4, 0);
        // Far outer corners remain transparent
        Assert.Equal(0, px[3]);
        Assert.Equal(0, px[(127) * 4 + 3]);
    }

    [Theory]
    [InlineData(32)]
    [InlineData(48)]
    [InlineData(64)]
    [InlineData(128)]
    [InlineData(256)]
    public void RendersCrisplyAtAllIconSizesAndCachesByContent(int size)
    {
        var png = MakePng(160, 160, dc =>
        {
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(180, 72, 62)), null, new Point(80, 80), 50, 50);
            // Tiny interior pinhole that should be closed cleanly by the sticker border
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(78, 78, 3, 3));
        });

        var first = PhotoSticker.Draw(png, size);
        var copy = (byte[])png.Clone();
        var second = PhotoSticker.Draw(copy, size);

        Assert.Equal(size, first.PixelWidth);
        Assert.Equal(size, first.PixelHeight);
        Assert.Same(first, second); // Content-hashed cache hit!
    }

    [Fact]
    public void WhatOneThreadHasReadAnotherCanPaint()
    {
        var px = new byte[90 * 60 * 4]; for (int i = 0; i < px.Length; i++) px[i] = (byte)(i % 4 == 3 ? 255 : i * 7);
        byte[] png = Painter.Png(BitmapSource.Create(90, 60, 96, 96, PixelFormats.Bgra32, null, px, 90 * 4));
        static void On(Action act)
        {
            Exception? bad = null;
            var thread = new Thread(() => { try { act(); } catch (Exception ex) { bad = ex; } }); thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
            if (bad != null) throw new InvalidOperationException(bad.Message, bad);
        }
        var sticker = new Sticker("spark", "#FFFFFF", new(0, 0, .8)) { Picture = png };
        var design = Catalog.All[4] with { Matter = Matter.Leather, Stickers = [sticker], Image = png, CoverArt = true };
        On(() => design.Validate());
        On(() => Painter.Draw(design, 96));
        On(() => Painter.Draw(design, 200));
    }
}
