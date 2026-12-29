using Avalonia;
using SkiaSharp;
using System.Runtime.InteropServices;

namespace System.Windows.Media
{
    public readonly record struct PixelFormat(bool Premultiplied, bool Opaque = false) { public int BitsPerPixel => 32; }
    public static class PixelFormats { public static PixelFormat Pbgra32 => new(true); public static PixelFormat Bgra32 => new(false); public static PixelFormat Bgr32 => new(false, true); }
    /// <summary>The colours that the numbers of a picture stand for.</summary>
    public sealed class ColorContext
    {
        internal SKColorSpace Space { get; }
        internal ColorContext(SKColorSpace space) => Space = space;
        public ColorContext(PixelFormat format) : this(SKColorSpace.CreateSrgb()) => _ = format;
        /// <summary>Skia only keeps profiles of screens and does not give back the file, so this is the part that says so.</summary>
        public Stream OpenProfileStream()
        {
            var header = new byte[128];
            "RGB "u8.CopyTo(header.AsSpan(16));
            return new MemoryStream(header, false);
        }
    }
    public abstract class ImageSource : Freezable, Avalonia.Media.IImage
    {
        public abstract double Width { get; }
        public abstract double Height { get; }
        Avalonia.Size Avalonia.Media.IImage.Size => new(Width, Height);
        void Avalonia.Media.IImage.Draw(Avalonia.Media.DrawingContext context, Rect source, Rect target) => Render(context, source, target);
        private protected abstract void Render(Avalonia.Media.DrawingContext context, Rect source, Rect target);
    }
}

namespace System.Windows.Media.Imaging
{
    [Flags] public enum BitmapCreateOptions { None = 0, IgnoreColorProfile = 4, DelayCreation = 2 }
    public enum BitmapCacheOption { Default, None, OnLoad }

    public class BitmapSource : ImageSource
    {
        Lazy<SKImage> pixels;
        Avalonia.Media.Imaging.Bitmap? control;
        private protected BitmapSource() => pixels = new(() => throw new InvalidOperationException("Not initialized"));
        internal BitmapSource(int width, int height, Func<SKImage> load) { PixelWidth = width; PixelHeight = height; pixels = new(load); }
        internal BitmapSource(SKImage image) : this(image.Width, image.Height, () => image) { }
        private protected void SetSource(int width, int height, SKImage image) { PixelWidth = width; PixelHeight = height; pixels = new(() => image); control = null; }
        internal virtual SKImage Pixels => pixels.Value;
        public int PixelWidth { get; private protected set; }
        public int PixelHeight { get; private protected set; }
        public PixelFormat Format => Premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
        public override double Width => PixelWidth;
        public override double Height => PixelHeight;
        // Every picture here has one point for each pixel and its colours written in it.
        public double DpiX => 96;
        public double DpiY => 96;
        public object? Palette => null;

        public static BitmapSource Create(int width, int height, double dpiX, double dpiY, PixelFormat format, object? palette, Array pixels, int stride)
        {
            if (stride < width * 4 || Buffer.ByteLength(pixels) < stride * height) throw new ArgumentException("Pixels");
            var data = new byte[stride * height];
            Buffer.BlockCopy(pixels, 0, data, 0, data.Length);
            var info = new SKImageInfo(width, height, SKColorType.Bgra8888, format.Opaque ? SKAlphaType.Opaque : format.Premultiplied ? SKAlphaType.Premul : SKAlphaType.Unpremul);
            using var copy = SKData.CreateCopy(data);
            return new(SKImage.FromPixels(info, copy, stride));
        }

        internal static byte[] ToPng(BitmapSource source)
        {
            using var stream = new MemoryStream();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            encoder.Save(stream);
            return stream.ToArray();
        }

        private protected virtual bool Premultiplied => true;
        public void CopyPixels(Array target, int stride, int offset) => CopyPixels(new(0, 0, PixelWidth, PixelHeight), target, stride, offset);

