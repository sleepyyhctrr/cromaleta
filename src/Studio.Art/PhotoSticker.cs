using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>Renders a photograph as a vinyl die-cut sticker matching <see cref="Painter"/>'s
/// <see cref="GlyphStyle.Sticker"/> border color, rounded continuous silhouette, proportion, and soft shadow.</summary>
public static class PhotoSticker
{
    public const double BorderFraction = 0.095; // Matches Painter.Glyph sticker die-cut proportion
    public const double DarkBorderLumaThreshold = 185.0;
    public static readonly Color LightBorder = Colors.White;
    public static readonly Color DarkBorder = Color.FromRgb(32, 32, 38); // #202026

    private const int CacheCapacity = 64;
    private static readonly object CacheLock = new();
    private static readonly Dictionary<CacheKey, LinkedListNode<(CacheKey Key, BitmapSource Bitmap)>> Cache = new();
    private static readonly LinkedList<(CacheKey Key, BitmapSource Bitmap)> Lru = new();

    private readonly record struct CacheKey(ulong H1, ulong H2, int Length, int Size);

    /// <summary>Determines whether the sticker border should be white or #202026 based on subject luminance.</summary>
    public static Color BorderColor(byte[] png)
    {
        var bmp = SafeImage.LoadPng(png);
        var pbgra = ToPbgra32(bmp);
        var pixels = new byte[pbgra.PixelWidth * pbgra.PixelHeight * 4];
        pbgra.CopyPixels(pixels, pbgra.PixelWidth * 4, 0);
        return BorderColorFromPixels(pixels);
    }

    /// <summary>Renders the sticker centered on a transparent <paramref name="size"/> × <paramref name="size"/> bitmap.</summary>
    public static BitmapSource Draw(byte[] png, int size)
    {
        if (size is < 16 or > 1024)
            throw new ArgumentOutOfRangeException(nameof(size));

        var key = MakeKey(png, size);
        lock (CacheLock)
        {
            if (Cache.TryGetValue(key, out var node))
            {
                Lru.Remove(node);
                Lru.AddFirst(node);
                return node.Value.Bitmap;
            }
        }

        var result = Render(png, size);
        lock (CacheLock)
        {
            if (!Cache.ContainsKey(key))
            {
                var node = Lru.AddFirst((key, result));
                Cache[key] = node;
                while (Lru.Count > CacheCapacity)
                {
                    var old = Lru.Last!;
                    Lru.RemoveLast();
                    Cache.Remove(old.Value.Key);
                }
            }
        }
        return result;
    }

    /// <summary>Draws the cached sticker bitmap into a <see cref="DrawingContext"/> target rectangle.</summary>
    public static void Draw(DrawingContext dc, byte[] png, Rect target, int renderSize = 256)
    {
        var sticker = Draw(png, Math.Clamp(renderSize, 16, 1024));
        dc.DrawImage(sticker, target);
    }

