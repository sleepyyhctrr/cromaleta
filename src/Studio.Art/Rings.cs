using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

public enum RingPeriodScale { Days, Weeks, Months, Years }

public enum DressSkip { None, HasImage }

public readonly record struct RingPeriod(int Files, long Bytes);

/// <summary>Decoupled snapshot of a folder's last-write periods for rendering growth rings.</summary>
public sealed record RingData(
    IReadOnlyList<RingPeriod> Periods,
    long Bytes = 0,
    int Files = 0,
    TimeSpan ForgottenFor = default,
    RingPeriodScale Scale = RingPeriodScale.Months,
    bool Complete = true);

public readonly record struct DressResult(Design Design, bool Applied, DressSkip Reason);

/// <summary>
/// Fills a folder's front panel with cross-cut timber whose organic rings mirror last-write activity.
/// Rings are almost round around an off-center pith; only the last ones take the shape of the panel,
/// as a tree that had grown into it, and a thin rim of its own bark closes them.
/// </summary>
public static class Rings
{
    private static readonly Color DefaultWood = Color.FromRgb(212, 178, 132);
    private static readonly Color DefaultWoodEnd = Color.FromRgb(126, 90, 56);

    /// <summary>Renders the cut timber shaped directly to the Classic front panel.</summary>
    public static BitmapSource Picture(RingData data, Color wood, int size)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (size is < 16 or > 1024) throw new ArgumentOutOfRangeException(nameof(size));
        var d = new Design { Shape = Shape.Classic, Color = ColorsEx.Hex(wood) };
        return RenderMasked(data, d, BlendTowardWood(wood), size);
    }

    /// <summary>Renders the cut timber shaped directly to the given design's front panel.</summary>
    public static BitmapSource Picture(RingData data, Design design, int size)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(design);
        if (size is < 16 or > 1024) throw new ArgumentOutOfRangeException(nameof(size));
        var wood = BlendTowardWood(ColorsEx.Parse(design.Color));
        return RenderMasked(data, design, wood, size);
    }

    /// <summary>
    /// Dresses a design as a cut-wood folder carrying the rings as CoverArt (PNG under 4 MB).
    /// Never overwrites an existing user Image; when one is present, returns Applied = false
    /// with Reason = <see cref="DressSkip.HasImage"/> and leaves <paramref name="own"/> intact.
    /// Preserves Stickers, Label, Badge, Order and Shape.
    /// </summary>
    public static DressResult Dress(Design own, RingData data, int maxDimension = 512)
    {
        ArgumentNullException.ThrowIfNull(own);
        ArgumentNullException.ThrowIfNull(data);
        if (maxDimension is < 64 or > 512) throw new ArgumentOutOfRangeException(nameof(maxDimension));

        if (own.Image != null)
            return new(own, false, DressSkip.HasImage);

        var wood = BlendTowardWood(ColorsEx.Parse(own.Color));
        var woodEnd = ColorsEx.Mix(wood, DefaultWoodEnd, 0.58);
        var (_, front) = Painter.Panels(own);
        var bounds = front.Bounds;
        if (bounds.IsEmpty || bounds.Width < 1 || bounds.Height < 1)
            bounds = new Rect(8, 79, 240, 147);

        // Match the PNG aspect ratio to front.Bounds so Painter.Cover maps pixels 1:1 with zero cropping.
        int w, h;
        if (bounds.Width >= bounds.Height)
        {
            w = maxDimension;
            h = Math.Clamp((int)Math.Round(maxDimension * bounds.Height / bounds.Width), 64, 512);
        }
        else
        {
            h = maxDimension;
            w = Math.Clamp((int)Math.Round(maxDimension * bounds.Width / bounds.Height), 64, 512);
        }

        // Render full-bleed inside the panel coordinate frame so CoverArt clips cleanly to any Shape.
        var slab = RenderPanelSlab(data, own, bounds, wood, w, h);
        var png = Painter.Png(slab);

        var pos = own.Positions.ToArray();
        pos[(int)Layer.Symbol] = pos[(int)Layer.Symbol] with { Visible = false };
        pos[(int)Layer.Image] = new();

        var dressed = (own with
        {
            // The whole folder is of the same tree: the grain runs along the tab and the cut is in front, under the same light.
            Matter = Studio.Lumen.Matter.Wood,
            Color = ColorsEx.Hex(wood),
            End = ColorsEx.Hex(woodEnd),
            Middle = null,
            Fill = Fill.Linear,
            Texture = Texture.Smooth,
            Finish = Finish.Matte,
            Light = 0,
            Edge = 0,
            Paper = own.Shape <= Shape.Custom ? false : own.Paper,
            Image = png,
            CoverArt = true,
            FullImage = false,
            Positions = pos
        }).Validate();

        return new(dressed, true, DressSkip.None);
    }

    /// <summary>Where each ring of that drawing is, for whoever wants to point at one of them.</summary>
    public static RingCut Cut(RingData data, Design design)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(design);
        // The same wood gives the same tree.
        return new(data, design, ComputeSeed(data, BlendTowardWood(ColorsEx.Parse(design.Color))));
    }

    private static BitmapSource RenderMasked(RingData data, Design design, Color wood, int size)
    {
        var (_, front) = Painter.Panels(design);
        var bounds = front.Bounds;
        bool expand = Painter.Widened(design);

        double scale = size / 256.0;
        int w = Math.Max(8, (int)Math.Ceiling(bounds.Width * scale * 1.15));
        int h = Math.Max(8, (int)Math.Ceiling(bounds.Height * scale * 1.15));
        var slab = RenderPanelSlab(data, design, bounds, wood, w, h);

        return SafeImage.Rasterize(dc =>
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            if (expand) dc.PushTransform(Painter.Expand);
            dc.PushClip(front);
            dc.DrawImage(slab, bounds);
            dc.Pop();
            if (expand) dc.Pop();
            dc.Pop();
        }, size);
    }

    private static Color BlendTowardWood(Color baseColor)
    {
        var (l, c, h) = ToOklch(baseColor);
        bool alreadyWood = h is >= 28 and <= 88 && c is >= 0.03 and <= 0.12 && l is >= 0.50 and <= 0.86;
        if (alreadyWood) return baseColor;
        var def = ToOklch(DefaultWood);
        return FromOklch(
            Math.Clamp(def.L * 0.84 + l * 0.16, 0.62, 0.84),
            Math.Clamp(def.C * 0.85 + c * 0.15, 0.04, 0.095),
            LerpHue(def.H, h, 0.05));
    }

    private static BitmapSource RenderPanelSlab(RingData data, Design design, Rect bounds, Color wood, int width, int height)
    {
        int seed = ComputeSeed(data, wood);
        var cut = new RingCut(data, design, seed);
        double[] ends = cut.Outer; bool[] quiet = cut.Quiet; double[] active = cut.Active;
        int count = ends.Length;
        bool[] marked = Marked(ends, quiet, active);
        // Little life yet: pale wood, still green at its edge, where the rays are seen better than any ring.
        bool young = data.Periods.Count <= 4 && data.Periods.Count(p => p.Files > 0) is (1 or 2) && data.ForgottenFor < TimeSpan.FromDays(90);

        var (baseL, baseC, baseH) = ToOklch(wood);
        double forgetting = Math.Clamp(data.ForgottenFor.TotalDays / 540.0, 0.0, 1.0);
        double sapL = Math.Min(0.90, baseL * (young ? 1.12 : 1.08) - forgetting * 0.05), sapC = baseC * (young ? 0.72 : 0.88 - forgetting * 0.24), sapH = baseH + (young ? 14 : 3);
        double heartL = Math.Max(0.52, baseL * (young ? 1.05 : 0.93)), heartC = baseC * (young ? 0.78 : 1.10), heartH = baseH + (young ? 9 : -3);
        double barkL = baseL * (young ? 0.60 : 0.50), barkC = Math.Clamp(baseC * 1.02, 0.03, 0.10), barkH = baseH + (young ? 16 : -10);
        const double bark = 2.7;
        double crowd = Math.Clamp((count - 6) / 14.0, 0, 1);
        // With about ten rings the finer lines are still wide enough to be seen in a small icon, where there is room for five or six.
        double fine = Lerp(0.040, 0.082, Math.Clamp((count - 8) / 10.0, 0, 1));

        double unit = Math.Max(bounds.Width / width, bounds.Height / height);
        double phase = Hash01(seed, 31) * Math.Tau;
        var pixels = new byte[width * height * 4];
        System.Threading.Tasks.Parallel.For(0, height, y =>
        {
            double gy = bounds.Y + (y + 0.5) * bounds.Height / height, dy = gy - cut.Pith.Y;
            for (int x = 0; x < width; x++)
            {
                double gx = bounds.X + (x + 0.5) * bounds.Width / width, dx = gx - cut.Pith.X;
                double turn = Math.Atan2(dy, dx), dist = Math.Sqrt(dx * dx + dy * dy);
                double toEdge = DistanceToEdges(cut.Outline, (float)gx, (float)gy);
                var (at, pace) = cut.Locate(turn, dist);

                int ring = 0;
                while (ring < count - 1 && at > ends[ring]) ring++;
                double from = ring == 0 ? 0 : ends[ring - 1], span = Math.Max(1e-4, ends[ring] - from) * pace;
                double toEnd = Math.Max(0, ends[ring] - at) * pace, fromStart = (at - from) * pace;

                double sap = SmoothStep(0.12, 0.82, at);
                double l = Lerp(heartL, sapL, sap), c = Lerp(heartC, sapC, sap), h = Lerp(heartH, sapH, sap);
                // Busy times are a little paler. It is the tone, and not only the line, what is read when the icon is small.
                l += (active[ring] - 0.55) * 0.034 + (Hash01(seed, ring * 17 + 7) - 0.5) * 0.012;

                double Line(int i, double away, bool outside)
                {
                    // Late wood darkens slowly and ends at once, where the next spring begins. A ring thinner than its line has no line.
                    if (i < 0 || i >= count - 1) return 0;
                    double room = (ends[i] - (i == 0 ? 0 : ends[i - 1])) * pace;
                    double wide = marked[i] ? Math.Clamp(room * 0.42, 1.4, 4.4) : Math.Clamp(room * 0.40, 0.6, 1.9);
                    double depth = marked[i] ? 0.150 + 0.035 * crowd : fine * SmoothStep(1.1, 3.0, room / Math.Max(0.5, unit));
                    return outside ? depth * Math.Exp(-Math.Pow(away / Math.Max(0.55, unit * 0.8), 2)) : depth * Math.Exp(-Math.Pow(away / wide, 1.35));
                }
                double dark = Line(ring, toEnd, false) + (ring > 0 ? Line(ring - 1, fromStart, true) : 0);
                if (quiet[ring] && count > 1)
                {
                    // Nothing was touched: the tree stood still. Several of them together are one narrow, dark band.
                    double soft = Math.Min(1.0, Math.Min(toEnd + (ring < count - 1 && quiet[ring + 1] ? 9 : 0), fromStart + (ring > 0 && quiet[ring - 1] ? 9 : 0)) / 0.7 + 0.25);
                    dark = Math.Max(dark, (young ? 0.07 : 0.135) * soft * SmoothStep(0, 7, dist));
                }
                l -= dark; c += dark * 0.10; h -= dark * 42;

                // Rays go from the pith to the bark; fibres are only a breath, so that the wood is clean.
                double streak = ValueNoise(turn * 26 + phase * 7, dist * 0.055 + 40) * ValueNoise(turn * 61 + phase * 3, dist * 0.09);
                l += Math.Pow(streak, 2.2) * (young ? 0.085 : 0.050) * SmoothStep(5, 24, dist) - (young ? 0.012 : 0.006);
                l += (ValueNoise(gx * 0.9 + 300, gy * 0.9 + 90) - 0.5) * 0.012;

                if (cut.Crack is { } split)
                {
                    // A long pause dries the heart, and it opens.
                    double wander = Math.Sin(dist * 0.11 + phase) * 0.05 + Math.Sin(dist * 0.31 + phase * 2) * 0.016;
                    double across = Math.Abs(WrapAngle(turn - split - wander)) * dist, half = 0.85 * Math.Pow(Math.Clamp(1 - at / 0.66, 0, 1), 0.7) * SmoothStep(3, 11, dist);
                    double open = Math.Clamp((half - across) / Math.Max(0.5, unit) + 0.5, 0, 1) * (half > 0.02 ? 1 : 0);
                    l = Lerp(l, baseL * 0.52, open * 0.75); c = Lerp(c, barkC, open * 0.6);
                }

                double pith = 1 - SmoothStep(young ? 1.4 : 1.0, young ? 3.4 : 2.6, dist);
                l = Lerp(l, baseL * 0.60, pith * 0.9); c = Lerp(c, heartC * 1.05, pith);

                // The bark is of the same tree: its own brown, and no thicker than it has to be.
                double rough = (ValueNoise(turn * 15 + phase, 5) - 0.5) * 0.7;
                double skin = 1 - SmoothStep(bark - 0.8 + rough, bark + 1.0 + rough, toEdge);
                double under = (1 - SmoothStep(bark, bark + 4.5, toEdge)) * 0.05;
                l = Lerp(l - under, barkL + (ValueNoise(turn * 30, toEdge * 0.5) - 0.5) * 0.05, skin); c = Lerp(c, barkC, skin); h = Lerp(h, barkH, skin);

                var colour = FromOklch(Math.Clamp(l, 0.10, 0.95), Math.Clamp(c, 0, 0.15), h);
                int o = (y * width + x) * 4;
                pixels[o] = colour.B; pixels[o + 1] = colour.G; pixels[o + 2] = colour.R; pixels[o + 3] = 255;
            }
        });

        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var pbgra = new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
        pbgra.Freeze();
        return pbgra;
    }

    // The ends of ring that are still seen in a small icon: at most four, apart from each other, and better after a busy time.
    // The others are drawn finer. None is moved and none is made up.
    private static bool[] Marked(double[] ends, bool[] quiet, double[] active)
    {
        var marked = new bool[ends.Length];
        if (ends.Length <= 6) { for (int i = 0; i < ends.Length; i++) marked[i] = i == 0 || ends[i] - ends[i - 1] > 0.05; return marked; }
        for (int line = 1; line <= 4; line++)
        {
            double want = 0.06 + line * 0.19; int best = -1; double least = double.MaxValue;
            for (int i = 0; i < ends.Length - 1; i++)
            {
                if (quiet[i] || marked[i]) continue;
                double cost = Math.Abs(ends[i] - want) - active[i] * 0.03;
                if (cost < least) (least, best) = (cost, i);
            }
            if (best >= 0 && !Enumerable.Range(0, ends.Length).Any(i => marked[i] && Math.Abs(ends[i] - ends[best]) < 0.11)) marked[best] = true;
        }
        return marked;
    }

    internal static (double[] Outer, bool[] Quiet, double[] Active, bool HasCrack, double CrackAngle) BuildRingLayout(RingData data, int seed)
    {
        var periods = data.Periods;
        int n = periods.Count;
        if (n == 0)
        {
            return ([0.40, 0.72, 1.0], [true, true, true], [0.0, 0.0, 0.0], data.ForgottenFor >= TimeSpan.FromDays(90), Hash01(seed, 53) * Math.Tau);
        }

        double maxScore = 0;
        var scores = new double[n];
        for (int i = 0; i < n; i++)
        {
            double s = Math.Log(1 + Math.Max(0, periods[i].Files)) + 0.25 * Math.Log(1 + Math.Max(0, periods[i].Bytes) / 1024.0);
            scores[i] = s;
            if (s > maxScore) maxScore = s;
        }

        var weights = new double[n];
        var quiet = new bool[n];
        var active = new double[n];
        double totalWeight = 0;
        int quietRun = 0, maxQuietRun = 0;

        for (int i = 0; i < n; i++)
        {
            double norm = maxScore > 0 ? scores[i] / maxScore : 0;
            active[i] = norm;
            bool isQuiet = periods[i].Files == 0 || norm < 0.14;
            quiet[i] = isQuiet;
            if (isQuiet)
            {
                quietRun++;
                if (quietRun > maxQuietRun) maxQuietRun = quietRun;
            }
            else quietRun = 0;

            // Truthful drought rings: quiet periods stay genuinely thin and compressed.
            double w = isQuiet ? 0.12 : 0.72 + norm * 1.38;
            weights[i] = w;
            totalWeight += w;
        }

        var outer = new double[n];
        double acc = 0;
        for (int i = 0; i < n; i++)
        {
            acc += weights[i] / totalWeight;
            outer[i] = i == n - 1 ? 1.0 : acc;
        }

        bool hasCrack = maxQuietRun >= 3 || data.ForgottenFor >= TimeSpan.FromDays(90);
        double crackAngle = -Math.PI * 0.28 + (Hash01(seed, 59) - 0.5) * 2.0;
        return (outer, quiet, active, hasCrack, crackAngle);
    }

    internal readonly record struct Segment(Vector2 A, Vector2 B, Vector2 Ab, float InvLenSq);

    internal static Segment[] FlattenSegments(Geometry geometry)
    {
        var flat = geometry.GetFlattenedPathGeometry(0.2, ToleranceType.Absolute);
        var list = new List<Segment>(64);
        foreach (var fig in flat.Figures)
        {
            // One that was left open is filled as if it were closed, so its edge is closed here too.
            var prev = new Vector2((float)fig.StartPoint.X, (float)fig.StartPoint.Y);
            var start = prev;
            foreach (var seg in fig.Segments)
            {
                if (seg is PolyLineSegment poly)
                {
                    foreach (var pt in poly.Points)
                    {
                        var next = new Vector2((float)pt.X, (float)pt.Y);
                        AddSeg(list, prev, next);
                        prev = next;
                    }
                }
                else if (seg is LineSegment line)
                {
                    var next = new Vector2((float)line.Point.X, (float)line.Point.Y);
                    AddSeg(list, prev, next);
                    prev = next;
                }
            }
            AddSeg(list, prev, start);
        }
        return list.ToArray();
    }

    private static void AddSeg(List<Segment> list, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq > 0.01f) list.Add(new(a, b, ab, 1f / lenSq));
    }

    internal static double[] BuildRayTable(Segment[] segments, double px, double py, Rect bounds, int bins)
    {
        double maxDist = Math.Sqrt(bounds.Width * bounds.Width + bounds.Height * bounds.Height);
        var table = new double[bins];
        for (int i = 0; i < bins; i++)
        {
            double ang = -Math.PI + i * Math.Tau / bins;
            double dx = Math.Cos(ang), dy = Math.Sin(ang);
            double nearest = maxDist;
            for (int s = 0; s < segments.Length; s++)
            {
                var seg = segments[s];
                double sx = seg.Ab.X, sy = seg.Ab.Y;
                double denom = dx * sy - dy * sx;
                if (Math.Abs(denom) < 1e-6) continue;
                double qx = seg.A.X - px, qy = seg.A.Y - py;
                double t = (qx * sy - qy * sx) / denom;
                double u = (qx * dy - qy * dx) / denom;
                if (t > 0 && u >= 0 && u <= 1 && t < nearest)
                    nearest = t;
            }
            table[i] = Math.Max(8.0, nearest);
        }
        return table;
    }

    private static double DistanceToEdges(Segment[] segments, float x, float y)
    {
        var p = new Vector2(x, y);
        float minSq = float.MaxValue;
        for (int i = 0; i < segments.Length; i++)
        {
            var s = segments[i];
            float t = Math.Clamp(Vector2.Dot(p - s.A, s.Ab) * s.InvLenSq, 0f, 1f);
            var d = p - (s.A + s.Ab * t);
            float sq = d.LengthSquared();
            if (sq < minSq) minSq = sq;
        }
        return Math.Sqrt(minSq);
    }

    private static int ComputeSeed(RingData data, Color wood)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + data.Files;
            h = h * 31 + (int)(data.Bytes ^ (data.Bytes >> 32));
            h = h * 31 + (int)data.Scale;
            h = h * 31 + (wood.R << 16 | wood.G << 8 | wood.B);
            foreach (var p in data.Periods)
            {
                h = h * 31 + p.Files;
                h = h * 31 + (int)(p.Bytes & 0x7FFFFFFF);
            }
            return h;
        }
    }

    internal static double Hash01(int seed, int salt)
    {
        unchecked
        {
            uint x = (uint)(seed * 374761393 + salt * 668265263);
            x = (x ^ (x >> 13)) * 1274126177u;
            return ((x ^ (x >> 16)) & 0xFFFFFF) / 16777216.0;
        }
    }

    private static double ValueNoise(double x, double y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        double a = Hash01(ix, iy * 57), b = Hash01(ix + 1, iy * 57);
        double c = Hash01(ix, (iy + 1) * 57), d = Hash01(ix + 1, (iy + 1) * 57);
        return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fy);
    }

    internal static double SmoothStep(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    internal static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static double WrapAngle(double a)
    {
        while (a > Math.PI) a -= Math.Tau;
        while (a < -Math.PI) a += Math.Tau;
        return a;
    }

    private static double LerpHue(double a, double b, double t)
    {
        double d = ((b - a + 540) % 360) - 180;
        return (a + d * t + 360) % 360;
    }

    // Private sRGB <-> OKLCH helpers (intentionally local to keep file standalone).
    private static (double L, double C, double H) ToOklch(Color c)
    {
        static double Lin(byte v) { double s = v / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        double r = Lin(c.R), g = Lin(c.G), b = Lin(c.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        double L = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
        double A = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
        double B = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        double C = Math.Sqrt(A * A + B * B);
        double H = (Math.Atan2(B, A) * 180.0 / Math.PI + 360.0) % 360.0;
        return (L, C, H);
    }

    private static Color FromOklch(double L, double C, double H)
    {
        double hr = H * Math.PI / 180.0;
        double A = C * Math.Cos(hr), B = C * Math.Sin(hr);
        double l = L + 0.3963377774 * A + 0.2158037573 * B;
        double m = L - 0.1055613458 * A - 0.0638541728 * B;
        double s = L - 0.0894841775 * A - 1.2914855480 * B;
        double l3 = l * l * l, m3 = m * m * m, s3 = s * s * s;
        double r = 4.0767416621 * l3 - 3.3077115913 * m3 + 0.2309699292 * s3;
        double g = -1.2684380046 * l3 + 2.6097574011 * m3 - 0.3413193965 * s3;
        double b = -0.0041960863 * l3 - 0.7034186147 * m3 + 1.7076147010 * s3;
        static byte Enc(double v)
        {
            v = Math.Clamp(v, 0, 1);
            double s = v <= 0.0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055;
            return (byte)Math.Clamp(Math.Round(s * 255.0), 0, 255);
        }
        return Color.FromRgb(Enc(r), Enc(g), Enc(b));
    }
}

/// <summary>The shape of the rings of a folder. Close to the pith only the lowest tones of the panel are heard, so the rings are almost round;
/// its corners come last. Going outwards, every ring is outside the one before.</summary>
public sealed class RingCut
{
    private const int Rays = 360, Steps = 96;
    private readonly float[] reach = new float[(Steps + 1) * Rays];
    private readonly Transform? drawn;
    private readonly Geometry front;
    internal double[] Outer { get; }
    internal bool[] Quiet { get; }
    internal double[] Active { get; }
    internal double? Crack { get; }
    internal Rings.Segment[] Outline { get; }
    internal Point Pith { get; }

    /// <summary>The outer end of each ring, from the pith (0) to the bark (1).</summary>
    public IReadOnlyList<double> Ends => Outer;

    internal RingCut(RingData data, Design design, int seed)
    {
        (Outer, Quiet, Active, bool cracked, double split) = Rings.BuildRingLayout(data, seed);
        Crack = cracked ? split : null;
        // It is made away from the window and then asked from it: some fronts, such as those with a flap, do not come frozen.
        front = (Geometry)Painter.Panels(design).Front.GetAsFrozen();
        drawn = Painter.Widened(design) ? Painter.Expand : null;
        Outline = Rings.FlattenSegments(front);
        var bounds = front.Bounds;
        double lean = Rings.Hash01(seed, 11) * Math.Tau;
        Pith = new(bounds.X + bounds.Width * (0.5 + Math.Cos(lean) * (0.04 + Rings.Hash01(seed, 13) * 0.045)), bounds.Y + bounds.Height * (0.5 + Math.Sin(lean) * (0.04 + Rings.Hash01(seed, 17) * 0.05)));

        double[] edge = Rings.BuildRayTable(Outline, Pith.X, Pith.Y, bounds, Rays);
        const int Tones = 28;
        var cos = new double[Rays]; var sin = new double[Rays];
        for (int t = 0; t < Rays; t++) { double a = -Math.PI + t * Math.Tau / Rays; (sin[t], cos[t]) = Math.SinCos(a); }
        // Angles start at minus a half turn, so the tones are taken from there too.
        var even = new double[Tones + 1]; var odd = new double[Tones + 1];
        for (int k = 0; k <= Tones; k++)
            for (int t = 0; t < Rays; t++) { double a = k * t * Math.Tau / Rays; even[k] += edge[t] * Math.Cos(a) * (k == 0 ? 1 : 2) / Rays; odd[k] += edge[t] * Math.Sin(a) * 2 / Rays; }
        double mean = even[0], start = (mean + edge.Min()) / 2;
        var beat = new (double Size, double Phase, double Drift)[] { (0.026, 21, 0.9), (0.024, 23, -0.7), (0.013, 29, 1.3), (0.010, 37, -1.6), (0.006, 43, 2.1) };
        int[] turns = [2, 3, 4, 5, 7];
        for (int step = 1; step <= Steps; step++)
        {
            double u = step / (double)Steps, calm = Rings.SmoothStep(0.02, 0.3, u) * (1 - Rings.SmoothStep(0.66, 0.98, u)), own = Rings.SmoothStep(0.88, 1, u);
            for (int t = 0; t < Rays; t++)
            {
                double far = Rings.Lerp(start, mean, Math.Pow(u, 1.5));
                for (int k = 1; k <= Tones; k++)
                {
                    double heard = Math.Pow(u, k == 1 ? 1.0 : k == 2 ? 1.15 : 0.95 * k), a = k * t * Math.Tau / Rays;
                    if (heard < 0.002) break;
                    far += heard * (even[k] * Math.Cos(a) + odd[k] * Math.Sin(a));
                }
                double wave = 0;
                for (int b = 0; b < beat.Length; b++) wave += beat[b].Size * Math.Cos(turns[b] * t * Math.Tau / Rays + Rings.Hash01(seed, (int)beat[b].Phase) * Math.Tau + beat[b].Drift * u * 2);
                reach[step * Rays + t] = (float)(Rings.Lerp(far * (1 + wave * calm), edge[t], own) * u);
            }
        }
        // From the bark inwards, each one leaves room for the next: rings never touch, whatever the panel is like.
        for (int step = Steps - 1; step > 0; step--)
            for (int t = 0; t < Rays; t++) reach[step * Rays + t] = (float)Math.Max(edge[t] * 0.2 * step / Steps, Math.Min(reach[step * Rays + t], reach[(step + 1) * Rays + t] - edge[t] * 0.56 / Steps));
    }

    private double Reach(int step, double ray)
    {
        int a = (int)ray % Rays, b = (a + 1) % Rays; double f = ray - Math.Floor(ray);
        return reach[step * Rays + a] * (1 - f) + reach[step * Rays + b] * f;
    }
    private static double Ray(double turn) { double r = (turn + Math.PI) / Math.Tau * Rays % Rays; return r < 0 ? r + Rays : r; }

    /// <summary>How far from the pith to the bark a point is, and how much wood there is there for the whole way.</summary>
    internal (double At, double Pace) Locate(double turn, double distance)
    {
        double ray = Ray(turn);
        int low = 0, high = Steps;
        if (distance >= Reach(Steps, ray)) return (1, (Reach(Steps, ray) - Reach(Steps - 1, ray)) * Steps);
        while (high - low > 1) { int middle = (low + high) / 2; if (Reach(middle, ray) <= distance) low = middle; else high = middle; }
        double from = Reach(low, ray), to = Reach(high, ray);
        return ((low + (distance - from) / Math.Max(1e-6, to - from)) / Steps, (to - from) * Steps);
    }

    /// <summary>The line of the tree when it had grown that much, in the 256 units where a design is drawn.</summary>
    public Geometry Contour(double at)
    {
        at = Math.Clamp(at, 0, 1);
        Geometry shape;
        if (at >= 1) shape = front.Clone();
        else
        {
            int low = Math.Min(Steps - 1, (int)(at * Steps)); double f = at * Steps - low;
            var points = new Point[Rays];
            for (int t = 0; t < Rays; t++)
            {
                double r = Rings.Lerp(reach[low * Rays + t], reach[(low + 1) * Rays + t], f), a = -Math.PI + t * Math.Tau / Rays;
                points[t] = new(Pith.X + Math.Cos(a) * r, Pith.Y + Math.Sin(a) * r);
            }
            var line = new StreamGeometry();
            using (var pen = line.Open()) { pen.BeginFigure(points[0], true, true); pen.PolyLineTo(points[1..], true, true); }
            shape = line;
        }
        if (drawn != null) shape.Transform = drawn;
        shape.Freeze();
        return shape;
    }

    /// <summary>A point of the cut, by how much had grown there and in which direction.</summary>
    public Point On(double at, double turn)
    {
        double step = Math.Clamp(at, 0, 1) * Steps, ray = Ray(turn); int low = Math.Min(Steps - 1, (int)step);
        double r = Rings.Lerp(Reach(low, ray), Reach(low + 1, ray), step - low);
        var point = new Point(Pith.X + Math.Cos(turn) * r, Pith.Y + Math.Sin(turn) * r);
        return drawn?.Transform(point) ?? point;
    }

    /// <summary>The ring under a point of those 256 units, or -1 outside the cut.</summary>
    public int At(Point point)
    {
        if (drawn?.Inverse is { } back) point = back.Transform(point);
        if (!front.FillContains(point)) return -1;
        double dx = point.X - Pith.X, dy = point.Y - Pith.Y, at = Locate(Math.Atan2(dy, dx), Math.Sqrt(dx * dx + dy * dy)).At;
        int ring = 0;
        while (ring < Outer.Length - 1 && at > Outer[ring]) ring++;
        return ring;
    }
}
