using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>Result of analysing whether a photograph has a removable uniform or smooth-gradient background.</summary>
public sealed record PhotoBackground(
    bool HasTransparency,
    bool CanRemove,
    double Confidence,
    string? ColorHex,
    bool IsGradient,
    string Reason);

/// <summary>Result of attempting border-seeded OKLab background removal on a photograph.</summary>
public sealed record PhotoCutResult(
    byte[] Png,
    bool Removed,
    bool HadTransparency,
    double Confidence,
    string? BackgroundHex);

/// <summary>Deterministic, offline OKLab background detector and border-seeded remover with edge matting
/// and color decontamination. Refuses busy/complex scenes and white-on-white silhouettes honestly.</summary>
public static class PhotoCut
{
    private const double SolidInlierThreshold = 0.055;
    private const double GradientInlierThreshold = 0.068;
    private const double MinBorderInlierRatio = 0.72;
    private const double MaxRemovedFraction = 0.96;
    private const double MinRemovedFraction = 0.02;
    private const double MaxUnseenOutline = 0.2;
    private const int MaxPieces = 60;
    private const float SeenEdge = 0.045f;

    public static PhotoBackground Background(byte[] png)
    {
        var (pixels, w, h) = ReadPixels(png);
        var model = AnalyzeInternal(pixels, w, h);
        return new PhotoBackground(
            model.HasTransparency,
            model.CanRemove,
            model.Confidence,
            model.ColorHex,
            model.IsGradient,
            model.Reason);
    }

    /// <summary>Takes the background away: the plain ones by their colour, which is exact, and the others by finding the subject.</summary>
    public static PhotoCutResult Remove(byte[] png)
    {
        var plain = RemovePlain(png);
        if (plain.Removed || plain.HadTransparency) return plain;
        var (pixels, w, h) = ReadPixels(png);
        return PhotoSubject.Take(pixels, w, h) is { } found ? new(found.Png, true, false, found.Confidence, plain.BackgroundHex) : plain;
    }

    /// <summary>Only when the background is of one colour or fades from one to another.</summary>
    internal static PhotoCutResult RemovePlain(byte[] png)
    {
        var (pixels, w, h) = ReadPixels(png);
        var model = AnalyzeInternal(pixels, w, h);

        if (model.HasTransparency)
            return new PhotoCutResult(png, false, true, model.Confidence, null);

        if (!model.CanRemove)
            return new PhotoCutResult(png, false, false, model.Confidence, model.ColorHex);

        int count = w * h;
        var labL = new float[count];
        var labA = new float[count];
        var labB = new float[count];
        var dist = new float[count];

        float invW = w > 1 ? 1f / (w - 1) : 0f;
        float invH = h > 1 ? 1f / (h - 1) : 0f;

        for (int y = 0; y < h; y++)
        {
            float ny = y * invH;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                int p = idx * 4;
                byte a = pixels[p + 3];
                if (a == 0)
                {
                    dist[idx] = 0f;
                    continue;
                }
                float b = Unpremultiply(pixels[p], a);
                float g = Unpremultiply(pixels[p + 1], a);
                float r = Unpremultiply(pixels[p + 2], a);
                RgbToOklab(r, g, b, out float l, out float ca, out float cb);
                labL[idx] = l;
                labA[idx] = ca;
                labB[idx] = cb;

                float nx = x * invW;
                model.Evaluate(nx, ny, out float bl, out float ba, out float bb);
                float dl = l - bl, da = ca - ba, db = cb - bb;
                dist[idx] = MathF.Sqrt(dl * dl + da * da + db * db);
            }
        }

        // Compute local gradient magnitude to prevent flood fill leaking across subtle subject edges.
        float seedThreshold = model.IsGradient ? 0.058f : 0.050f;
        float expandThreshold = model.IsGradient ? 0.078f : 0.068f;
        float edgeStop = model.IsGradient ? 0.028f : 0.024f;
        float barrierThreshold = model.IsGradient ? 0.050f : 0.044f;

