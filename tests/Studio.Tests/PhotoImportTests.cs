using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhotoImportTests
{
    private static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cromaleta-photo-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static byte[] MakePng(int w, int h, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) draw(dc);
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(v);
        rtb.Freeze();
        return Painter.Png(rtb);
    }

    private static byte[] MakeJpeg(int w, int h, Color color, ushort orientation = 1)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
            dc.DrawRectangle(new SolidColorBrush(color), null, new Rect(0, 0, w, h));
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(v);
        rtb.Freeze();

        var meta = new BitmapMetadata("jpg");
        if (orientation != 1)
            meta.SetQuery("/app1/ifd/{ushort=274}", orientation);

        var encoder = new JpegBitmapEncoder { QualityLevel = 92 };
        encoder.Frames.Add(BitmapFrame.Create(rtb, null, meta, null));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    private static byte[] MakeBmp(int w, int h, Color color)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
            dc.DrawRectangle(new SolidColorBrush(color), null, new Rect(0, 0, w, h));
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(v);
        rtb.Freeze();

        var encoder = new BmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    [Fact]
    public void ReadsAndTrimsTransparentSilhouetteWithin512Bounds()
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, "silhouette.png");
            var png = MakePng(600, 400, dc =>
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(40, 120, 200)), null, new Point(300, 200), 80, 50));
            File.WriteAllBytes(file, png);

            var imported = PhotoImport.Read(file);
            var bmp = SafeImage.LoadPng(imported);

            Assert.InRange(bmp.PixelWidth, 140, 175);
            Assert.InRange(bmp.PixelHeight, 90, 115);
            Assert.True(bmp.PixelWidth > bmp.PixelHeight);

            var pixels = new byte[bmp.PixelWidth * bmp.PixelHeight * 4];
            bmp.CopyPixels(pixels, bmp.PixelWidth * 4, 0);
            Assert.Equal(0, pixels[3]); // Corner remains transparent
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ScalesOversizedImageDownTo512AndReadsBmp()
    {
        var dir = TempDir();
        try
        {
            var bmpFile = Path.Combine(dir, "wide.bmp");
            File.WriteAllBytes(bmpFile, MakeBmp(1200, 600, Color.FromRgb(70, 90, 110)));

            var imported = PhotoImport.Read(bmpFile);
            var loaded = SafeImage.LoadPng(imported);
            Assert.Equal(512, loaded.PixelWidth);
            Assert.Equal(256, loaded.PixelHeight);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(6, 400, 200, 200, 400)] // Rotated 90° CW -> portrait
    [InlineData(8, 300, 150, 150, 300)] // Rotated 90° CCW -> portrait
    [InlineData(3, 300, 150, 300, 150)] // Rotated 180° -> landscape
    public void RespectsExifOrientationForLandscapeAndPortrait(ushort orientation, int srcW, int srcH, int expW, int expH)
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, $"exif_{orientation}.jpg");
            File.WriteAllBytes(file, MakeJpeg(srcW, srcH, Color.FromRgb(120, 80, 60), orientation));

            var imported = PhotoImport.Read(file);
            var bmp = SafeImage.LoadPng(imported);
            Assert.Equal(expW, bmp.PixelWidth);
            Assert.Equal(expH, bmp.PixelHeight);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void HandlesSinglePixelImage()
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, "one.png");
            File.WriteAllBytes(file, MakePng(1, 1, dc =>
                dc.DrawRectangle(Brushes.Coral, null, new Rect(0, 0, 1, 1))));

            var imported = PhotoImport.Read(file);
            var bmp = SafeImage.LoadPng(imported);
            Assert.Equal(1, bmp.PixelWidth);
            Assert.Equal(1, bmp.PixelHeight);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void RejectsFullyTransparentAndCorruptedAndUnsupportedFiles()
    {
        var dir = TempDir();
        try
        {
            var empty = Path.Combine(dir, "empty.png");
            File.WriteAllBytes(empty, MakePng(64, 64, _ => { }));
            var exEmpty = Assert.Throws<InvalidDataException>(() => PhotoImport.Read(empty));
            Assert.NotEqual(exEmpty.Message, UiLanguage.Spanish.Error(exEmpty.Message));

            var corrupt = Path.Combine(dir, "bad.png");
            File.WriteAllBytes(corrupt, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);
            var exBad = Assert.Throws<InvalidDataException>(() => PhotoImport.Read(corrupt));
            Assert.NotEqual(exBad.Message, UiLanguage.Spanish.Error(exBad.Message));

            var badExt = Path.Combine(dir, "note.txt");
            File.WriteAllText(badExt, "hello world");
            var exExt = Assert.Throws<InvalidDataException>(() => PhotoImport.Read(badExt));
            Assert.NotEqual(exExt.Message, UiLanguage.Spanish.Error(exExt.Message));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void APhotoOfAPhoneThatWindowsCannotOpenIsNotCalledDamaged()
    {
        string folder = Directory.CreateTempSubdirectory("Cromaleta-heic-").FullName;
        try
        {
            string phone = Path.Combine(folder, "IMG_0001.HEIC"), torn = Path.Combine(folder, "rota.heic");
            File.WriteAllBytes(phone, [0, 0, 0, 24, .. "ftypheic"u8, .. new byte[200]]);
            File.WriteAllBytes(torn, new byte[200]);
            Assert.Equal("HEIC extension", Assert.Throws<InvalidDataException>(() => PhotoImport.Read(phone)).Message);
            Assert.Equal("PNG, JPG, ICO, SVG", Assert.Throws<InvalidDataException>(() => PhotoImport.Read(torn)).Message);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void APhotoOfAPhoneWithAnotherNameIsNotCalledDamagedEither()
    {
        string folder = TempDir();
        try
        {
            string phone = Path.Combine(folder, "IMG_0002.jpg"), video = Path.Combine(folder, "video.jpg");
            File.WriteAllBytes(phone, [0, 0, 0, 24, .. "ftypheic"u8, .. new byte[200]]);
            File.WriteAllBytes(video, [0, 0, 0, 24, .. "ftypisom"u8, .. new byte[200]]);
            Assert.Equal("HEIC extension", Assert.Throws<InvalidDataException>(() => PhotoImport.Read(phone)).Message);
            Assert.Equal("PNG, JPG, ICO, SVG", Assert.Throws<InvalidDataException>(() => PhotoImport.Read(video)).Message);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Theory]
    [InlineData(6000, 2)]
    [InlineData(2, 6000)]
    [InlineData(1, 1500)]
    [InlineData(20000, 1)]
    public void AStripOfOnePixelIsStillAPicture(int w, int h)
    {
        string folder = TempDir();
        try
        {
            var file = Path.Combine(folder, "strip.png");
            var pixels = new byte[w * h * 3];
            Array.Fill(pixels, (byte)90);
            File.WriteAllBytes(file, Painter.Png(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr24, null, pixels, w * 3)));
            var bmp = SafeImage.LoadPng(PhotoImport.Read(file));
            Assert.Equal((w > h ? 512 : 1, w > h ? 1 : 512), (bmp.PixelWidth, bmp.PixelHeight));
        }
        finally { Directory.Delete(folder, true); }
    }

    /// <summary>A profile whose first channel is the green of sRGB and whose second one is its red, so that nobody can miss whether it is used.</summary>
    private static byte[] CrossedProfile()
    {
        static byte[] Four(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        static byte[] Xyz(double x, double y, double z) => [.. "XYZ "u8, 0, 0, 0, 0, .. Four((int)(x * 65536)), .. Four((int)(y * 65536)), .. Four((int)(z * 65536))];
        byte[] curve = [.. "curv"u8, 0, 0, 0, 0, 0, 0, 0, 1, 2, 51, 0, 0];
        byte[] name = [.. "desc"u8, 0, 0, 0, 0, 0, 0, 0, 8, .. "Crossed"u8, .. new byte[1 + 78 + 3]];
        byte[] rights = [.. "text"u8, 0, 0, 0, 0, .. "None"u8, 0, 0, 0, 0];
        var tags = new (string Name, byte[] Data)[]
        {
            ("desc", name), ("cprt", rights), ("wtpt", Xyz(.9642, 1, .8249)),
            ("rXYZ", Xyz(.3851, .7169, .0971)), ("gXYZ", Xyz(.4361, .2225, .0139)), ("bXYZ", Xyz(.1431, .0606, .7141)),
            ("rTRC", curve), ("gTRC", curve), ("bTRC", curve)
        };
        var table = new List<byte>(Four(tags.Length));
        var body = new List<byte>();
        int start = 128 + 4 + tags.Length * 12;
        foreach (var (tag, data) in tags)
        {
            table.AddRange(System.Text.Encoding.ASCII.GetBytes(tag));
            table.AddRange(Four(start + body.Count)); table.AddRange(Four(data.Length));
            body.AddRange(data);
            while (body.Count % 4 != 0) body.Add(0);
        }
        var head = new byte[128];
        Four(start + body.Count).CopyTo(head, 0);
        head[8] = 2; head[9] = 0x10;
        "mntrRGB XYZ "u8.CopyTo(head.AsSpan(12));
        Four(0x07E80001).CopyTo(head, 24); head[29] = 1;
        "acsp"u8.CopyTo(head.AsSpan(36));
        Xyz(.9642, 1, .8249)[8..].CopyTo(head, 68);
        return [.. head, .. table, .. body];
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void SaveWithProfile(BitmapSource picture, string profile, string file)
    {
        BitmapEncoder encoder = file.EndsWith(".jpg") ? new JpegBitmapEncoder { QualityLevel = 95 } : new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture, null, null, new([new ColorContext(new Uri(profile))])));
        using var to = File.Create(file);
        encoder.Save(to);
    }

    [Theory]
    [InlineData(".jpg")]
    [InlineData(".png")]
    public void TheColoursOfAPhotoAreTheOnesThatItsProfileSays(string kind)
    {
        string folder = TempDir();
        try
        {
            var profile = Path.Combine(folder, "crossed.icc");
            File.WriteAllBytes(profile, CrossedProfile());
            // Its right half lets half of what is behind be seen, where the kind of file can say so.
            var pixels = new byte[1400 * 700 * 4];
            for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (40, 60, 210, i / 4 % 1400 < 700 ? (byte)255 : (byte)128);
            var picture = BitmapSource.Create(1400, 700, 96, 96, PixelFormats.Bgra32, null, pixels, 5600);
            var file = Path.Combine(folder, "photo" + kind);
            SaveWithProfile(picture, profile, file);
            // Windows keeps the profile open until nobody has it.
            GC.Collect();
            GC.WaitForPendingFinalizers();

            var read = SafeImage.LoadPng(PhotoImport.Read(file));
            Assert.Equal((512, 256), (read.PixelWidth, read.PixelHeight));
            var px = new byte[4];
            new FormatConvertedBitmap(read, PixelFormats.Bgra32, null, 0).CopyPixels(new Int32Rect(200, 100, 1, 1), px, 4, 0);
            Assert.True(px[1] > 170 && px[2] < 110, $"B {px[0]} G {px[1]} R {px[2]}");
            Assert.Equal(255, px[3]);
            new FormatConvertedBitmap(read, PixelFormats.Bgra32, null, 0).CopyPixels(new Int32Rect(400, 100, 1, 1), px, 4, 0);
            Assert.True(px[1] > 170 && px[2] < 110, $"B {px[0]} G {px[1]} R {px[2]}");
            Assert.InRange(px[3], kind == ".png" ? 126 : 255, kind == ".png" ? 130 : 255);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void WhateverIsBrokenInAFileItIsSaidAndNothingElseFails()
    {
        string folder = TempDir();
        try
        {
            var noise = new byte[160 * 120 * 4];
            new Random(3).NextBytes(noise);
            var picture = BitmapSource.Create(160, 120, 96, 96, PixelFormats.Bgra32, null, noise, 640);
            byte[] Encoded(BitmapEncoder encoder) { encoder.Frames.Add(BitmapFrame.Create(picture)); using var to = new MemoryStream(); encoder.Save(to); return to.ToArray(); }
            var chance = new Random(11);
            foreach (var (kind, whole) in new[] { (".png", Encoded(new PngBitmapEncoder())), (".jpg", Encoded(new JpegBitmapEncoder())), (".bmp", Encoded(new BmpBitmapEncoder())) })
                for (int i = 0; i < 150; i++)
                {
                    var bytes = i % 5 == 0 ? whole[..chance.Next(8, whole.Length)] : (byte[])whole.Clone();
                    for (int n = i % 5; n > 0; n--) bytes[chance.Next(i % 2 == 0 ? Math.Min(bytes.Length, 90) : bytes.Length)] = (byte)chance.Next(256);
                    var file = Path.Combine(folder, i + kind);
                    File.WriteAllBytes(file, bytes);
                    try { SafeImage.LoadPng(PhotoImport.Read(file)); }
                    catch (InvalidDataException) { }
                    catch (Exception ex) { Assert.Fail($"{kind} {i}: {ex.GetType().Name} {ex.Message} {ex.StackTrace}"); }
                }
        }
        finally { Directory.Delete(folder, true); }
    }
}