    private static BitmapSource Render(byte[] png, int outSize)
    {
        var src = ToPbgra32(SafeImage.LoadPng(png));
        int srcW = src.PixelWidth;
        int srcH = src.PixelHeight;
        var srcPixels = new byte[srcW * srcH * 4];
        src.CopyPixels(srcPixels, srcW * 4, 0);

        bool isOpaqueRect = IsOpaqueRectangle(srcPixels, srcW, srcH);
        Color borderColor = BorderColorFromPixels(srcPixels);

        // Work at a crisp supersampled grid so EDT contours are silky-smooth without aliasing teeth.
        int workSize = outSize <= 64 ? 256 : Math.Clamp(outSize * 2, 256, 512);

        // Layout margins inside workSize: leave room for border + shadow drop on all sides.
        double borderPx = Math.Max(workSize * 0.062, 4.0);
        double shadowPad = workSize * 0.046;
        double shadowOffsetY = workSize * 0.026;
        double availW = workSize - 2 * (borderPx + shadowPad);
        double availH = workSize - 2 * (borderPx + shadowPad) - shadowOffsetY;

        double scale = Math.Min(availW / srcW, availH / srcH);
        int artW = Math.Max(1, (int)Math.Round(srcW * scale));
        int artH = Math.Max(1, (int)Math.Round(srcH * scale));
        int artX = (workSize - artW) / 2;
        int artY = (int)Math.Round((workSize - shadowOffsetY - artH) / 2.0);

        // Rasterize scaled artwork cleanly onto workSize transparent canvas.
        var artVisual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(artVisual, BitmapScalingMode.HighQuality);
        using (var dc = artVisual.RenderOpen())
        {
            if (isOpaqueRect)
            {
                double corner = Math.Max(6.0, Math.Min(artW, artH) * 0.11);
                var clip = new RectangleGeometry(new Rect(artX, artY, artW, artH), corner, corner);
                clip.Freeze();
                dc.PushClip(clip);
                dc.DrawImage(src, new Rect(artX, artY, artW, artH));
                dc.Pop();
            }
            else
            {
                dc.DrawImage(src, new Rect(artX, artY, artW, artH));
            }
        }
        var artBmp = new RenderTargetBitmap(workSize, workSize, 96, 96, PixelFormats.Pbgra32);
        artBmp.Render(artVisual);
        artBmp.Freeze();

        int count = workSize * workSize;
        var artPixels = new byte[count * 4];
        artBmp.CopyPixels(artPixels, workSize * 4, 0);

        // Compute sticker border radius proportional to artwork size (matching Painter.Glyph stickers).
        double artMax = Math.Max(artW, artH);
        float minSmallBorder = outSize <= 48 ? workSize * 0.044f : 4.0f;
        float borderRadius = (float)Math.Clamp(artMax * BorderFraction * 0.80, minSmallBorder, borderPx);

        // Build clean binary mask from alpha, fill internal pinholes, and close tiny gaps.
        var solid = new byte[count];
        for (int i = 0; i < count; i++)
            solid[i] = artPixels[i * 4 + 3] >= 96 ? (byte)1 : (byte)0;

        FillInternalHoles(solid, workSize, workSize);

        // Exact Euclidean distance transform (distance from every pixel to nearest solid pixel).
        var distToSolid = ExactEdt(solid, workSize, workSize);

        // Morphological closing for continuous rounded vinyl contour without small notches:
        // dilate by closeR, fill holes, then erode by closeR before computing final border distance.
        float closeR = Math.Max(2.0f, borderRadius * 0.38f);
        var dilated = new byte[count];
        for (int i = 0; i < count; i++)
            dilated[i] = distToSolid[i] <= closeR ? (byte)1 : (byte)0;
        FillInternalHoles(dilated, workSize, workSize);

        var distToOutside = ExactEdtInverted(dilated, workSize, workSize);
        var smoothedSolid = new byte[count];
        for (int i = 0; i < count; i++)
            smoothedSolid[i] = distToOutside[i] > closeR ? (byte)1 : (byte)0;

        // If closing eroded away a very thin line, union back with original solid mask.
        for (int i = 0; i < count; i++)
            if (solid[i] == 1) smoothedSolid[i] = 1;

        var dist = ExactEdt(smoothedSolid, workSize, workSize);

        // Composite: 1) soft lift shadow, 2) crisp rounded die-cut border, 3) original artwork.
        var outPixels = new byte[count * 4];
        float aa = workSize / (float)outSize; // ~1 output pixel feather
        float shadowRadius = borderRadius + Math.Max(2.0f, aa * 1.4f);
        float shadowSoft = Math.Max(3.5f, borderRadius * 0.42f);
        int syShift = Math.Max(1, (int)Math.Round(shadowOffsetY));
        bool drawShadow = outSize >= 32;

        float br = borderColor.R;
        float bg = borderColor.G;
        float bb = borderColor.B;

        for (int y = 0; y < workSize; y++)
        {
            int row = y * workSize;
            int srcShadowY = y - syShift;
            for (int x = 0; x < workSize; x++)
            {
                int idx = row + x;
                int p = idx * 4;

                // 1) Shadow layer (matching Painter.Glyph's 0.22 black soft lift shadow).
                float shA = 0f;
                if (drawShadow && srcShadowY >= 0 && srcShadowY < workSize)
                {
                    float sd = dist[srcShadowY * workSize + x];
                    if (sd <= shadowRadius + shadowSoft)
                    {
                        float t = Math.Clamp((sd - (shadowRadius - shadowSoft * 0.25f)) / (shadowSoft * 1.25f), 0f, 1f);
                        float falloff = 1f - t * t * (3f - 2f * t);
                        shA = 0.26f * falloff;
                    }
                }

                // 2) Die-cut vinyl border layer.
                float bd = dist[idx];
                float borderA = Math.Clamp(0.5f - (bd - borderRadius) / aa, 0f, 1f);

                // Premultiplied composite: border over shadow.
                float invBorder = 1f - borderA;
                float compA = borderA + shA * invBorder;
                float compR = (br / 255f) * borderA;
                float compG = (bg / 255f) * borderA;
                float compB = (bb / 255f) * borderA;

                // 3) Original artwork (already premultiplied Pbgra32) over border.
                float artA = artPixels[p + 3] / 255f;
                if (artA > 0f)
                {
                    float invArt = 1f - artA;
                    compR = (artPixels[p + 2] / 255f) + compR * invArt;
                    compG = (artPixels[p + 1] / 255f) + compG * invArt;
                    compB = (artPixels[p] / 255f) + compB * invArt;
                    compA = artA + compA * invArt;
                }

                outPixels[p] = (byte)Math.Clamp((int)MathF.Round(compB * 255f), 0, 255);
                outPixels[p + 1] = (byte)Math.Clamp((int)MathF.Round(compG * 255f), 0, 255);
                outPixels[p + 2] = (byte)Math.Clamp((int)MathF.Round(compR * 255f), 0, 255);
                outPixels[p + 3] = (byte)Math.Clamp((int)MathF.Round(compA * 255f), 0, 255);
            }
        }

        var hiRes = BitmapSource.Create(workSize, workSize, 96, 96, PixelFormats.Pbgra32, null, outPixels, workSize * 4);
        hiRes.Freeze();
        return outSize == workSize ? hiRes : PhotoImport.ScaleBitmap(hiRes, outSize, outSize);
    }

