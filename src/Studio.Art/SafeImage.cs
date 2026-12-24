using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Studio.Art;

public static partial class SafeImage
{
    private const int Max = 4_000_000;
    public static byte[] Import(string file)
    {
        if ((File.GetAttributes(file) & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
            throw new InvalidDataException("Local image required");
        using var s = File.OpenRead(file);
        if (s.Length is < 8 or > Max) throw new InvalidDataException(s.Length < 8 ? "PNG, JPG, ICO, SVG" : "Max. 4 MB");
        var data = new byte[s.Length];
        s.ReadExactly(data);
        using var memory = new MemoryStream(data);
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext == ".svg") return Painter.Png(Svg(memory));
        var opts = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.DelayCreation;
        var cache = BitmapCacheOption.None;
        BitmapDecoder decoder = ext switch
        {
            ".png" => new PngBitmapDecoder(memory, opts, cache),
            ".jpg" or ".jpeg" => new JpegBitmapDecoder(memory, opts, cache),
            ".ico" when BitConverter.ToUInt16(data, 4) is > 0 and <= 32 => new IconBitmapDecoder(memory, opts, cache),
            _ => throw new InvalidDataException("PNG, JPG, ICO, SVG")
        };
        var src = decoder.Frames.MaxBy(f => f.PixelWidth)!;
        if (src.PixelWidth is <= 0 or > 4096 || src.PixelHeight is <= 0 or > 4096 ||
            (long)src.PixelHeight * src.PixelWidth > 12_000_000) throw new InvalidDataException("Max. 4096 px / 12 MP");
        return Painter.Png(Rasterize(dc => dc.DrawImage(src, Fit(src, 512)), 512));
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], BitmapSource> PngCache = new();
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    public static BitmapSource LoadPng(byte[] bytes)
    {
        if (PngCache.TryGetValue(bytes, out var cached)) return cached;
        // The size is only the one that will be decoded if IHDR is the first chunk: the decoder skips the unknown ones before it.
        if (bytes.Length is < 24 or > Max || !bytes.AsSpan(0, 8).SequenceEqual(PngSignature) || !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8) ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16)) is 0 or > 512 ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20)) is 0 or > 512) throw new InvalidDataException("PNG bounds");
        using var s = new MemoryStream(bytes);
        // A frame stays tied to the thread that decoded it, even frozen, and its decoder holds the stream, and so the key of the cache, for ever.
        // Its pixels do neither.
        var frame = new PngBitmapDecoder(s, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
        int stride = (frame.PixelWidth * frame.Format.BitsPerPixel + 7) / 8;
        var pixels = new byte[stride * frame.PixelHeight];
        frame.CopyPixels(pixels, stride, 0);
        var result = BitmapSource.Create(frame.PixelWidth, frame.PixelHeight, frame.DpiX, frame.DpiY, frame.Format, frame.Palette, pixels, stride);
        result.Freeze();
        PngCache.AddOrUpdate(bytes, result);
        return result;
    }

    internal static Rect Fit(BitmapSource src, double size)
    {
        double f = size / Math.Max(src.PixelWidth, src.PixelHeight);
        return new Rect((size - src.PixelWidth * f) / 2, (size - src.PixelHeight * f) / 2, src.PixelWidth * f, src.PixelHeight * f);
    }

    internal static BitmapSource Rasterize(Action<DrawingContext> draw, int size)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) draw(dc);
        var b = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        b.Freeze();
        return b;
    }

    [GeneratedRegex(@"^[MmLlHhVvCcSsQqTtAaZz0-9+., \r\n\t-]+\z", RegexOptions.NonBacktracking)]
    private static partial Regex NumericPath();
    public static Geometry PathGeometry(string path)
    {
        if (path is not { Length: > 0 and <= 8000 } || !NumericPath().IsMatch(path))
            throw new InvalidDataException("Vector path");
        var g = Geometry.Parse(path);
        if (g.Bounds.IsEmpty || Math.Abs(g.Bounds.X) > 8192 || Math.Abs(g.Bounds.Y) > 8192 ||
            g.Bounds.Width > 8192 || g.Bounds.Height > 8192) throw new InvalidDataException("Bounds");
        g.Freeze();
        return g;
    }

    public static string[] Palette(byte[] image)
    {
        var b = new FormatConvertedBitmap(LoadPng(image), PixelFormats.Bgra32, null, 0);
        int w = b.PixelWidth, h = b.PixelHeight;
        int[] pixels = new int[w * h];
        b.CopyPixels(pixels, w * 4, 0);
        // Zero-LINQ 3-bit-per-channel (512-bucket) quantized histogram with adaptive stride (~40x faster)
        int stride = Math.Max(1, Math.Min(w, h) / 64);
        Span<int> counts = stackalloc int[512];
        Span<long> sumR = stackalloc long[512];
        Span<long> sumG = stackalloc long[512];
        Span<long> sumB = stackalloc long[512];
        for (int y = 0; y < h; y += stride)
        {
            int row = y * w;
            for (int x = 0; x < w; x += stride)
            {
                int p = pixels[row + x];
                if (((uint)p >> 24) <= 128) continue;
                int r = (p >> 16) & 255, g = (p >> 8) & 255, bl = p & 255;
                int bucket = ((r >> 5) << 6) | ((g >> 5) << 3) | (bl >> 5);
                counts[bucket]++;
                sumR[bucket] += r;
                sumG[bucket] += g;
                sumB[bucket] += bl;
            }
        }
        var top = new List<(int Count, int Bucket)>(16);
        for (int i = 0; i < 512; i++)
            if (counts[i] > 0) top.Add((counts[i], i));
        top.Sort((a, c) => c.Count.CompareTo(a.Count));
        int take = Math.Min(8, top.Count);
        var result = new string[take];
        for (int i = 0; i < take; i++)
        {
            int idx = top[i].Bucket, n = top[i].Count;
            result[i] = ColorsEx.Hex(Color.FromRgb(
                (byte)Math.Round(sumR[idx] / (double)n),
                (byte)Math.Round(sumG[idx] / (double)n),
                (byte)Math.Round(sumB[idx] / (double)n)));
        }
        return result;
    }
}
