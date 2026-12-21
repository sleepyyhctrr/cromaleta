using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Globalization;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Studio.Art;

public static class Painter
{
    public static ReadOnlySpan<int> Sizes => [16, 20, 24, 28, 32, 40, 48, 60, 64, 72, 96, 128, 256];
    private static readonly Rect FullRect = new(0, 0, 256, 256);
    private static readonly Typeface LabelTypeface = new(new FontFamily("Segoe UI, Segoe UI Emoji"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Pen BadgePen = Freeze(new Pen(Brushes.White, 5));
    private static readonly Pen TexturePen = Freeze(new Pen(Freeze(new SolidColorBrush(Colors.White) { Opacity = .17 }), 1.7));
    private static readonly Dictionary<string, Lazy<Geometry>> GlyphGeometries =
        Catalog.Glyphs.ToDictionary(p => p.Key, p => new Lazy<Geometry>(() => Freeze(Geometry.Parse(p.Value))));
    private static readonly Dictionary<string, Lazy<Geometry>> SolidGeometries =
        Catalog.Filled.ToDictionary(p => p.Key, p => new Lazy<Geometry>(() => Freeze(Geometry.Parse("F1 " + p.Value))));
    private static readonly Dictionary<string, Geometry> Compact = new()
    {
        ["spark"] = Freeze(Geometry.Parse("M12 1 Q13 10 23 12 Q13 14 12 23 Q10 14 1 12 Q10 10 12 1 Z")),
        ["brief"] = Freeze(Geometry.Parse("M2 7 H22 V20 H2 Z M8 7 V3 H16 V7")),
        ["music"] = Freeze(Geometry.Parse("M9 17 V5 L20 3 V14 M9 17 A3.5 3.5 0 1 1 2 17 A3.5 3.5 0 1 1 9 17 M20 14 A3.5 3.5 0 1 1 13 14 A3.5 3.5 0 1 1 20 14")),
        ["docs"] = Freeze(Geometry.Parse("M5 2 H14 L20 8 V22 H5 Z M9 14 H16")),
        ["games"] = Freeze(Geometry.Parse("M3 6 H21 L23 20 L16 16 H8 L1 20 Z M6 11 H10 M8 9 V13 M17 11 H18")),
        ["db"] = Freeze(Geometry.Parse("M3 6 Q12 0 21 6 V18 Q12 24 3 18 Z M3 7 Q12 13 21 7")),
        ["chart"] = Freeze(Geometry.Parse("M4 20 V13 M12 20 V4 M20 20 V9"))
    };
    private static readonly ScaleTransform Expand = Freeze(new ScaleTransform(1.035, 1.082, 128, 128));
    private static readonly TranslateTransform GlyphCenter = Freeze(new TranslateTransform(-12, -12));
    private static readonly Dictionary<int, ScaleTransform> SizeScales = new[] { 16, 20, 24, 28, 32, 40, 48, 60, 64, 72, 96, 128, 160, 256, 512 }
        .ToDictionary(s => s, s => Freeze(new ScaleTransform(s / 256d, s / 256d)));
    private static readonly Geometry DefaultBack = BuildBack(0);
    private static readonly Geometry DefaultNativeBack = NativeBack(0);
    private static readonly Geometry DefaultClassicFront = BuildClassicFront(79);
    private static readonly Geometry DefaultCutFront = BuildCutFront(79);
    private static readonly Geometry DefaultCardFront = Freeze(new RectangleGeometry(new Rect(8, 79, 240, 147), 9, 9));
    private static readonly Geometry DefaultSoftFront = Freeze(new RectangleGeometry(new Rect(8, 79, 240, 147), 34, 34));
    private static readonly Geometry StripesGeometry = BuildStripes(false);
    private static readonly Geometry MeshGeometry = BuildStripes(true);
    private static readonly Lazy<BitmapSource> DotsBitmap = new(BuildDots);
    private static readonly RadialGradientBrush AmbientShadow = Freeze(new RadialGradientBrush(
        [new GradientStop(Color.FromArgb(148, 0, 0, 0), 0), new GradientStop(Color.FromArgb(72, 0, 0, 0), 0.58), new GradientStop(Color.FromArgb(0, 0, 0, 0), 1)])
    { Center = new Point(0.5, 0.5), GradientOrigin = new Point(0.5, 0.5), RadiusX = 0.5, RadiusY = 0.5 });

    // Frozen brush cache + bounded render/ICO LRU caches for instant repeated draws
    private static readonly ConcurrentDictionary<uint, Brush> SolidCache = new();
    private static readonly object CacheLock = new();
    private readonly record struct DrawKey(int Size, RenderKey Design);
    private sealed class BitmapLru(int capacity)
    {
        private readonly Dictionary<DrawKey, LinkedListNode<(DrawKey Key, BitmapSource Value)>> index = [];
        private readonly LinkedList<(DrawKey Key, BitmapSource Value)> order = [];

        internal BitmapSource? Get(DrawKey key)
        {
            if (!index.TryGetValue(key, out var node)) return null;
            order.Remove(node);
            order.AddFirst(node);
            return node.Value.Value;
        }

        internal void Add(DrawKey key, BitmapSource bitmap)
        {
            if (index.ContainsKey(key)) return;
            index[key] = order.AddFirst((key, bitmap));
            if (order.Count <= capacity) return;
            index.Remove(order.Last!.Value.Key);
            order.RemoveLast();
        }
    }

    // Exports are 1–4 MiB each. Keep recent exports without evicting interactive previews.
    private static readonly BitmapLru Previews = new(220), Exports = new(4);
    private static readonly Dictionary<RenderKey, LinkedListNode<(RenderKey Key, byte[] Value)>> IcoCache = new();
    private static readonly LinkedList<(RenderKey Key, byte[] Value)> IcoLru = new();
    private const int IcoCacheCapacity = 32;

    private static T Freeze<T>(T item) where T : Freezable { item.Freeze(); return item; }
    public static Geometry GlyphGeometry(string key) => GlyphGeometries[key].Value;

    public static Brush Solid(Color color, double opacity = 1)
    {
        byte a = (byte)Math.Clamp(Math.Round(color.A * opacity), 0, 255);
        uint key = ((uint)a << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        if (SolidCache.TryGetValue(key, out var cached)) return cached;
        var b = Freeze(new SolidColorBrush(Color.FromArgb(a, color.R, color.G, color.B)));
        if (SolidCache.Count < 768) SolidCache.TryAdd(key, b);
        return b;
    }

    internal static LinearGradientBrush Grad(Color a, Color b, double angle = 90) => Freeze(new LinearGradientBrush(a, b, angle));
    internal static Pen Line(Color color, double opacity, double thickness) => Freeze(new Pen(Solid(color, opacity), thickness));

    private static Geometry NativeBack(double tab) => Freeze(Geometry.Parse(FormattableString.Invariant(
        $"M5 42 Q5 24 24 24 H{90 + tab} Q{98 + tab} 24 {105 + tab} 31 L{126 + tab} 51 H232 Q251 51 251 69 V212 Q251 231 233 231 H23 Q5 231 5 212 Z")));
    private static readonly Geometry NativeFront = Freeze(Geometry.Parse("M4 88 Q4 73 19 73 H88 Q103 73 113 62 L118 57 Q125 50 137 50 H236 Q252 50 252 66 V216 Q252 232 236 232 H20 Q4 232 4 216 Z"));
    private static readonly Geometry BinderBack = Freeze(Geometry.Parse("M3 42 Q3 30 16 30 H240 Q253 30 253 42 V68 H3 Z"));
    private static readonly Geometry BinderFront = Freeze(Geometry.Parse("M12 73 H244 L235 219 Q234 232 222 232 H34 Q22 232 21 219 Z"));
    private static readonly Geometry EnvelopeBack = Freeze(Geometry.Parse("M4 64 Q4 43 23 43 H233 Q252 43 252 64 V196 Q252 215 232 215 H24 Q4 215 4 196 Z"));
    private static readonly Geometry EnvelopeFront = Freeze(Geometry.Parse("M4 58 L117 131 Q128 139 139 131 L252 58 V200 Q252 220 232 220 H24 Q4 220 4 200 Z"));
    private static readonly Geometry NotebookBack = Freeze(new RectangleGeometry(new Rect(27, 12, 202, 232), 19, 19));
    private static readonly Geometry NotebookFront = Freeze(new RectangleGeometry(new Rect(21, 12, 202, 228), 19, 19));
    private static readonly Geometry MinimalBack = Freeze(Geometry.Parse("M4 31 H94 L118 55 H252 V225 H4 Z"));
    private static readonly Geometry MinimalFront = Freeze(new RectangleGeometry(new Rect(4, 70, 248, 155)));

    private static Geometry BuildBack(double tab)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(13, 57), true, true);
            c.QuadraticBezierTo(new Point(13, 32), new Point(37, 32), true, true);
            c.LineTo(new Point(86 + tab, 32), true, true);
            c.QuadraticBezierTo(new Point(95 + tab, 32), new Point(103 + tab, 40), true, true);
            c.LineTo(new Point(120 + tab, 56), true, true);
            c.LineTo(new Point(220, 56), true, true);
            c.QuadraticBezierTo(new Point(243, 56), new Point(243, 79), true, true);
            c.LineTo(new Point(243, 200), true, true);
            c.QuadraticBezierTo(new Point(243, 220), new Point(222, 220), true, true);
            c.LineTo(new Point(34, 220), true, true);
            c.QuadraticBezierTo(new Point(13, 220), new Point(13, 200), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildClassicFront(double y)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(8, y + 23), true, true);
            c.QuadraticBezierTo(new Point(7, y), new Point(30, y), true, true);
            c.LineTo(new Point(226, y), true, true);
            c.QuadraticBezierTo(new Point(249, y), new Point(248, y + 23), true, true);
            c.LineTo(new Point(241, 205), true, true);
            c.QuadraticBezierTo(new Point(240, 226), new Point(218, 226), true, true);
            c.LineTo(new Point(38, 226), true, true);
            c.QuadraticBezierTo(new Point(16, 226), new Point(15, 205), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildCutFront(double y)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(9, y + 10), true, true);
            c.LineTo(new Point(19, y), true, true);
            c.LineTo(new Point(230, y), true, true);
            c.LineTo(new Point(247, y + 17), true, true);
            c.LineTo(new Point(247, 213), true, true);
            c.LineTo(new Point(234, 226), true, true);
            c.LineTo(new Point(22, 226), true, true);
            c.LineTo(new Point(9, 213), true, true);
        }
        return Freeze(g);
    }