        // Precompute local edge barrier map so flood fill cannot cross a crisp dark outline into a
        // silver/white object interior whose color happens to resemble the background.
        var edge = new float[count];
        for (int y = 1; y < h - 1; y++)
        {
            int row = y * w;
            for (int x = 1; x < w - 1; x++)
            {
                int i = row + x;
                float gxL = labL[i + 1] - labL[i - 1];
                float gyL = labL[i + w] - labL[i - w];
                float gxA = labA[i + 1] - labA[i - 1];
                float gyA = labA[i + w] - labA[i - w];
                float gxB = labB[i + 1] - labB[i - 1];
                float gyB = labB[i + w] - labB[i - w];
                edge[i] = 0.5f * MathF.Sqrt(gxL * gxL + gyL * gyL + gxA * gxA + gyA * gyA + gxB * gxB + gyB * gyB);
            }
        }

        // 0 = unvisited, 1 = background
        var mask = new byte[count];
        var queue = new int[count];
        int head = 0, tail = 0;

        void TrySeed(int idx)
        {
            if (mask[idx] != 0) return;
            if (pixels[idx * 4 + 3] == 0 || dist[idx] <= seedThreshold)
            {
                mask[idx] = 1;
                queue[tail++] = idx;
            }
        }

        for (int x = 0; x < w; x++)
        {
            TrySeed(x);
            TrySeed((h - 1) * w + x);
        }
        for (int y = 1; y < h - 1; y++)
        {
            TrySeed(y * w);
            TrySeed(y * w + (w - 1));
        }

        while (head < tail)
        {
            int cur = queue[head++];
            int cx = cur % w;
            int cy = cur / w;
            float cl = labL[cur], ca = labA[cur], cb = labB[cur];

            void TryNeighbor(int nIdx)
            {
                if (mask[nIdx] != 0) return;
                if (pixels[nIdx * 4 + 3] == 0)
                {
                    mask[nIdx] = 1;
                    queue[tail++] = nIdx;
                    return;
                }
                float nd = dist[nIdx];
                if (nd > expandThreshold) return;
                if (edge[nIdx] > barrierThreshold) return;
                float dl = labL[nIdx] - cl, da = labA[nIdx] - ca, db = labB[nIdx] - cb;
                float step = MathF.Sqrt(dl * dl + da * da + db * db);
                if (nd <= seedThreshold * 0.72f || step <= edgeStop)
                {
                    mask[nIdx] = 1;
                    queue[tail++] = nIdx;
                }
            }

            if (cx > 0) TryNeighbor(cur - 1);
            if (cx < w - 1) TryNeighbor(cur + 1);
            if (cy > 0) TryNeighbor(cur - w);
            if (cy < h - 1) TryNeighbor(cur + w);
        }

        // Grain leaves crumbs of the background that touch nothing. They are background too.
        int crumb = Math.Max(3, count / 20000);
        var seen = new bool[count];
        for (int i = 0; i < count; i++)
        {
            if (mask[i] == 1 || seen[i]) continue;
            int from = tail, to = tail;
            void Walk(int idx)
            {
                if (mask[idx] == 1 || seen[idx]) return;
                seen[idx] = true;
                queue[to++] = idx;
            }
            Walk(i);
            while (from < to)
            {
                int cur = queue[from++], cx = cur % w;
                if (cx > 0) Walk(cur - 1);
                if (cx < w - 1) Walk(cur + 1);
                if (cur >= w) Walk(cur - w);
                if (cur < count - w) Walk(cur + w);
            }
            if (to - tail > crumb) continue;
            for (int k = tail; k < to; k++) mask[queue[k]] = 1;
            tail = to;
        }