    private static Color BorderColorFromPixels(byte[] pbgra)
    {
        double sumLuma = 0;
        double sumWeight = 0;
        for (int i = 0; i < pbgra.Length; i += 4)
        {
            byte a = pbgra[i + 3];
            if (a < 32) continue;
            double inv = 1.0 / a;
            double b = Math.Clamp(pbgra[i] * inv * 255.0, 0, 255);
            double g = Math.Clamp(pbgra[i + 1] * inv * 255.0, 0, 255);
            double r = Math.Clamp(pbgra[i + 2] * inv * 255.0, 0, 255);
            double w = a / 255.0;
            sumLuma += (0.299 * r + 0.587 * g + 0.114 * b) * w;
            sumWeight += w;
        }
        double meanLuma = sumWeight > 0 ? sumLuma / sumWeight : 0;
        return meanLuma > DarkBorderLumaThreshold ? DarkBorder : LightBorder;
    }

    private static bool IsOpaqueRectangle(byte[] pbgra, int w, int h)
    {
        int total = 0, trans = 0;
        for (int y = 0; y < h; y += Math.Max(1, h / 64))
        {
            for (int x = 0; x < w; x += Math.Max(1, w / 64))
            {
                total++;
                if (pbgra[(y * w + x) * 4 + 3] < 245) trans++;
            }
        }
        return total > 0 && (double)trans / total < 0.02;
    }

