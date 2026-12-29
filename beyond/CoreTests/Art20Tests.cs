using System.Buffers.Binary;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

namespace Studio.CoreTests;

public sealed class Art20Tests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("Cromaleta-art20-").FullName;
    public void Dispose() { try { Directory.Delete(root, true); } catch (DirectoryNotFoundException) { } }

    static void AssertValidPng(byte[] png, int expectedSize)
    {
        Assert.True(png.Length > 100);
        Assert.Equal([137, 80, 78, 71, 13, 10, 26, 10], png[..8]);
        Assert.Equal(expectedSize, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(expectedSize, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
    }

    static int VisiblePixels(BitmapSource bmp)
    {
        var pixels = new byte[bmp.PixelWidth * bmp.PixelHeight * 4];
        bmp.CopyPixels(pixels, bmp.PixelWidth * 4, 0);
        int visible = 0;
        for (int i = 3; i < pixels.Length; i += 4)
            if (pixels[i] > 20) visible++;
        return visible;
    }

    [Fact]
    public void ClassicMatterAndStickerDesignsRenderVisibly()
    {
        var classic = Catalog.All[0];
        var classicBmp = Painter.Draw(classic, 256);
        Assert.True(VisiblePixels(classicBmp) > 5_000);
        AssertValidPng(Painter.Png(classicBmp), 256);
        Assert.True(Painter.Ico(classic).Length > 10_000);

        foreach (var matter in Enum.GetValues<Matter>())
        {
            var lit = classic with { Matter = matter };
            Assert.True(Relief.Handles(lit));
            var bmp = Painter.Draw(lit, 128);
            Assert.True(VisiblePixels(bmp) > 1_000, $"Matter {matter} drew empty");
        }

        var sticker = StickerStack.Stuck(new Design { Symbol = "tabler-rocket", Shape = Shape.Native, Paper = false });
        var stickerBmp = Painter.Draw(sticker, 256);
        Assert.True(VisiblePixels(stickerBmp) > 5_000);
        AssertValidPng(Painter.Png(stickerBmp), 256);
    }

    [Fact]
    public void GenomePhraseOutfitAndRingsRunOffline()
    {
        var child = Breeding.Cross(Catalog.All[0], Catalog.All[1], 42);
        Assert.True(VisiblePixels(Painter.Draw(child, 128)) > 1_000);

        var phrase = Phrase.Read("cuero azul fotos", Catalog.All[0]);
        Assert.Equal(Matter.Leather, phrase.Design.Matter);
        Assert.True(VisiblePixels(Painter.Draw(phrase.Design, 128)) > 1_000);

        var outfit = Outfit.Dress(new FolderInput("Música", "Música"), FolderStyle.All[0]);
        Assert.True(outfit.Changed);
        Assert.True(VisiblePixels(Painter.Draw(outfit.Design, 128)) > 1_000);

        var folder = Directory.CreateDirectory(Path.Combine(root, "story")).FullName;
        File.WriteAllText(Path.Combine(folder, "a.txt"), "hello");
        var story = FolderStory.Read(folder, TestContext.Current.CancellationToken);
        var ringData = new RingData([.. story.Periods.Select(p => new RingPeriod(p.Files, p.Bytes))], story.Bytes, story.Files);
        var dressed = Rings.Dress(Catalog.All[0], ringData);
        Assert.True(dressed.Applied);
        Assert.True(VisiblePixels(Painter.Draw(dressed.Design, 128)) > 1_000);
    }

    [Fact]
    public void PhotoImportCutAndStickerWorkOnLinux()
    {
        // Solid white backdrop with a red square subject in the middle.
        const int side = 128;
        var pixels = new byte[side * side * 4];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int i = (y * side + x) * 4;
                bool subject = x is >= 32 and < 96 && y is >= 32 and < 96;
                pixels[i] = subject ? (byte)30 : (byte)255;
                pixels[i + 1] = subject ? (byte)40 : (byte)255;
                pixels[i + 2] = subject ? (byte)220 : (byte)255;
                pixels[i + 3] = 255;
            }
        var raw = Painter.Png(BitmapSource.Create(side, side, 96, 96, PixelFormats.Pbgra32, null, pixels, side * 4));
        var file = Path.Combine(root, "photo.png");
        File.WriteAllBytes(file, raw);

        var imported = PhotoImport.Read(file);
        var cut = PhotoCut.Remove(imported);
        Assert.True(cut.Removed);
        var sticker = PhotoSticker.Draw(cut.Png, 128);
        Assert.True(VisiblePixels(sticker) > 1_000);
    }

    /// <summary>A profile whose first channel is the green of sRGB and whose second one is its red, so that nobody can miss whether it is used.</summary>
    static byte[] CrossedProfile()
    {
        static byte[] Four(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        static byte[] Xyz(double x, double y, double z) => [.. "XYZ "u8, 0, 0, 0, 0, .. Four((int)(x * 65536)), .. Four((int)(y * 65536)), .. Four((int)(z * 65536))];
        byte[] curve = [.. "curv"u8, 0, 0, 0, 0, 0, 0, 0, 1, 2, 51, 0, 0];
        var tags = new (string Name, byte[] Data)[]
        {
            ("wtpt", Xyz(.9642, 1, .8249)), ("rXYZ", Xyz(.3851, .7169, .0971)), ("gXYZ", Xyz(.4361, .2225, .0139)), ("bXYZ", Xyz(.1431, .0606, .7141)),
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
        (head[8], head[9]) = (2, 0x10);
        "mntrRGB XYZ "u8.CopyTo(head.AsSpan(12));
        "acsp"u8.CopyTo(head.AsSpan(36));
        Xyz(.9642, 1, .8249)[8..].CopyTo(head, 68);
        return [.. head, .. table, .. body];
    }

    /// <summary>The same PNG with a profile, which goes right after its header.</summary>
    static byte[] WithProfile(byte[] png, byte[] profile)
    {
        using var packed = new MemoryStream();
        using (var zip = new System.IO.Compression.ZLibStream(packed, System.IO.Compression.CompressionLevel.Fastest, true)) zip.Write(profile);
        byte[] chunk = [.. "iCCP"u8, .. "Crossed"u8, 0, 0, .. packed.ToArray()];
        uint crc = 0xFFFFFFFF;
        foreach (byte b in chunk) { crc ^= b; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ crc >> 1 : crc >> 1; }
        crc = ~crc;
        static byte[] Four(uint v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        return [.. png[..33], .. Four((uint)chunk.Length - 4), .. chunk, .. Four(crc), .. png[33..]];
    }

    [Fact]
    public void TheColoursOfAPhotoAreTheOnesThatItsProfileSays()
    {
        var pixels = new byte[200 * 100 * 4];
        for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (40, 60, 210, 255);
        var plain = Painter.Png(BitmapSource.Create(200, 100, 96, 96, PixelFormats.Bgra32, null, pixels, 800));
        (byte Green, byte Red) Read(byte[] png)
        {
            var file = Path.Combine(root, Guid.NewGuid().ToString("N") + ".png");
            File.WriteAllBytes(file, png);
            var read = new FormatConvertedBitmap(SafeImage.LoadPng(PhotoImport.Read(file)), PixelFormats.Bgra32, null, 0);
            var all = new byte[read.PixelWidth * read.PixelHeight * 4];
            read.CopyPixels(all, read.PixelWidth * 4, 0);
            int at = (read.PixelHeight / 2 * read.PixelWidth + read.PixelWidth / 2) * 4;
            return (all[at + 1], all[at + 2]);
        }
        var usual = Read(plain);
        Assert.True(usual.Red > 200 && usual.Green < 70, usual.ToString());
        var crossed = Read(WithProfile(plain, CrossedProfile()));
        Assert.True(crossed.Green > 170 && crossed.Red < 110, crossed.ToString());
    }

    [Fact]
    public void SegoeColorEmojiFailsCleanlyOnLinux()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has Segoe UI Emoji");
        Assert.Null(Emoji.In("😀"));
        Assert.Null(Emoji.Draw("😀", 64));
        Assert.Null(Emoji.Sticker("😀", new Placement()));
    }
}
