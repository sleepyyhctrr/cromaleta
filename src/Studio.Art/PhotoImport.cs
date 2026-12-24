using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>Reads a user photograph safely, respects EXIF orientation, preserves transparency,
/// trims empty margins, and encodes a PNG within <see cref="SafeImage.LoadPng"/> limits.</summary>
public static class PhotoImport
{
    public const int MaxBytes = 40_000_000;
    public const int MaxSide = 20_000;
    public const long MaxPixels = 120_000_000;
    public const int OutputMaxSide = 512;
    private const int DecodeTarget = 1024;
    private const FileAttributes DisallowedAttributes =
        FileAttributes.ReparsePoint | FileAttributes.Offline |
        (FileAttributes)0x00040000 | // FILE_ATTRIBUTE_RECALL_ON_OPEN
        (FileAttributes)0x00400000;  // FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS

    public static byte[] Read(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp" or ".heic" or ".heif" or ".avif"))
            throw new InvalidDataException("PNG, JPG, ICO, SVG");

        var attrs = File.GetAttributes(file);
        if ((attrs & DisallowedAttributes) != 0)
            throw new InvalidDataException("Local image required");

        using var stream = File.OpenRead(file);
        if (stream.Length is < 8 or > MaxBytes)
            throw new InvalidDataException(stream.Length > MaxBytes ? "Max. 40 MB" : "PNG, JPG, ICO, SVG");

        return TrimAndEncode(Decode(stream, ext is ".heic" or ".heif" or ".avif"));
    }

    /// <summary>Reads an encoded picture within the limits, small, standing up and with the colours that its profile says.</summary>
    public static BitmapSource Decode(Stream stream, bool phone = false)
    {
        try
        {
            stream.Position = 0;
            var head = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.DelayCreation,
                BitmapCacheOption.None);

            if (head.Frames.Count == 0)
                throw new InvalidDataException("PNG, JPG, ICO, SVG");

            var frame = head.Frames[0];
            int width = frame.PixelWidth, height = frame.PixelHeight;
            if (width is <= 0 or > MaxSide || height is <= 0 or > MaxSide || (long)width * height > MaxPixels)
                throw new InvalidDataException("Max. 20000 px / 120 MP");

            var orientation = ReadOrientation(frame);
            var profile = ReadProfile(frame);

            stream.Position = 0;
            var small = new BitmapImage();
            small.BeginInit();
            small.CacheOption = BitmapCacheOption.OnLoad;
            small.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            small.StreamSource = stream;
            if (width >= height)
                small.DecodePixelWidth = Math.Min(width, DecodeTarget);
            else
                small.DecodePixelHeight = Math.Min(height, DecodeTarget);
            small.EndInit();
            small.Freeze();

            var coloured = profile == null ? small : Coloured(small, profile);
            if (orientation == null) return coloured;
            var standing = new TransformedBitmap(coloured, orientation);
            standing.Freeze();
            return standing;
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception ex) when (IsDecodeError(ex))
        {
            throw Unreadable(ex);
        }