        public void CopyPixels(Int32Rect source, Array target, int stride, int offset)
        {
            if (source.X < 0 || source.Y < 0 || source.Width <= 0 || source.Height <= 0 ||
                source.Width > PixelWidth - source.X || source.Height > PixelHeight - source.Y ||
                stride < (long)source.Width * 4 || offset < 0 || Buffer.ByteLength(target) < offset + (long)stride * (source.Height - 1) + source.Width * 4L)
                throw new ArgumentException("Pixels");
            var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, Premultiplied ? SKAlphaType.Premul : SKAlphaType.Unpremul);
            var handle = GCHandle.Alloc(target, GCHandleType.Pinned);
            try { if (!Pixels.ReadPixels(info, handle.AddrOfPinnedObject() + offset, stride, source.X, source.Y)) throw new InvalidOperationException("Pixels"); }
            finally { handle.Free(); }
        }

        internal Avalonia.Media.Imaging.Bitmap ControlBitmap()
        {
            if (control == null)
            {
                // Every image here lives in memory already. ToRasterImage would return the same object, and disposing it would free the original.
                using var map = Pixels.PeekPixels();
                if (map.ColorType == SKColorType.Bgra8888)
                    control = new(Avalonia.Platform.PixelFormat.Bgra8888, map.AlphaType == SKAlphaType.Unpremul ? Avalonia.Platform.AlphaFormat.Unpremul : Avalonia.Platform.AlphaFormat.Premul,
                        map.GetPixels(), new PixelSize(PixelWidth, PixelHeight), new Vector(96, 96), map.RowBytes);
                else
                {
                    var bytes = new byte[PixelWidth * PixelHeight * 4];
                    var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                    try
                    {
                        Pixels.ReadPixels(new SKImageInfo(PixelWidth, PixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul), pin.AddrOfPinnedObject(), PixelWidth * 4, 0, 0);
                        control = new(Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul, pin.AddrOfPinnedObject(), new PixelSize(PixelWidth, PixelHeight), new Vector(96, 96), PixelWidth * 4);
                    }
                    finally { pin.Free(); }
                }
            }
            return control;
        }