        // A subject crosses the edge of the picture a few times. A surface with grain, such as sand or a carpet, crosses it all along:
        // it was not a background, and what is left of it looks gnawed.
        int crossings = 0;
        byte last = mask[w];
        void Cross(int idx) { if (mask[idx] != last) { crossings++; last = mask[idx]; } }
        for (int x = 0; x < w; x++) Cross(x);
        for (int y = 0; y < h; y++) Cross(y * w + w - 1);
        for (int x = w - 1; x >= 0; x--) Cross((h - 1) * w + x);
        for (int y = h - 1; y >= 0; y--) Cross(y * w);
        if (crossings > (w + h) / 9)
            return new PhotoCutResult(png, false, false, Math.Min(model.Confidence, 0.25), model.ColorHex);

        double removedRatio = (double)tail / count;
        if (removedRatio < MinRemovedFraction || removedRatio > MaxRemovedFraction)
            return new PhotoCutResult(png, false, false, Math.Min(model.Confidence, 0.25), model.ColorHex);

        // The outline of a subject is an edge that can be seen. When the cut goes through the middle of a sky or of a soft light, it was not one.
        // And it is not hundreds of specks either, as grass or a carpet leave.
        if (Unseen(pixels, mask, w, h) > MaxUnseenOutline || Pieces(mask, w) > MaxPieces)
            return new PhotoCutResult(png, false, false, Math.Min(model.Confidence, 0.25), model.ColorHex);

        // Build soft edge matte & de-halo colors on the boundary band (foreground pixels adjacent to bg).
        var output = new byte[pixels.Length];
        Array.Copy(pixels, output, pixels.Length);