    private static Geometry BuildStripes(bool mesh)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            for (int x = -256; x < 512; x += 13)
            {
                c.BeginFigure(new Point(x, 0), false, false);
                c.LineTo(new Point(x + 192, 256), true, false);
                if (mesh)
                {
                    c.BeginFigure(new Point(x, 0), false, false);
                    c.LineTo(new Point(x - 192, 256), true, false);
                }
            }
        }
        return Freeze(g);
    }

    private static BitmapSource BuildDots() => SafeImage.Rasterize(dc =>
    {
        for (int i = 0; i < 256; i += 14)
            for (int j = 0; j < 256; j += 14)
                dc.DrawEllipse(TexturePen.Brush, null, new Point(i, j), 2, 2);
    }, 256);

    // Keys outlive editor snapshots in the LRU. Never keep a source image alive via a key.
    // Identity tokens distinguish equal-sized PNGs even if their object hashes collide.
    private static readonly ConditionalWeakTable<byte[], object> Images = new();
    private static readonly ConditionalWeakTable<Design, RenderKey> Keys = new();
    private sealed class RenderKey : IEquatable<RenderKey>
    {
        private readonly Design appearance;
        private readonly object? image;
        private readonly Layer[] order;
        private readonly Placement[] positions;
        private readonly Stamp[] stamps;
        private readonly Sticker[] stickers;
        private readonly double[]? front, rear;
        private readonly int hash;

        internal RenderKey(Design d)
        {
            // Generated record equality covers all scalar properties, including future ones.
            // Compare the arrays structurally, and omit nonvisual names and collections.
            appearance = d with
            {
                Name = "", English = "", Collection = "", Image = null,
                Order = [], Positions = [], Stamps = [], Stickers = [], PositionLocks = 0, Unknown = null,
                Front = d.Front with { Corners = null }, Rear = d.Rear with { Corners = null }
            };
            image = d.Image == null ? null : Images.GetValue(d.Image, static _ => new object());
            order = d.Order.ToArray();
            positions = d.Positions.ToArray();
            stamps = d.Stamps.ToArray();
            stickers = d.Stickers.ToArray();
            front = d.Front.Corners?.ToArray();
            rear = d.Rear.Corners?.ToArray();
            var code = new HashCode();
            code.Add(appearance);
            code.Add(image);
            foreach (var p in positions) code.Add(p);
            foreach (var s in stamps) code.Add(s);
            foreach (var s in stickers) code.Add(s);
            hash = code.ToHashCode();
        }

        private bool SameArrays(Layer[] layers, Placement[] places, Stamp[] shapes, double[]? a, double[]? b) =>
            order.AsSpan().SequenceEqual(layers) && positions.AsSpan().SequenceEqual(places) &&
            stamps.AsSpan().SequenceEqual(shapes) && front.AsSpan().SequenceEqual(a) && rear.AsSpan().SequenceEqual(b);

        internal bool Matches(Design d) => stickers.AsSpan().SequenceEqual(d.Stickers) && SameArrays(d.Order, d.Positions, d.Stamps, d.Front.Corners, d.Rear.Corners);
        public bool Equals(RenderKey? other) => ReferenceEquals(this, other) ||
            other != null && image == other.image && appearance == other.appearance &&
            stickers.AsSpan().SequenceEqual(other.stickers) && SameArrays(other.order, other.positions, other.stamps, other.front, other.rear);
        public override bool Equals(object? obj) => obj is RenderKey other && Equals(other);
        public override int GetHashCode() => hash;
    }

    private static RenderKey DesignKey(Design design)
    {
        var key = Keys.GetValue(design, static d => new RenderKey(d));
        if (key.Matches(design)) return key;
        // The init-only properties are stable, but a caller may have changed an array in place.
        key = new RenderKey(design);
        Keys.AddOrUpdate(design, key);
        return key;
    }

    public static byte[] Png(BitmapSource source)
    {
        using var buffer = new MemoryStream(4096);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        encoder.Save(buffer);
        return buffer.ToArray();
    }

    public static byte[] Ico(Design design)
    {
        design.Validate();
        var key = DesignKey(design);
        lock (CacheLock)
        {
            if (IcoCache.TryGetValue(key, out var node))
            {
                IcoLru.Remove(node);
                IcoLru.AddFirst(node);
                return node.Value.Value;
            }
        }
        var sizes = Sizes;
        var frames = new byte[sizes.Length][];
        int total = 6 + 16 * sizes.Length;
        // Build one shared vector DrawingGroup for sizes >= 48 to avoid repeating the geometry/brush rebuilds.
        var largeGroup = BuildVectorGroup(design, 256);
        for (int i = 0; i < sizes.Length; ++i)
        {
            int s = sizes[i];
            var bmp = s >= 48 ? RasterizeGroup(largeGroup, s) : Draw(design, s);
            frames[i] = Png(bmp);
            total += frames[i].Length;
        }
        using var buffer = new MemoryStream(total);
        using var w = new BinaryWriter(buffer);
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)frames.Length);
        int offset = 6 + 16 * frames.Length;
        for (int i = 0; i < frames.Length; ++i)
        {
            w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((ushort)0);
            w.Write((ushort)1); w.Write((ushort)32);
            w.Write(frames[i].Length); w.Write(offset); offset += frames[i].Length;
        }
        for (int i = 0; i < frames.Length; ++i) w.Write(frames[i]);
        var bytes = buffer.ToArray();
        lock (CacheLock)
        {
            if (!IcoCache.ContainsKey(key))
            {
                var node = IcoLru.AddFirst((key, bytes));
                IcoCache[key] = node;
                while (IcoLru.Count > IcoCacheCapacity)
                {
                    var old = IcoLru.Last!;
                    IcoLru.RemoveLast();
                    IcoCache.Remove(old.Value.Key);
                }
            }
        }
        return bytes;
    }

    private static DrawingGroup BuildVectorGroup(Design d, int size)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open()) RenderScene(dc, d, size);
        group.Freeze();
        return group;
    }

    private static BitmapSource RasterizeGroup(DrawingGroup group, int size)
    {
        var scale = SizeScales.TryGetValue(size, out var cachedScale) ? cachedScale : Freeze(new ScaleTransform(size / 256d, size / 256d));
        return SafeImage.Rasterize(dc =>
        {
            dc.PushTransform(scale);
            dc.DrawDrawing(group);
            dc.Pop();
        }, size);
    }

    public static BitmapSource Draw(Design d, int size)
    {
        if (size is < 8 or > 1024) throw new ArgumentOutOfRangeException(nameof(size));
        var cacheKey = new DrawKey(size, DesignKey(d));
        var cache = size <= 256 ? Previews : Exports;
        lock (CacheLock)
        {
            if (cache.Get(cacheKey) is { } hit) return hit;
        }
        var scale = SizeScales.TryGetValue(size, out var cachedScale) ? cachedScale : Freeze(new ScaleTransform(size / 256d, size / 256d));
        var bmp = SafeImage.Rasterize(dc =>
        {
            dc.PushTransform(scale);
            RenderScene(dc, d, size);
            dc.Pop();
        }, size);
        lock (CacheLock) cache.Add(cacheKey, bmp);
        return bmp;
    }

    private static void RenderScene(DrawingContext dc, Design d, int size)
    {
        if (d.Opacity < 1) dc.PushOpacity(d.Opacity);
        if (d.FullImage && d.Image != null)
        {
            var image = SafeImage.LoadPng(d.Image);
            dc.DrawImage(image, SafeImage.Fit(image, 256));
        }
        else
        {
            bool expand = d.Shape is Shape.Classic or Shape.Soft or Shape.Cut or Shape.Card;
            if (expand) dc.PushTransform(Expand);
            Folder(dc, d, size);
            if (expand) dc.Pop();
        }
        foreach (var layer in d.Order)
        {
            if (layer == Layer.Image && (d.Image == null || d.FullImage || d.CoverArt) ||
                layer == Layer.Text && string.IsNullOrWhiteSpace(d.Label) ||
                layer == Layer.Badge && d.Badge == "") continue;
            var p = d.Positions[(int)layer];
            if (!p.Visible || p.Opacity <= 0 || layer == Layer.Symbol && d.Effect == Embellish.Cutout)
            {
                if (layer == Layer.Symbol) DrawStickers(dc, d.Stickers, size);
                continue;
            }
            if (p.Opacity < 1) dc.PushOpacity(p.Opacity);
            dc.PushTransform(new TranslateTransform(p.X + (layer == Layer.Badge ? 201 : 128), p.Y + (layer == Layer.Badge ? 193 : 151)));
            if (p.Angle != 0) dc.PushTransform(new RotateTransform(p.Angle));
            if (p.Scale != 1) dc.PushTransform(new ScaleTransform(p.Scale, p.Scale));
            var ink = ColorsEx.Parse(layer == Layer.Symbol ? d.SymbolInk ?? d.Ink : d.Ink);
            if (layer == Layer.Symbol && d.Effect != Embellish.Cutout)
            {
                double f = GlyphScale(size);
                if (size <= 32 && d.GlyphStyle == GlyphStyle.Adaptive)
                {
                    var surface = ColorsEx.Parse(d.Color);
                    if (d.Fill != Fill.Solid) surface = ColorsEx.Mix(surface, ColorsEx.Parse(d.End), .5);
                    static double Brightness(Color c) => .299 * c.R + .587 * c.G + .114 * c.B;
                    if (Math.Abs(Brightness(surface) - Brightness(ink)) < 102)
                        ink = Brightness(surface) > 140 ? Color.FromRgb(28, 27, 45) : Colors.White;
                }
                bool stickerTilt = d.GlyphStyle == GlyphStyle.Sticker && p.Angle == 0;
                if (stickerTilt) dc.PushTransform(new RotateTransform(-6));
                if (size > 32 && d.Effect is (Embellish.Raised or Embellish.Engraved) && d.GlyphStyle != GlyphStyle.Sticker)
                {
                    dc.PushTransform(new TranslateTransform(0, d.Effect == Embellish.Raised ? 3 : -3));
                    Glyph(dc, d.Symbol, Solid(Colors.Black, .23), f, size, d.GlyphStyle);
                    dc.Pop();
                }
                Glyph(dc, d.Symbol, Solid(ink, size > 32 && d.Effect == Embellish.Engraved && d.GlyphStyle != GlyphStyle.Sticker ? .5 : 1), f, size, d.GlyphStyle, d.SymbolInk != null);
                if (stickerTilt) dc.Pop();
            }
            if (layer == Layer.Badge && d.Badge != "")
            {
                dc.DrawEllipse(Solid(ColorsEx.Parse(d.End)), BadgePen, new Point(), 36, 36);
                Glyph(dc, d.Badge, Brushes.White, 2.1, size);
            }
            if (layer == Layer.Text && !string.IsNullOrWhiteSpace(d.Label))
            {
                var text = new FormattedText(d.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    LabelTypeface, 74, Solid(ink), 1);
                if (text.Width > 188) text.SetFontSize(74 * 188 / text.Width);
                dc.DrawText(text, new Point(-text.Width / 2, -text.Height / 2));
            }
            if (layer == Layer.Image && d.Image != null)
                dc.DrawImage(SafeImage.LoadPng(d.Image), new Rect(-63, -63, 126, 126));
            if (p.Scale != 1) dc.Pop();
            if (p.Angle != 0) dc.Pop();
            dc.Pop();
            if (p.Opacity < 1) dc.Pop();
            if (layer == Layer.Symbol) DrawStickers(dc, d.Stickers, size);
        }
        if (d.Opacity < 1) dc.Pop();
    }

    private static double GlyphScale(int size) => size <= 24 ? 5.55 : size <= 32 ? 4.8 : 4;

    private static void DrawStickers(DrawingContext dc, Sticker[] stickers, int size)
    {
        foreach (var sticker in stickers)
        {
            var p = sticker.Position;
            if (!p.Visible || p.Opacity <= 0) continue;
            if (p.Opacity < 1) dc.PushOpacity(p.Opacity);
            dc.PushTransform(new TranslateTransform(p.X + 128, p.Y + 151));
            dc.PushTransform(new RotateTransform(p.Angle == 0 ? -6 : p.Angle));
            dc.PushTransform(new ScaleTransform(p.Scale, p.Scale));
            Glyph(dc, sticker.Symbol, Solid(ColorsEx.Parse(sticker.Ink)), GlyphScale(size), size, GlyphStyle.Sticker, true);
            dc.Pop();
            dc.Pop();
            dc.Pop();
            if (p.Opacity < 1) dc.Pop();
        }
    }

    private static void Glyph(DrawingContext dc, string key, Brush brush, double factor, int size, GlyphStyle style = GlyphStyle.Adaptive, bool customInk = false)
    {
        dc.PushTransform(new ScaleTransform(factor, factor));
        dc.PushTransform(GlyphCenter);
        if (style == GlyphStyle.Sticker)
        {
            var geometry = GlyphGeometry(key);
            var fillGeo = SolidGeometries.TryGetValue(key, out var solidGeo) ? solidGeo.Value : geometry;
            // Soft die-cut lift shadow
            if (size >= 32)
            {
                dc.PushTransform(new TranslateTransform(0, 1.35));
                dc.DrawGeometry(Solid(Colors.Black, .22),
                    Freeze(new Pen(Solid(Colors.Black, .22), 7.4) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }), fillGeo);
                dc.Pop();
            }
            // Crisp white vinyl die-cut border
            var border = customInk && brush is SolidColorBrush ink && (.299 * ink.Color.R + .587 * ink.Color.G + .114 * ink.Color.B) > 185
                ? Solid(Color.FromRgb(32, 32, 38)) : Brushes.White;
            dc.DrawGeometry(border,
                Freeze(new Pen(border, 6.4) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }), fillGeo);
            // High-contrast ink artwork on top of the white sticker
            var stickerInk = !customInk && brush is SolidColorBrush scb && (.299 * scb.Color.R + .587 * scb.Color.G + .114 * scb.Color.B) > 185
                ? Solid(Color.FromRgb(24, 24, 30))
                : brush;
            bool fill = key is ("spark" or "play" or "heart" or "bolt" or "star");
            dc.DrawGeometry(fill ? stickerInk : null,
                Freeze(new Pen(stickerInk, size <= 32 ? 2.6 : 2.15)
                { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }), geometry);
            dc.Pop(); dc.Pop();
            return;
        }
        bool small = size <= 32 && style == GlyphStyle.Adaptive;
        if ((style == GlyphStyle.Bold || small) && SolidGeometries.TryGetValue(key, out var solid))
            dc.DrawGeometry(brush, null, solid.Value);
        else
        {
            bool fill = style != GlyphStyle.Outline && key is ("spark" or "play" or "heart" or "bolt" or "star");
            var geometry = small && Compact.TryGetValue(key, out var simple) ? simple : GlyphGeometry(key);
            dc.DrawGeometry(fill ? brush : null,
                Freeze(new Pen(brush, style == GlyphStyle.Bold ? 3.1 : size <= 32 ? 2.85 : 2.05)
                { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }), geometry);
        }
        dc.Pop(); dc.Pop();
    }

    private static void Folder(DrawingContext dc, Design d, int size)
    {
        var a = ColorsEx.Parse(d.Color);
        var b = d.Fill == Fill.Solid ? a : ColorsEx.Parse(d.End);
        var dark = ColorsEx.Mix(b, Colors.Black, .34);
        var light = ColorsEx.Mix(a, Colors.White, .48);
        bool isV2 = TactileV2.IsV2(d.Shape);
        bool isTactile = TactileModels.IsTactile(d.Shape) && !isV2;
        bool isCraft = d.Shape >= Shape.Vault && !isTactile && !isV2;
        var tab = d.Tab;
        Geometry back, front;
        if (isV2)
        {
            (back, front) = TactileV2.GetGeometries(d.Shape);
        }
        else if (isTactile)
        {
            (back, front) = TactileModels.GetGeometries(d.Shape);
        }
        else if (isCraft)
        {
            (back, front) = CraftModels.GetGeometries(d.Shape);
        }
        else
        {
            back = d.Shape switch
            {
                Shape.Native => tab == 0 ? DefaultNativeBack : NativeBack(tab),
                Shape.Binder => BinderBack,
                Shape.Envelope => EnvelopeBack,
                Shape.Notebook => NotebookBack,
                Shape.Minimal => MinimalBack,
                _ => tab == 0 ? DefaultBack : BuildBack(tab)
            };
            double y = 79 + d.Flap;
            front = d.Shape switch
            {
                Shape.Native => NativeFront,
                Shape.Binder => BinderFront,
                Shape.Envelope => EnvelopeFront,
                Shape.Notebook => NotebookFront,
                Shape.Minimal => MinimalFront,
                Shape.Custom => SafeImage.PathGeometry(d.Outline),
                Shape.Card => d.Flap == 0 ? DefaultCardFront : new RectangleGeometry(new Rect(8, y, 240, 226 - y), 9, 9),
                Shape.Soft => d.Flap == 0 ? DefaultSoftFront : new RectangleGeometry(new Rect(8, y, 240, 226 - y), 34, 34),
                Shape.Cut => d.Flap == 0 ? DefaultCutFront : BuildCutFront(y),
                _ => d.Flap == 0 ? DefaultClassicFront : BuildClassicFront(y)
            };
        }

        // Single-pass smooth radial contact shadow (7x fewer draw calls than loop)
        if (size > 24 && d.Shadow > 0 && d.Shape != Shape.Notebook)
        {
            dc.PushOpacity(d.Shadow);
            dc.DrawEllipse(AmbientShadow, null, new Point(128, 223), 120, 22);
            dc.Pop();
        }

        back = Sculpt.Compose(d, true, back);
        var backFill = d.Shape == Shape.Native || isCraft || isTactile || isV2
            ? Grad(ColorsEx.Mix(a, Colors.Black, .22), dark)
            : Grad(a, dark);
        dc.DrawGeometry(backFill, Line(light, .55, 1.6), back);
        Sculpt.Relief(dc, d, true, back);

        if (isV2)
        {
            TactileV2.DrawBackDetails(dc, d, a, b, dark, light, size);
        }
        else if (isTactile)
        {
            TactileModels.DrawBackDetails(dc, d, a, b, dark, light);
        }
        else if (isCraft)
        {
            CraftModels.DrawBackDetails(dc, d, a, b, dark, light);
        }
        else if (d.Paper && d.Shape <= Shape.Custom)
        {
            dc.DrawRoundedRectangle(Solid(dark, .38), null, new Rect(24, 67, 208, 120), 13, 13);
            dc.DrawRoundedRectangle(Grad(Colors.White, light), null, new Rect(26, 69, 204, 120), 11, 11);
        }

        front = Sculpt.Compose(d, false, front);
        if (d.Effect == Embellish.Cutout && d.Positions[0].Visible)
        {
            var p = d.Positions[0];
            Geometry mark = GlyphGeometry(d.Symbol).GetWidenedPathGeometry(Freeze(new Pen(Brushes.Black, 2.5) { LineJoin = PenLineJoin.Round }));
            var m = Matrix.Identity;
            m.Translate(-12, -12); m.Scale(4 * p.Scale, 4 * p.Scale); m.Rotate(p.Angle); m.Translate(128 + p.X, 151 + p.Y);
            mark.Transform = Freeze(new MatrixTransform(m));
            front = new CombinedGeometry(GeometryCombineMode.Exclude, front, mark);
        }

        GradientBrush fill = d.Fill == Fill.Radial
            ? new RadialGradientBrush { Center = new Point(.35, .25), GradientOrigin = new Point(.35, .25), RadiusX = .78, RadiusY = 1.05 }
            : new LinearGradientBrush(a, b, d.Angle);
        fill.GradientStops.Clear();
        fill.GradientStops.Add(new GradientStop(a, 0));
        if (d.Middle != null && d.Fill != Fill.Solid) fill.GradientStops.Add(new GradientStop(ColorsEx.Parse(d.Middle), d.Stop));
        fill.GradientStops.Add(new GradientStop(b, 1));
        fill.Freeze();

        dc.DrawGeometry(fill, null, front);
        dc.PushClip(front);

        if (d.CoverArt && d.Image != null)
        {
            var p = d.Positions[(int)Layer.Image];
            if (p.Visible)
            {
                var cover = SafeImage.LoadPng(d.Image);
                var bounds = front.Bounds;
                double scale = Math.Max(bounds.Width / cover.PixelWidth, bounds.Height / cover.PixelHeight);
                double w = cover.PixelWidth * scale, h = cover.PixelHeight * scale;
                double cx = bounds.X + bounds.Width / 2, cy = bounds.Y + bounds.Height / 2;
                dc.PushOpacity(p.Opacity);
                dc.PushTransform(new TranslateTransform(cx + p.X, cy + p.Y));
                dc.PushTransform(new RotateTransform(p.Angle));
                dc.PushTransform(new ScaleTransform(p.Scale, p.Scale));
                dc.DrawImage(cover, new Rect(-w / 2, -h / 2, w, h));
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }

        // Rich procedural surface materials (work cleanly from 24px+ for bold elemental materials, 48px+ for fine patterns)
        if (d.Texture != Texture.Smooth)
        {
            bool boldMaterial = d.Texture is Texture.Magma or Texture.Arctic or Texture.Nebula or Texture.Aurora;
            if (boldMaterial || size >= 48)
            {
                if (d.Texture == Texture.Stripes) dc.DrawGeometry(null, TexturePen, StripesGeometry);
                else if (d.Texture == Texture.Mesh) dc.DrawGeometry(null, TexturePen, MeshGeometry);
                else if (d.Texture == Texture.Dots) dc.DrawImage(DotsBitmap.Value, FullRect);
                else if (Materials.Get(d.Texture) is { } mat) dc.DrawImage(mat, FullRect);
            }
        }

        if (d.Finish != Finish.Matte)
        {
            var shine = new LinearGradientBrush(Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90) { Opacity = d.Light };
            if (d.Finish == Finish.Metal)
            {
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(65, 0, 0, 0), .38));
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(160, 255, 255, 255), .58));
            }
            shine.Freeze();
            double yRect = 79 + d.Flap;
            dc.DrawRectangle(shine, null, d.Shape > Shape.Custom ? front.Bounds : new Rect(0, yRect, 256, 142));
            if (d.Finish == Finish.Glass) dc.DrawEllipse(Solid(Colors.White, d.Light * .38), null, new Point(45, 34), 225, 105);
        }

        if (isV2)
        {
            TactileV2.DrawFrontInterior(dc, d, a, b, dark, light, size);
        }
        else if (isTactile)
        {
            TactileModels.DrawFrontInterior(dc, d, a, b, dark, light, size);
        }
        else if (isCraft)
        {
            CraftModels.DrawFrontInterior(dc, d, a, b, dark, light, size);
        }
        else if (d.Shape == Shape.Notebook)
        {
            dc.DrawRectangle(Solid(dark, .7), null, new Rect(38, 12, 12, 232));
            for (int i = 40; i < 235; i += 29)
                dc.DrawRoundedRectangle(Solid(light), null, new Rect(18, i, 19, 9), 4, 4);
        }
        else if (d.Shape == Shape.Binder)
        {
            dc.DrawRoundedRectangle(Solid(dark, .48), null, new Rect(89, 84, 78, 13), 6, 6);
        }

        dc.DrawGeometry(null, Freeze(new Pen(Grad(Color.FromArgb(185, 255, 255, 255), Color.FromArgb(45, 0, 0, 0)), d.Edge)), front);
        Sculpt.Relief(dc, d, false, front);
        dc.Pop();

        // Hardware overlays (clasps, straps, binder clip, spiral, zipper, handles) wrap cleanly over the front folder lip
        if (isV2) TactileV2.DrawFrontOverlay(dc, d, a, b, dark, light, size);
        else if (isTactile) TactileModels.DrawFrontOverlay(dc, d, a, b, dark, light, size);
        else if (isCraft) CraftModels.DrawFrontOverlay(dc, d, a, b, dark, light, size);

        // A pale folder disappears on Explorer's white background. Give it one device pixel of outline
        // where the shadow and the drawn edge are too thin to separate it.
        double paleness = (Luma(a) + Luma(b)) / 2;
        if (size <= 48 && paleness > 200)
        {
            var edge = Freeze(new Pen(Solid(ColorsEx.Mix(b, Color.FromRgb(38, 42, 64), .62), size <= 24 ? .95 : .8), 256d / size)
                { LineJoin = PenLineJoin.Round });
            dc.DrawGeometry(null, edge, Geometry.Combine(back, front, GeometryCombineMode.Union, null));
        }
    }
    private static double Luma(Color c) => .299 * c.R + .587 * c.G + .114 * c.B;
}