        // Windows reads these with an extension of its own, which some computers do not have. The file is a good one when it says what it is,
        // also under the name of another kind, which is how some programs send them.
        InvalidDataException Unreadable(Exception ex)
        {
            Span<byte> start = stackalloc byte[12];
            stream.Position = 0;
            bool named = stream.ReadAtLeast(start, 12, false) == 12 && start[4..8].SequenceEqual("ftyp"u8) &&
                (phone || System.Text.Encoding.ASCII.GetString(start[8..]) is "heic" or "heix" or "heim" or "heis" or "mif1" or "avif");
            return new(named ? "HEIC extension" : "PNG, JPG, ICO, SVG", ex);
        }
    }

    // What a design keeps has no profile: its numbers are those of sRGB. Without this, a photo with the wide colours of a phone looks faded.
    private static ColorContext? ReadProfile(BitmapFrame frame)
    {
        try
        {
            if (frame.ColorContexts is not [var profile, ..]) return null;
            using var from = profile.OpenProfileStream();
            using var copy = new MemoryStream();
            from.CopyTo(copy);
            var bytes = copy.ToArray();
            // Those of a printer or of greys are already read as colours of the screen, and sRGB has nothing to change.
            return bytes.Length >= 128 && bytes.AsSpan(16, 4).SequenceEqual("RGB "u8) &&
                bytes.AsSpan().IndexOf("sRGB"u8) < 0 && bytes.AsSpan().IndexOf("s\0R\0G\0B"u8) < 0 ? profile : null;
        }
        catch (Exception ex) when (IsDecodeError(ex) || ex is NullReferenceException or UnauthorizedAccessException) { return null; }
    }

    private static BitmapSource Coloured(BitmapSource source, ColorContext profile)
    {
        try
        {
            var flat = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            // It is worked out here: a broken profile fails now, and the photo goes on with the colours it had.
            var made = new CachedBitmap(new ColorConvertedBitmap(flat, profile, new ColorContext(PixelFormats.Bgra32), PixelFormats.Bgra32), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            made.Freeze();
            return made;
        }
        catch (Exception ex) when (IsDecodeError(ex)) { return source; }
    }

    /// <summary>Trims fully transparent margins and scales down to <see cref="OutputMaxSide"/>.</summary>
    internal static byte[] TrimAndEncode(BitmapSource source)
    {
        int w = source.PixelWidth;
        int h = source.PixelHeight;
        if (w <= 0 || h <= 0)
            throw new InvalidDataException("PNG bounds");

        var pbgra = source.Format == PixelFormats.Pbgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        int stride = w * 4;
        var pixels = new byte[stride * h];
        pbgra.CopyPixels(pixels, stride, 0);

        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            int row = y * stride;
            for (int x = 0; x < w; x++)
            {
                if (pixels[row + x * 4 + 3] == 0) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < minX || maxY < minY)
            throw new InvalidDataException("Transparent image");

        int cropW = maxX - minX + 1;
        int cropH = maxY - minY + 1;

        BitmapSource cropped;
        if (minX == 0 && minY == 0 && cropW == w && cropH == h)
        {
            cropped = pbgra;
        }
        else
        {
            var cb = new CroppedBitmap(pbgra, new Int32Rect(minX, minY, cropW, cropH));
            cb.Freeze();
            cropped = cb;
        }

        int maxDim = Math.Max(cropW, cropH);
        int outW, outH;
        BitmapSource finalBitmap;
        if (maxDim > OutputMaxSide)
        {
            double scale = (double)OutputMaxSide / maxDim;
            outW = Math.Clamp((int)Math.Round(cropW * scale), 1, OutputMaxSide);
            outH = Math.Clamp((int)Math.Round(cropH * scale), 1, OutputMaxSide);
            finalBitmap = ScaleBitmap(cropped, outW, outH);
        }
        else
        {
            outW = cropW;
            outH = cropH;
            finalBitmap = cropped;
        }

        var bytes = Painter.Png(finalBitmap);
        if (bytes.Length is < 24 or > 4_000_000)
        {
            // Retry with a slightly tighter size if an unusually dense PNG approaches 4 MB.
            int cap = 384;
            while (bytes.Length > 4_000_000 && cap >= 64)
            {
                double scale = (double)cap / Math.Max(outW, outH);
                int rw = Math.Max(1, (int)Math.Round(outW * scale));
                int rh = Math.Max(1, (int)Math.Round(outH * scale));
                bytes = Painter.Png(ScaleBitmap(finalBitmap, rw, rh));
                cap -= 64;
            }
            if (bytes.Length is < 24 or > 4_000_000)
                throw new InvalidDataException("Max. 4 MB");
        }

        // Validate output matches SafeImage.LoadPng header bounds.
        if (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16)) is 0 or > OutputMaxSide ||
            BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20)) is 0 or > OutputMaxSide)
            throw new InvalidDataException("PNG bounds");

        return bytes;
    }

    internal static BitmapSource ScaleBitmap(BitmapSource source, int width, int height)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
            dc.DrawImage(source, new Rect(0, 0, width, height));
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }

    // All 8 EXIF orientation values mapped to display transform.
    private static Transform? ReadOrientation(BitmapFrame frame)
    {
        int orientation = 1;
        try
        {
            if (frame.Metadata is BitmapMetadata metadata &&
                metadata.GetQuery("System.Photo.Orientation") is ushort n)
            {
                orientation = n;
            }
        }
        catch (Exception ex) when (IsDecodeError(ex)) { }

        Matrix? matrix = orientation switch
        {
            2 => new Matrix(-1, 0, 0, 1, 0, 0),
            3 => new Matrix(-1, 0, 0, -1, 0, 0),
            4 => new Matrix(1, 0, 0, -1, 0, 0),
            5 => new Matrix(0, 1, 1, 0, 0, 0),
            6 => new Matrix(0, 1, -1, 0, 0, 0),
            7 => new Matrix(0, -1, -1, 0, 0, 0),
            8 => new Matrix(0, -1, 1, 0, 0, 0),
            _ => null
        };
        if (matrix == null) return null;
        var transform = new MatrixTransform(matrix.Value);
        transform.Freeze();
        return transform;
    }

    private static bool IsDecodeError(Exception ex) =>
        ex is NotSupportedException or IOException or ArgumentException or InvalidOperationException
            or FormatException or FileFormatException or COMException;
}