        // First mark exact boundary ring (foreground pixels touching mask==1).
        var band = new bool[count];
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (mask[idx] == 1)
                {
                    int p = idx * 4;
                    output[p] = 0;
                    output[p + 1] = 0;
                    output[p + 2] = 0;
                    output[p + 3] = 0;
                    continue;
                }
                if ((x > 0 && mask[idx - 1] == 1) ||
                    (x < w - 1 && mask[idx + 1] == 1) ||
                    (y > 0 && mask[idx - w] == 1) ||
                    (y < h - 1 && mask[idx + w] == 1))
                {
                    band[idx] = true;
                }
            }
        }

        // Second soft ring for smoother anti-aliased transitions on feathered photos.
        float matteLo = seedThreshold * 0.6f;
        float matteHi = expandThreshold * 1.45f;
        float matteSpan = Math.Max(0.01f, matteHi - matteLo);

        for (int y = 0; y < h; y++)
        {
            float ny = y * invH;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (mask[idx] == 1) continue;

                bool nearBg = band[idx] ||
                              (x > 0 && band[idx - 1]) ||
                              (x < w - 1 && band[idx + 1]) ||
                              (y > 0 && band[idx - w]) ||
                              (y < h - 1 && band[idx + w]);
                if (!nearBg) continue;

                float d = dist[idx];
                if (d >= matteHi) continue;

                int p = idx * 4;
                byte origA = pixels[p + 3];
                if (origA == 0) continue;

                float t = Math.Clamp((d - matteLo) / matteSpan, 0f, 1f);
                // Smoothstep for cleaner anti-aliased rim
                float alphaF = t * t * (3f - 2f * t);
                if (!band[idx])
                    alphaF = Math.Max(alphaF, 0.72f);

                float origR = Unpremultiply(pixels[p + 2], origA);
                float origG = Unpremultiply(pixels[p + 1], origA);
                float origB = Unpremultiply(pixels[p], origA);

                // De-halo / color decontamination: subtract background contribution using local model.
                model.Evaluate(x * invW, ny, out float bl, out float ba, out float bb);
                OklabToRgb(bl, ba, bb, out float bgR, out float bgG, out float bgB);

                float denom = MathF.Max(alphaF, 0.35f);
                float cleanR = Math.Clamp((origR - (1f - alphaF) * bgR) / denom, 0f, 1f);
                float cleanG = Math.Clamp((origG - (1f - alphaF) * bgG) / denom, 0f, 1f);
                float cleanB = Math.Clamp((origB - (1f - alphaF) * bgB) / denom, 0f, 1f);

                byte outA = (byte)Math.Clamp((int)MathF.Round(alphaF * origA), 0, 255);
                if (outA < 8)
                {
                    output[p] = output[p + 1] = output[p + 2] = output[p + 3] = 0;
                    continue;
                }

                // Store premultiplied BGRA (Pbgra32).
                float pm = outA / 255f;
                output[p] = (byte)Math.Clamp((int)MathF.Round(cleanB * pm * 255f), 0, 255);
                output[p + 1] = (byte)Math.Clamp((int)MathF.Round(cleanG * pm * 255f), 0, 255);
                output[p + 2] = (byte)Math.Clamp((int)MathF.Round(cleanR * pm * 255f), 0, 255);
                output[p + 3] = outA;
            }
        }

        // Convert raw Pbgra32 back to BitmapSource and trim empty margins cleanly.
        var resultBitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, output, w * 4);
        resultBitmap.Freeze();
        var trimmed = PhotoImport.TrimAndEncode(resultBitmap);
        return new PhotoCutResult(trimmed, true, false, model.Confidence, model.ColorHex);
    }

    private static int Pieces(byte[] mask, int w)
    {
        var seen = (byte[])mask.Clone();
        var next = new Stack<int>();
        int pieces = 0;
        for (int i = 0; i < seen.Length; i++)
        {
            if (seen[i] == 1) continue;
            pieces++;
            seen[i] = 1; next.Push(i);
            while (next.TryPop(out int at))
            {
                int x = at % w;
                if (x > 0) Go(at - 1);
                if (x < w - 1) Go(at + 1);
                Go(at - w);
                Go(at + w);
            }
        }
        return pieces;
        void Go(int to) { if (to >= 0 && to < seen.Length && seen[to] == 0) { seen[to] = 1; next.Push(to); } }
    }

    /// <summary>How much of the outline of the cut, from 0 to 1, has the same colour on both sides.</summary>
    private static double Unseen(byte[] pixels, byte[] mask, int w, int h)
    {
        int reach = Math.Clamp(Math.Min(w, h) / 100, 1, 3), outline = 0, unseen = 0;
        void Look(int x, int y, int dx, int dy)
        {
            int inX = x - dx * reach, inY = y - dy * reach, outX = x + dx * reach, outY = y + dy * reach;
            if (inX < 0 || inY < 0 || outX < 0 || outY < 0 || inX >= w || inY >= h || outX >= w || outY >= h) return;
            At(inX, inY, out float l, out float a, out float b);
            At(outX, outY, out float l2, out float a2, out float b2);
            outline++;
            if ((l - l2) * (l - l2) + (a - a2) * (a - a2) + (b - b2) * (b - b2) < SeenEdge * SeenEdge) unseen++;
        }
        void At(int x, int y, out float l, out float a, out float b)
        {
            int p = (y * w + x) * 4;
            byte alpha = pixels[p + 3];
            RgbToOklab(Unpremultiply(pixels[p + 2], alpha), Unpremultiply(pixels[p + 1], alpha), Unpremultiply(pixels[p], alpha), out l, out a, out b);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                if (mask[idx] == 1) continue;
                if (x > 0 && mask[idx - 1] == 1) Look(x, y, -1, 0);
                if (x < w - 1 && mask[idx + 1] == 1) Look(x, y, 1, 0);
                if (y > 0 && mask[idx - w] == 1) Look(x, y, 0, -1);
                if (y < h - 1 && mask[idx + w] == 1) Look(x, y, 0, 1);
            }
        return outline == 0 ? 0 : (double)unseen / outline;
    }

    private static (byte[] Pixels, int Width, int Height) ReadPixels(byte[] png)
    {
        var bmp = SafeImage.LoadPng(png);
        var pbgra = bmp.Format == PixelFormats.Pbgra32
            ? bmp
            : new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
        int w = pbgra.PixelWidth;
        int h = pbgra.PixelHeight;
        var pixels = new byte[w * h * 4];
        pbgra.CopyPixels(pixels, w * 4, 0);
        return (pixels, w, h);
    }

    private readonly record struct BgModel(
        bool HasTransparency,
        bool CanRemove,
        double Confidence,
        string? ColorHex,
        bool IsGradient,
        string Reason,
        float L0, float Lx, float Ly,
        float A0, float Ax, float Ay,
        float B0, float Bx, float By)
    {
        public void Evaluate(float nx, float ny, out float l, out float a, out float b)
        {
            l = L0 + Lx * nx + Ly * ny;
            a = A0 + Ax * nx + Ay * ny;
            b = B0 + Bx * nx + By * ny;
        }
    }

    private static BgModel AnalyzeInternal(byte[] pixels, int w, int h)
    {
        int count = w * h;
        int transparentCount = 0;
        bool any = false;
        for (int i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] < 245) transparentCount++;
            any |= pixels[i] != 0;
        }

        double transparentRatio = (double)transparentCount / count;
        // A thin line leaves almost everything transparent, and it is still a picture without a background.
        if (transparentRatio >= 0.03 && any)
        {
            // Confirm border actually participates in transparency (not just an anti-aliased dot inside).
            int borderTotal = 0, borderTrans = 0;
            for (int x = 0; x < w; x++)
            {
                borderTotal += 2;
                if (pixels[x * 4 + 3] < 245) borderTrans++;
                if (pixels[((h - 1) * w + x) * 4 + 3] < 245) borderTrans++;
            }
            for (int y = 1; y < h - 1; y++)
            {
                borderTotal += 2;
                if (pixels[y * w * 4 + 3] < 245) borderTrans++;
                if (pixels[(y * w + w - 1) * 4 + 3] < 245) borderTrans++;
            }
            if ((double)borderTrans / Math.Max(1, borderTotal) >= 0.15)
                return new BgModel(true, false, 1.0, null, false, "Already transparent", 0, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        if (w < 6 || h < 6)
            return new BgModel(false, false, 0.0, null, false, "Too small", 0, 0, 0, 0, 0, 0, 0, 0, 0);

        // Sample outer border ring (2px deep for larger images).
        int ring = Math.Min(3, Math.Max(1, Math.Min(w, h) / 48));
        var samples = new List<(float Nx, float Ny, float L, float A, float B)>(2 * (w + h) * ring);
        float invW = 1f / (w - 1);
        float invH = 1f / (h - 1);

        int stride = Math.Max(1, Math.Max(w, h) / 160);
        void AddSample(int x, int y)
        {
            int p = (y * w + x) * 4;
            byte a = pixels[p + 3];
            if (a < 200) return;
            RgbToOklab(
                Unpremultiply(pixels[p + 2], a),
                Unpremultiply(pixels[p + 1], a),
                Unpremultiply(pixels[p], a),
                out float l, out float ca, out float cb);
            samples.Add((x * invW, y * invH, l, ca, cb));
        }

        for (int r = 0; r < ring; r++)
        {
            for (int x = r; x < w - r; x += stride)
            {
                AddSample(x, r);
                AddSample(x, h - 1 - r);
            }
            for (int y = r + 1; y < h - 1 - r; y += stride)
            {
                AddSample(r, y);
                AddSample(w - 1 - r, y);
            }
        }

        if (samples.Count < 16)
            return new BgModel(false, false, 0.0, null, false, "Insufficient border", 0, 0, 0, 0, 0, 0, 0, 0, 0);

        // Median constant color in OKLab.
        float medL = Median(samples.Select(s => s.L).ToArray());
        float medA = Median(samples.Select(s => s.A).ToArray());
        float medB = Median(samples.Select(s => s.B).ToArray());

        int solidInliers = 0;
        double solidErrSum = 0;
        foreach (var s in samples)
        {
            double dl = s.L - medL, da = s.A - medA, db = s.B - medB;
            double d = Math.Sqrt(dl * dl + da * da + db * db);
            if (d <= SolidInlierThreshold)
            {
                solidInliers++;
                solidErrSum += d;
            }
        }
        double solidRatio = (double)solidInliers / samples.Count;

        // Fit robust linear gradient plane via 2-step IRLS OLS.
        FitPlane(samples, out float l0, out float lx, out float ly, out float a0, out float ax, out float ay, out float b0, out float bx, out float by);
        int gradInliers = 0;
        double gradErrSum = 0;
        foreach (var s in samples)
        {
            double dl = s.L - (l0 + lx * s.Nx + ly * s.Ny);
            double da = s.A - (a0 + ax * s.Nx + ay * s.Ny);
            double db = s.B - (b0 + bx * s.Nx + by * s.Ny);
            double d = Math.Sqrt(dl * dl + da * da + db * db);
            if (d <= GradientInlierThreshold)
            {
                gradInliers++;
                gradErrSum += d;
            }
        }
        double gradRatio = (double)gradInliers / samples.Count;

        bool useGradient = gradRatio > solidRatio + 0.08 &&
                           (Math.Sqrt(lx * lx + ly * ly) > 0.035 ||
                            Math.Sqrt(ax * ax + ay * ay + bx * bx + by * by) > 0.03);

        // Sanity: reject extreme gradient slopes (usually a split scene, not a backdrop).
        double slopeMag = Math.Sqrt(lx * lx + ly * ly + ax * ax + ay * ay + bx * bx + by * by);
        if (useGradient && slopeMag > 0.72)
            useGradient = false;

        // A backdrop gets darker, but it does not change its colour. From a blue sky to the sand there is a line that both are close to,
        // and following it would take away half of a landscape.
        double tintSlope = Math.Sqrt(ax * ax + ay * ay + bx * bx + by * by);
        if (useGradient && tintSlope > 0.035)
            useGradient = false;

        double bestRatio = useGradient ? gradRatio : solidRatio;
        double meanErr = useGradient
            ? (gradInliers > 0 ? gradErrSum / gradInliers : 1.0)
            : (solidInliers > 0 ? solidErrSum / solidInliers : 1.0);

        float repL = useGradient ? l0 + lx * 0.5f + ly * 0.5f : medL;
        float repA = useGradient ? a0 + ax * 0.5f + ay * 0.5f : medA;
        float repB = useGradient ? b0 + bx * 0.5f + by * 0.5f : medB;
        OklabToRgb(repL, repA, repB, out float rr, out float rg, out float rb);
        string hex = ColorsEx.Hex(Color.FromRgb(
            (byte)Math.Clamp((int)Math.Round(rr * 255f), 0, 255),
            (byte)Math.Clamp((int)Math.Round(rg * 255f), 0, 255),
            (byte)Math.Clamp((int)Math.Round(rb * 255f), 0, 255)));

        if (bestRatio < MinBorderInlierRatio)
        {
            double lowConf = Math.Clamp(bestRatio * 0.6, 0.0, 0.45);
            return new BgModel(false, false, Math.Round(lowConf, 3), hex, false, "Complex background",
                medL, 0, 0, medA, 0, 0, medB, 0, 0);
        }

        // Verify there is a separable subject inside (prevents destroying white-on-white or solid frames).
        int fgCount = 0, sampleTotal = 0;
        int iStep = Math.Max(1, Math.Min(w, h) / 48);
        float fgThreshold = useGradient ? 0.075f : 0.062f;
        for (int y = ring; y < h - ring; y += iStep)
        {
            float ny = y * invH;
            for (int x = ring; x < w - ring; x += iStep)
            {
                int p = (y * w + x) * 4;
                byte a = pixels[p + 3];
                if (a < 200) continue;
                sampleTotal++;
                RgbToOklab(
                    Unpremultiply(pixels[p + 2], a),
                    Unpremultiply(pixels[p + 1], a),
                    Unpremultiply(pixels[p], a),
                    out float l, out float ca, out float cb);
                float nx = x * invW;
                float dl = useGradient ? l - (l0 + lx * nx + ly * ny) : l - medL;
                float da = useGradient ? ca - (a0 + ax * nx + ay * ny) : ca - medA;
                float db = useGradient ? cb - (b0 + bx * nx + by * ny) : cb - medB;
                if (dl * dl + da * da + db * db > fgThreshold * fgThreshold)
                    fgCount++;
            }
        }

        double fgRatio = sampleTotal > 0 ? (double)fgCount / sampleTotal : 0;
        if (fgRatio < 0.025)
            return new BgModel(false, false, 0.15, hex, useGradient, "Subject matches background",
                useGradient ? l0 : medL, useGradient ? lx : 0, useGradient ? ly : 0,
                useGradient ? a0 : medA, useGradient ? ax : 0, useGradient ? ay : 0,
                useGradient ? b0 : medB, useGradient ? bx : 0, useGradient ? by : 0);

        double errScore = Math.Clamp(1.0 - meanErr / (useGradient ? GradientInlierThreshold : SolidInlierThreshold), 0.25, 1.0);
        double confidence = Math.Round(Math.Clamp(bestRatio * 0.72 + errScore * 0.28, 0.5, 0.99), 3);

        return new BgModel(
            false,
            true,
            confidence,
            hex,
            useGradient,
            useGradient ? "Smooth gradient background" : "Uniform background",
            useGradient ? l0 : medL, useGradient ? lx : 0, useGradient ? ly : 0,
            useGradient ? a0 : medA, useGradient ? ax : 0, useGradient ? ay : 0,
            useGradient ? b0 : medB, useGradient ? bx : 0, useGradient ? by : 0);
    }

    private static void FitPlane(
        List<(float Nx, float Ny, float L, float A, float B)> samples,
        out float l0, out float lx, out float ly,
        out float a0, out float ax, out float ay,
        out float b0, out float bx, out float by)
    {
        var weights = new double[samples.Count];
        Array.Fill(weights, 1.0);

        l0 = lx = ly = a0 = ax = ay = b0 = bx = by = 0;

        for (int iter = 0; iter < 3; iter++)
        {
            SolveChannel(samples, weights, 0, out l0, out lx, out ly);
            SolveChannel(samples, weights, 1, out a0, out ax, out ay);
            SolveChannel(samples, weights, 2, out b0, out bx, out by);

            if (iter == 2) break;
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                double dl = s.L - (l0 + lx * s.Nx + ly * s.Ny);
                double da = s.A - (a0 + ax * s.Nx + ay * s.Ny);
                double db = s.B - (b0 + bx * s.Nx + by * s.Ny);
                double d = Math.Sqrt(dl * dl + da * da + db * db);
                // Tukey-like downweighting for outliers touching border.
                weights[i] = d <= 0.05 ? 1.0 : d <= 0.12 ? 0.15 : 0.01;
            }
        }
    }

    private static void SolveChannel(
        List<(float Nx, float Ny, float L, float A, float B)> samples,
        double[] weights,
        int ch,
        out float c0, out float cx, out float cy)
    {
        double s00 = 0, s01 = 0, s02 = 0, s11 = 0, s12 = 0, s22 = 0;
        double t0 = 0, t1 = 0, t2 = 0;

        for (int i = 0; i < samples.Count; i++)
        {
            var s = samples[i];
            double w = weights[i];
            double x = s.Nx, y = s.Ny;
            double v = ch == 0 ? s.L : ch == 1 ? s.A : s.B;
            s00 += w;
            s01 += w * x;
            s02 += w * y;
            s11 += w * x * x;
            s12 += w * x * y;
            s22 += w * y * y;
            t0 += w * v;
            t1 += w * x * v;
            t2 += w * y * v;
        }

        // Solve 3x3 normal equations via Cramer's rule with small ridge for safety.
        s00 += 1e-6; s11 += 1e-6; s22 += 1e-6;
        double det =
            s00 * (s11 * s22 - s12 * s12) -
            s01 * (s01 * s22 - s12 * s02) +
            s02 * (s01 * s12 - s11 * s02);

        if (Math.Abs(det) < 1e-12)
        {
            c0 = (float)(t0 / s00);
            cx = 0;
            cy = 0;
            return;
        }

        double invDet = 1.0 / det;
        c0 = (float)(invDet * (
            t0 * (s11 * s22 - s12 * s12) -
            s01 * (t1 * s22 - s12 * t2) +
            s02 * (t1 * s12 - s11 * t2)));
        cx = (float)(invDet * (
            s00 * (t1 * s22 - s12 * t2) -
            t0 * (s01 * s22 - s12 * s02) +
            s02 * (s01 * t2 - t1 * s02)));
        cy = (float)(invDet * (
            s00 * (s11 * t2 - t1 * s12) -
            s01 * (s01 * t2 - t1 * s02) +
            t0 * (s01 * s12 - s11 * s02)));
    }

    private static float Median(float[] values)
    {
        Array.Sort(values);
        int m = values.Length / 2;
        return (values.Length & 1) == 1 ? values[m] : 0.5f * (values[m - 1] + values[m]);
    }

    internal static float Unpremultiply(byte channel, byte alpha) =>
        alpha == 0 ? 0f : Math.Clamp(channel / (float)alpha, 0f, 1f);

    internal static float SrgbToLinear(float c) =>
        c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);

    internal static float LinearToSrgb(float c) =>
        c <= 0.0031308f ? 12.92f * c : 1.055f * MathF.Pow(Math.Max(0f, c), 1f / 2.4f) - 0.055f;

    internal static void RgbToOklab(float srgbR, float srgbG, float srgbB, out float l, out float a, out float b)
    {
        float r = SrgbToLinear(srgbR);
        float g = SrgbToLinear(srgbG);
        float bl = SrgbToLinear(srgbB);

        float l_ = 0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * bl;
        float m_ = 0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * bl;
        float s_ = 0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * bl;

        float lC = MathF.Cbrt(l_);
        float mC = MathF.Cbrt(m_);
        float sC = MathF.Cbrt(s_);

        l = 0.2104542553f * lC + 0.7936177850f * mC - 0.0040720468f * sC;
        a = 1.9779984951f * lC - 2.4285922050f * mC + 0.4505937099f * sC;
        b = 0.0259040371f * lC + 0.7827717662f * mC - 0.8086757660f * sC;
    }

    internal static void OklabToRgb(float l, float a, float b, out float srgbR, out float srgbG, out float srgbB)
    {
        float lC = l + 0.3963377774f * a + 0.2158037573f * b;
        float mC = l - 0.1055613458f * a - 0.0638541728f * b;
        float sC = l - 0.0894841775f * a - 1.2914855480f * b;

        float l_ = lC * lC * lC;
        float m_ = mC * mC * mC;
        float s_ = sC * sC * sC;

        float r = +4.0767416621f * l_ - 3.3077115913f * m_ + 0.2309699292f * s_;
        float g = -1.2684380046f * l_ + 2.6097574011f * m_ - 0.3413193965f * s_;
        float bl = -0.0041960863f * l_ - 0.7034186147f * m_ + 1.7076147010f * s_;

        srgbR = Math.Clamp(LinearToSrgb(r), 0f, 1f);
        srgbG = Math.Clamp(LinearToSrgb(g), 0f, 1f);
        srgbB = Math.Clamp(LinearToSrgb(bl), 0f, 1f);
    }
}
