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
        if (s.Length is < 8 or > Max) throw new InvalidDataException("Max. 4 MB");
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
    public static BitmapSource LoadPng(byte[] bytes)
    {
        if (PngCache.TryGetValue(bytes, out var cached)) return cached;
        if (bytes.Length is < 24 or > Max || System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16)) is 0 or > 512 ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20)) is 0 or > 512) throw new InvalidDataException("PNG bounds");
        using var s = new MemoryStream(bytes);
        var result = new PngBitmapDecoder(s, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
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

    // Only read literal geometry. Never hand XML to a browser, XAML loader or URI resolver.
    private static BitmapSource Svg(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new()
        {
            XmlResolver = null,
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 128_000,
            IgnoreComments = true
        });
        var doc = XDocument.Load(reader);
        var root = doc.Root!;
        InvalidDataException Invalid() => new("SVG · paths, circles, rects, lines, #RGB / #RRGGBB only");
        if (root.Name.LocalName != "svg" || doc.Descendants().Take(202).Count() > 200 ||
            doc.DescendantNodes().Any(n => n is XProcessingInstruction || n is XText t && !string.IsNullOrWhiteSpace(t.Value))) throw Invalid();
        foreach (var e in doc.Descendants())
        {
            if (e.Name.NamespaceName is not ("" or "http://www.w3.org/2000/svg") ||
                e.Name.LocalName is not ("svg" or "g" or "path" or "rect" or "circle" or "line" or "ellipse") ||
                e.Ancestors().Take(14).Count() > 12) throw Invalid();
            foreach (var attr in e.Attributes())
                if (!(attr.IsNamespaceDeclaration && attr.Value == "http://www.w3.org/2000/svg") &&
                    (attr.Name.NamespaceName != "" || attr.Name.LocalName is not ("viewBox" or "width" or "height" or "d" or "x" or "y" or
                    "x1" or "x2" or "y1" or "y2" or "cx" or "cy" or "r" or "rx" or "ry" or "fill" or "stroke" or "stroke-width" or
                    "stroke-linecap" or "stroke-linejoin" or "fill-rule" or "id") || attr.Value.Contains("url", StringComparison.OrdinalIgnoreCase))) throw Invalid();
        }
        double Num(string s) => double.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out double n) && Math.Abs(n) <= 8192 ? n : throw Invalid();
        var box = ((string?)root.Attribute("viewBox") ?? $"0 0 {root.Attribute("width")?.Value ?? "256"} {root.Attribute("height")?.Value ?? "256"}")
            .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray();
        if (box.Length != 4 || box[2] < 1 || box[3] < 1) throw Invalid();
        var k = 512 / Math.Max(box[2], box[3]);
        return Rasterize(dc =>
        {
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, (512 - box[2] * k) / 2 - box[0] * k, (512 - box[3] * k) / 2 - box[1] * k));
            foreach (var el in root.Descendants())
            {
                double N(string name) => Num(el.Attribute(name)?.Value ?? "0");
                string Inherit(string name, string def) => el.AncestorsAndSelf().Select(p => p.Attribute(name)?.Value).FirstOrDefault(s => s != null) ?? def;
                Brush? Paint(string name, string def)
                {
                    var value = Inherit(name, def);
                    if (value == "none") return null;
                    if (value == "white") return Brushes.White;
                    if (value is "black" or "currentColor") return Brushes.Black;
                    if (value.Length == 4 && value.StartsWith('#')) value = "#" + string.Concat(value.Skip(1).Select(c => new string(c, 2)));
                    return new SolidColorBrush(ColorsEx.Parse(value));
                }
                Geometry? geo = el.Name.LocalName switch
                {
                    "path" => PathGeometry(el.Attribute("d")?.Value ?? ""),
                    "rect" => new RectangleGeometry(new Rect(N("x"), N("y"), N("width"), N("height")), N("rx"), N("ry")),
                    "circle" => new EllipseGeometry(new Point(N("cx"), N("cy")), N("r"), N("r")),
                    "ellipse" => new EllipseGeometry(new Point(N("cx"), N("cy")), N("rx"), N("ry")),
                    "line" => new LineGeometry(new Point(N("x1"), N("y1")), new Point(N("x2"), N("y2"))),
                    _ => null
                };
                if (geo == null) continue;
                var stroke = Paint("stroke", "none");
                dc.DrawGeometry(Paint("fill", "#000000"), stroke == null ? null : new Pen(stroke, Num(Inherit("stroke-width", "1")))
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, geo);
            }
            dc.Pop();
        }, 512);
    }

    public static string[] Palette(byte[] image)
    {
        var b = new FormatConvertedBitmap(LoadPng(image), PixelFormats.Bgra32, null, 0);
        int[] pixels = new int[b.PixelWidth * b.PixelHeight];
        b.CopyPixels(pixels, b.PixelWidth * 4, 0);
        return pixels.Where(p => ((uint)p >> 24) > 128).GroupBy(p => p & 0xE0E0E0)
            .OrderByDescending(g => g.Count()).Take(8).Select(g => ColorsEx.Hex(Color.FromRgb(
                (byte)Math.Round(g.Average(p => (p >> 16) & 255)), (byte)Math.Round(g.Average(p => (p >> 8) & 255)), (byte)Math.Round(g.Average(p => p & 255))))).ToArray();
    }
}