    // Flood-fill exterior empty pixels from image borders; anything unreached is an interior pinhole -> fill it.
    private static void FillInternalHoles(byte[] mask, int w, int h)
    {
        int count = w * h;
        var exterior = new byte[count];
        var queue = new int[count];
        int head = 0, tail = 0;

        void TryPush(int idx)
        {
            if (mask[idx] != 0 || exterior[idx] != 0) return;
            exterior[idx] = 1;
            queue[tail++] = idx;
        }

        for (int x = 0; x < w; x++)
        {
            TryPush(x);
            TryPush((h - 1) * w + x);
        }
        for (int y = 1; y < h - 1; y++)
        {
            TryPush(y * w);
            TryPush(y * w + (w - 1));
        }

        while (head < tail)
        {
            int cur = queue[head++];
            int x = cur % w;
            int y = cur / w;
            if (x > 0) TryPush(cur - 1);
            if (x < w - 1) TryPush(cur + 1);
            if (y > 0) TryPush(cur - w);
            if (y < h - 1) TryPush(cur + w);
        }

        for (int i = 0; i < count; i++)
            if (mask[i] == 0 && exterior[i] == 0) mask[i] = 1;
    }

    // Exact 2D Euclidean distance transform (Felzenszwalb & Huttenlocher) from foreground (mask == 1).
    private static float[] ExactEdt(byte[] mask, int w, int h) =>
        ComputeEdt(mask, w, h, targetValue: 1);

    private static float[] ExactEdtInverted(byte[] mask, int w, int h) =>
        ComputeEdt(mask, w, h, targetValue: 0);

    private static float[] ComputeEdt(byte[] mask, int w, int h, byte targetValue)
    {
        const float Inf = 1e12f;
        int n = Math.Max(w, h);
        var f = new float[w * h];
        for (int i = 0; i < f.Length; i++)
            f[i] = mask[i] == targetValue ? 0f : Inf;

        var v = new int[n];
        var z = new float[n + 1];
        var d = new float[n];
        var col = new float[h];

        // Transform along columns
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
                col[y] = f[y * w + x];
            Edt1D(col, h, d, v, z);
            for (int y = 0; y < h; y++)
                f[y * w + x] = d[y];
        }

        // Transform along rows
        var row = new float[w];
        for (int y = 0; y < h; y++)
        {
            int offset = y * w;
            for (int x = 0; x < w; x++)
                row[x] = f[offset + x];
            Edt1D(row, w, d, v, z);
            for (int x = 0; x < w; x++)
                f[offset + x] = MathF.Sqrt(Math.Max(0f, d[x]));
        }

        return f;
    }

    private static void Edt1D(float[] f, int n, float[] d, int[] v, float[] z)
    {
        int k = 0;
        v[0] = 0;
        z[0] = float.NegativeInfinity;
        z[1] = float.PositiveInfinity;

        for (int q = 1; q < n; q++)
        {
            float s;
            while (true)
            {
                int r = v[k];
                s = ((f[q] + q * q) - (f[r] + r * r)) / (2f * (q - r));
                if (s > z[k]) break;
                k--;
            }
            k++;
            v[k] = q;
            z[k] = s;
            z[k + 1] = float.PositiveInfinity;
        }

        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (z[k + 1] < q) k++;
            int r = v[k];
            float diff = q - r;
            d[q] = diff * diff + f[r];
        }
    }

    private static BitmapSource ToPbgra32(BitmapSource source)
    {
        if (source.Format == PixelFormats.Pbgra32) return source;
        var converted = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    private static CacheKey MakeKey(byte[] png, int size)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(png, hash);
        ulong h1 = BitConverter.ToUInt64(hash[..8]);
        ulong h2 = BitConverter.ToUInt64(hash[8..16]);
        return new CacheKey(h1, h2, png.Length, size);
    }
}