        private protected override void Render(Avalonia.Media.DrawingContext context, Rect source, Rect target) => context.DrawImage(ControlBitmap(), source, target);
    }

    public sealed class FormatConvertedBitmap(BitmapSource source, PixelFormat format, object? palette, double threshold)
        : BitmapSource(source.PixelWidth, source.PixelHeight, () => source.Pixels)
    {
        private protected override bool Premultiplied => format.Premultiplied;
    }

    public sealed class RenderTargetBitmap(int width, int height, double dpiX, double dpiY, PixelFormat format)
        : BitmapSource(width, height, () => throw new InvalidOperationException("Not rendered"))
    {
        SKImage? result;
        internal override SKImage Pixels => result ?? throw new InvalidOperationException("Not rendered");
        public void Render(DrawingVisual visual) => result = Rasterize(visual.Drawing);
        SKImage Rasterize(DrawingGroup drawing)
        {
            using var surface = SKSurface.Create(new SKImageInfo(PixelWidth, PixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
            surface.Canvas.Clear();
            // WPF samples edges on an 8 x 8 grid whose centre falls slightly before the pixel's. Measured with beyond/Parity.
            surface.Canvas.Translate(1 / 32f, 1 / 32f);
            if (drawing.Picture is { } picture) surface.Canvas.DrawPicture(picture);
            return surface.Snapshot();
        }
    }

    /// <summary>The same picture with its colours moved to those of sRGB.</summary>
    public sealed class ColorConvertedBitmap(BitmapSource source, ColorContext from, ColorContext to, PixelFormat format)
        : BitmapSource(source.PixelWidth, source.PixelHeight, () => Convert(source, from, to))
    {
        private protected override bool Premultiplied => format.Premultiplied;

        static SKImage Convert(BitmapSource source, ColorContext from, ColorContext to)
        {
            // Straight colours, because a profile bends them and those already weighed by their transparency would come out wrong.
            var info = new SKImageInfo(source.PixelWidth, source.PixelHeight, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            using var plain = new SKBitmap(info);
            if (!source.Pixels.ReadPixels(info, plain.GetPixels(), plain.RowBytes, 0, 0)) throw new InvalidOperationException("Pixels");
            using var told = SKImage.FromPixels(info.WithColorSpace(from.Space), plain.GetPixels(), plain.RowBytes);
            var made = new SKBitmap(info);
            if (!told.ReadPixels(info.WithColorSpace(to.Space), made.GetPixels(), made.RowBytes, 0, 0)) { made.Dispose(); throw new FileFormatException(); }
            made.SetImmutable();
            return SKImage.FromBitmap(made);
        }
    }

    public sealed class CachedBitmap : BitmapSource
    {
        public CachedBitmap(BitmapSource source, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
            : base(source.PixelWidth, source.PixelHeight, () => source.Pixels)
        {
            _ = createOptions;
            if (cacheOption == BitmapCacheOption.OnLoad) _ = Pixels;
        }
    }

    public sealed class BitmapImage : BitmapSource
    {
        public Stream? StreamSource { get; set; }
        public BitmapCreateOptions CreateOptions { get; set; }
        public BitmapCacheOption CacheOption { get; set; }
        public int DecodePixelWidth { get; set; }
        public int DecodePixelHeight { get; set; }
        public void BeginInit() => Write();
        public void EndInit()
        {
            Write();
            if (StreamSource == null) throw new InvalidOperationException("StreamSource");
            using var data = SKData.Create(StreamSource) ?? throw new FileFormatException();
            using var codec = SKCodec.Create(data) ?? throw new FileFormatException();
            int srcW = codec.Info.Width, srcH = codec.Info.Height;
            if (srcW <= 0 || srcH <= 0) throw new FileFormatException();
            var rawInfo = new SKImageInfo(srcW, srcH, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var bitmap = new SKBitmap(rawInfo);
            if (codec.GetPixels(rawInfo, bitmap.GetPixels()) != SKCodecResult.Success) throw new FileFormatException();
            bitmap.SetImmutable();
            var decoded = SKImage.FromBitmap(bitmap);
            int dstW = srcW, dstH = srcH;
            if (DecodePixelWidth > 0 && DecodePixelHeight > 0) { dstW = DecodePixelWidth; dstH = DecodePixelHeight; }
            else if (DecodePixelWidth > 0) { dstW = DecodePixelWidth; dstH = Math.Max(1, (int)Math.Round(srcH * (DecodePixelWidth / (double)srcW))); }
            else if (DecodePixelHeight > 0) { dstH = DecodePixelHeight; dstW = Math.Max(1, (int)Math.Round(srcW * (DecodePixelHeight / (double)srcH))); }
            if (dstW != srcW || dstH != srcH)
            {
                using var surface = SKSurface.Create(new SKImageInfo(dstW, dstH, SKColorType.Bgra8888, SKAlphaType.Premul));
                surface.Canvas.Clear();
                surface.Canvas.DrawImage(decoded, SKRect.Create(srcW, srcH), SKRect.Create(dstW, dstH), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                decoded.Dispose();
                decoded = surface.Snapshot();
            }
            SetSource(dstW, dstH, decoded);
        }
    }

    public sealed class TransformedBitmap : BitmapSource
    {
        public TransformedBitmap(BitmapSource source, Transform transform) : base()
        {
            var m = transform.Value;
            var box = Rect.Transform(new Rect(0, 0, source.PixelWidth, source.PixelHeight), m);
            int w = Math.Max(1, (int)Math.Round(box.Width)), h = Math.Max(1, (int)Math.Round(box.Height));
            using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
            surface.Canvas.Clear();
            surface.Canvas.Translate((float)-box.X, (float)-box.Y);
            surface.Canvas.Concat(m.Skia);
            surface.Canvas.DrawImage(source.Pixels, 0, 0);
            SetSource(w, h, surface.Snapshot());
        }
    }

    public sealed class CroppedBitmap : BitmapSource
    {
        public CroppedBitmap(BitmapSource source, Int32Rect rect) : base()
        {
            if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X + rect.Width > source.PixelWidth || rect.Y + rect.Height > source.PixelHeight)
                throw new ArgumentOutOfRangeException(nameof(rect));
            var subset = source.Pixels.Subset(new SKRectI(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height));
            if (subset != null) { SetSource(rect.Width, rect.Height, subset); return; }
            using var surface = SKSurface.Create(new SKImageInfo(rect.Width, rect.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            surface.Canvas.Clear();
            surface.Canvas.DrawImage(source.Pixels, new SKRect(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height), SKRect.Create(rect.Width, rect.Height));
            SetSource(rect.Width, rect.Height, surface.Snapshot());
        }
    }

    public sealed class BitmapMetadata(ushort? orientation)
    {
        public object? GetQuery(string query) => query == "System.Photo.Orientation" ? orientation : null;
    }

    public sealed class BitmapFrame : BitmapSource
    {
        internal BitmapFrame(int width, int height, Func<SKImage> load, BitmapMetadata? metadata = null, SKColorSpace? colours = null) : base(width, height, load)
        {
            Metadata = metadata;
            if (colours is { IsSrgb: false }) ColorContexts = [new(colours)];
        }
        public BitmapMetadata? Metadata { get; }
        /// <summary>Null when the file has no profile or has that of sRGB, where there is nothing to change.</summary>
        public IReadOnlyList<ColorContext>? ColorContexts { get; }
        public static BitmapFrame Create(BitmapSource source) => new(source.PixelWidth, source.PixelHeight, () => source.Pixels);
    }

    public abstract class BitmapDecoder
    {
        public IReadOnlyList<BitmapFrame> Frames { get; }
        // Only the header is read here, so callers can reject huge images before any pixel is decoded.
        private protected BitmapDecoder(Stream stream, SKEncodedImageFormat? format, BitmapCacheOption cache)
        {
            var data = SKData.Create(stream) ?? throw new FileFormatException();
            var codec = SKCodec.Create(data);
            if (codec == null || format != null && codec.EncodedFormat != format) { codec?.Dispose(); data.Dispose(); throw new FileFormatException(); }
            var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            ushort origin = (ushort)codec.EncodedOrigin;
            var meta = origin is >= 1 and <= 8 ? new BitmapMetadata(origin) : null;
            var frame = new BitmapFrame(info.Width, info.Height, () =>
            {
                var bitmap = new SKBitmap(info);
                var status = codec.GetPixels(info, bitmap.GetPixels());
                codec.Dispose(); data.Dispose();
                if (status != SKCodecResult.Success) { bitmap.Dispose(); throw new FileFormatException(); }
                bitmap.SetImmutable();
                return SKImage.FromBitmap(bitmap);
            }, meta, codec.Info.ColorSpace);
            if (cache == BitmapCacheOption.OnLoad) _ = frame.Pixels;
            Frames = [frame];
        }

        public static BitmapDecoder Create(Stream stream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
        {
            _ = createOptions;
            return new AnyBitmapDecoder(stream, cacheOption);
        }
        sealed class AnyBitmapDecoder(Stream stream, BitmapCacheOption cache) : BitmapDecoder(stream, null, cache);
    }
    public sealed class PngBitmapDecoder(Stream s, BitmapCreateOptions o, BitmapCacheOption c) : BitmapDecoder(s, SKEncodedImageFormat.Png, c);
    public sealed class JpegBitmapDecoder(Stream s, BitmapCreateOptions o, BitmapCacheOption c) : BitmapDecoder(s, SKEncodedImageFormat.Jpeg, c);
    public sealed class IconBitmapDecoder(Stream s, BitmapCreateOptions o, BitmapCacheOption c) : BitmapDecoder(s, SKEncodedImageFormat.Ico, c)
    {
        public IconBitmapDecoder(Uri address, BitmapCreateOptions o, BitmapCacheOption c) : this(Application.Embedded(address), o, c) { }
    }

    public sealed class PngBitmapEncoder
    {
        public List<BitmapFrame> Frames { get; } = [];
        public void Save(Stream output)
        {
            var pixels = Frames[0].Pixels;
            using var map = pixels.PeekPixels();
            using var data = map.Encode(new SKPngEncoderOptions(SKPngEncoderFilterFlags.AllFilters, 6)) ?? throw new InvalidOperationException("PNG");
            data.SaveTo(output);
        }
    }
}

namespace System.IO
{
    public class FileFormatException(string? message = null) : FormatException(message ?? "Unsupported or damaged image");
}
