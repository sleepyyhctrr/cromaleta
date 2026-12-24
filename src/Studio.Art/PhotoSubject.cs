using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>Finds who or what a photograph is about and takes it out of its background, whatever the background is.
/// A small network does it on this computer, and it is only in memory while it works.</summary>
public static class PhotoSubject
{
    private const int Side = SubjectNet.Side;
    // Below this, what is found is a doubt: a landscape or a crowd has no subject.
    private const double MinSure = 0.9, MaxVague = 0.40, ClearVague = 0.25;

    /// <summary>The subject on its own, or null when there is none that can be told apart.</summary>
    internal static (byte[] Png, double Confidence)? Take(byte[] pixels, int w, int h)
    {
        if (Math.Min(w, h) < 48) return null;
        var seen = Look(pixels, w, h);

        int sure = 0, some = 0, vague = 0;
        double inside = 0;
        foreach (float v in seen)
        {
            if (v > .5f) { sure++; inside += v; }
            if (v > .1f) { some++; if (v < .9f) vague++; }
        }
        double area = (double)sure / seen.Length;
        if (area is < .03 or > .92 || inside / sure < MinSure) return null;
        double doubt = (double)vague / some;
        if (doubt > MaxVague) return null;

        var alpha = Fit(seen, pixels, w, h);
        if (!Tidy(alpha, w, h)) return null;
        var bare = Bare(pixels, alpha, w, h);
        var bitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, bare, w * 4);
        bitmap.Freeze();
        // Under .7 it is offered, but it is not what is seen first.
        double confidence = doubt <= ClearVague ? .95 - doubt : .68 - (doubt - ClearVague);
        return (PhotoImport.TrimAndEncode(bitmap), Math.Round(confidence, 3));
    }

    /// <summary>How much each point of a small square belongs to the subject, from 0 to 1.</summary>
    private static float[] Look(byte[] pixels, int w, int h)
    {
        var source = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen()) dc.DrawImage(source, new Rect(0, 0, Side, Side));
        var small = new RenderTargetBitmap(Side, Side, 96, 96, PixelFormats.Pbgra32);
        small.Render(visual);
        var square = new byte[Side * Side * 4];
        small.CopyPixels(square, Side * 4, 0);

        int most = 1;
        for (int i = 0; i < square.Length; i++) if (i % 4 != 3) most = Math.Max(most, square[i]);
        const int n = Side * Side;
        var input = new float[n * 3];
        for (int i = 0; i < n; i++)
        {
            input[i] = ((float)square[i * 4 + 2] / most - .485f) / .229f;
            input[n + i] = ((float)square[i * 4 + 1] / most - .456f) / .224f;
            input[2 * n + i] = ((float)square[i * 4] / most - .406f) / .225f;
        }

        return SubjectNet.Run(input);
    }

    /// <summary>The small square at the size of the photo, with its edges on the edges of the photo (guided filter).</summary>
    private static float[] Fit(float[] seen, byte[] pixels, int w, int h)
    {
        int n = w * h;
        var p = new float[n];
        for (int y = 0; y < h; y++)
        {
            float sy = Math.Clamp((y + .5f) * Side / h - .5f, 0, Side - 1);
            int y0 = (int)sy, y1 = Math.Min(y0 + 1, Side - 1);
            float fy = sy - y0;
            for (int x = 0; x < w; x++)
            {
                float sx = Math.Clamp((x + .5f) * Side / w - .5f, 0, Side - 1);
                int x0 = (int)sx, x1 = Math.Min(x0 + 1, Side - 1);
                float fx = sx - x0;
                float top = seen[y0 * Side + x0] * (1 - fx) + seen[y0 * Side + x1] * fx, low = seen[y1 * Side + x0] * (1 - fx) + seen[y1 * Side + x1] * fx;
                p[y * w + x] = top * (1 - fy) + low * fy;
            }
        }
        var guide = new float[n];
        for (int i = 0; i < n; i++) guide[i] = (pixels[i * 4 + 2] * .299f + pixels[i * 4 + 1] * .587f + pixels[i * 4] * .114f) / 255f;

        int r = Math.Max(2, Math.Max(w, h) / 100);
        float[] Times(float[] a, float[] b) { var c = new float[n]; for (int i = 0; i < n; i++) c[i] = a[i] * b[i]; return c; }
        var mi = Mean(guide, w, h, r); var mp = Mean(p, w, h, r); var mip = Mean(Times(guide, p), w, h, r); var mii = Mean(Times(guide, guide), w, h, r);
        var a = new float[n]; var b = new float[n];
        for (int i = 0; i < n; i++)
        {
            a[i] = (mip[i] - mi[i] * mp[i]) / (mii[i] - mi[i] * mi[i] + 4e-4f);
            b[i] = mp[i] - a[i] * mi[i];
        }
        a = Mean(a, w, h, r); b = Mean(b, w, h, r);
        for (int i = 0; i < n; i++)
        {
            // A sticker has an edge, not a mist.
            float t = Math.Clamp((a[i] * guide[i] + b[i] - .3f) / .45f, 0f, 1f);
            p[i] = t * t * (3 - 2 * t);
        }
        return p;
    }

    /// <summary>Takes away the crumbs. False when what is left is only a strip, as the line of some hills.</summary>
    private static bool Tidy(float[] alpha, int w, int h)
    {
        var piece = new int[alpha.Length];
        var next = new Stack<int>();
        var sizes = new List<int> { 0 };
        for (int i = 0; i < alpha.Length; i++)
        {
            if (piece[i] != 0 || alpha[i] < .05f) continue;
            int name = sizes.Count, size = 0;
            piece[i] = name; next.Push(i);
            while (next.TryPop(out int at))
            {
                size++;
                int x = at % w;
                if (x > 0) Go(at - 1);
                if (x < w - 1) Go(at + 1);
                Go(at - w);
                Go(at + w);
            }
            sizes.Add(size);
            void Go(int to) { if (to >= 0 && to < alpha.Length && piece[to] == 0 && alpha[to] >= .05f) { piece[to] = name; next.Push(to); } }
        }
        int most = sizes.Max(), left = w, right = -1, top = h, bottom = -1;
        if (most == 0) return false;
        for (int i = 0; i < alpha.Length; i++)
        {
            if (sizes[piece[i]] * 20 < most) { alpha[i] = 0; continue; }
            left = Math.Min(left, i % w); right = Math.Max(right, i % w); top = Math.Min(top, i / w); bottom = i / w;
        }
        double wide = right - left + 1, tall = bottom - top + 1;
        return Math.Max(wide / tall, tall / wide) < 6;
    }

    /// <summary>The mean of the square around each point.</summary>
    private static float[] Mean(float[] from, int w, int h, int r)
    {
        var across = new float[from.Length]; var done = new float[from.Length];
        for (int y = 0; y < h; y++)
        {
            double sum = 0; int count = 0;
            for (int x = 0; x < Math.Min(r, w); x++) { sum += from[y * w + x]; count++; }
            for (int x = 0; x < w; x++)
            {
                if (x + r < w) { sum += from[y * w + x + r]; count++; }
                if (x - r - 1 >= 0) { sum -= from[y * w + x - r - 1]; count--; }
                across[y * w + x] = (float)(sum / count);
            }
        }
        for (int x = 0; x < w; x++)
        {
            double sum = 0; int count = 0;
            for (int y = 0; y < Math.Min(r, h); y++) { sum += across[y * w + x]; count++; }
            for (int y = 0; y < h; y++)
            {
                if (y + r < h) { sum += across[(y + r) * w + x]; count++; }
                if (y - r - 1 >= 0) { sum -= across[(y - r - 1) * w + x]; count--; }
                done[y * w + x] = (float)(sum / count);
            }
        }
        return done;
    }

    /// <summary>The photo with that transparency. The edge takes the colour of the subject next to it, so that no background is left on it.</summary>
    private static byte[] Bare(byte[] pixels, float[] alpha, int w, int h)
    {
        int n = w * h, r = Math.Max(2, Math.Max(w, h) / 128);
        var solid = new float[n];
        for (int i = 0; i < n; i++) solid[i] = alpha[i] > .97f && pixels[i * 4 + 3] == 255 ? 1 : 0;
        var near = Mean(solid, w, h, r);
        var colours = new float[3][];
        for (int c = 0; c < 3; c++)
        {
            var one = new float[n];
            for (int i = 0; i < n; i++) one[i] = solid[i] * pixels[i * 4 + c];
            colours[c] = Mean(one, w, h, r);
        }
        var bare = new byte[pixels.Length];
        for (int i = 0; i < n; i++)
        {
            // What was already transparent, such as the round corners of a screenshot, stays so.
            float t = alpha[i], had = pixels[i * 4 + 3] / 255f;
            if (t < .02f || had == 0) continue;
            for (int c = 0; c < 3; c++)
            {
                float own = pixels[i * 4 + c];
                if (solid[i] == 0 && near[i] > .02f) own = own * t + colours[c][i] / near[i] * (1 - t) * had;
                bare[i * 4 + c] = (byte)Math.Clamp((int)MathF.Round(own * t), 0, 255);
            }
            bare[i * 4 + 3] = (byte)Math.Clamp((int)MathF.Round(t * had * 255), 0, 255);
        }
        return bare;
    }
}
