using System.Globalization;
using System.Numerics;

namespace Studio.Lumen;

/// <summary>Closed contours in the 256-unit design space, with y pointing down.</summary>
public sealed class Outline(IReadOnlyList<Vector2[]> contours)
{
    public const int MaxPoints = 20_000;
    public IReadOnlyList<Vector2[]> Contours { get; } =
        contours.Sum(c => (long)c.Length) <= MaxPoints && contours.All(c => c.All(p => float.IsFinite(p.X) && float.IsFinite(p.Y)))
            ? contours : throw new ArgumentException("Outline limits", nameof(contours));

    /// <summary>Reads absolute M, L, H, V, Q, C and Z commands.</summary>
    public static Outline Parse(string path)
    {
        if (path.Length > 20_000) throw new FormatException("Path length");
        var contours = new List<Vector2[]>();
        var points = new List<Vector2>();
        int i = 0;
        char command = 'M';
        var at = Vector2.Zero;
        void Skip() { while (i < path.Length && (char.IsWhiteSpace(path[i]) || path[i] == ',')) i++; }
        float Number()
        {
            Skip();
            int start = i;
            if (i < path.Length && path[i] is '-' or '+') i++;
            while (i < path.Length && (char.IsAsciiDigit(path[i]) || path[i] == '.')) i++;
            return float.Parse(path.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        Vector2 Point() => new(Number(), Number());
        void Close() { if (points.Count > 2) contours.Add([.. points]); points.Clear(); }
        while (true)
        {
            Skip();
            if (i >= path.Length) break;
            if (char.IsAsciiLetter(path[i])) command = path[i++];
            switch (command)
            {
                case 'M': Close(); points.Add(at = Point()); command = 'L'; break;
                case 'L': points.Add(at = Point()); break;
                case 'H': points.Add(at = at with { X = Number() }); break;
                case 'V': points.Add(at = at with { Y = Number() }); break;
                case 'Q':
                {
                    Vector2 a = at, b = Point(), c = Point();
                    for (int k = 1; k <= 14; k++) { float t = k / 14f, u = 1 - t; points.Add(u * u * a + 2 * u * t * b + t * t * c); }
                    at = c; break;
                }
                case 'C':
                {
                    Vector2 a = at, b = Point(), c = Point(), d = Point();
                    for (int k = 1; k <= 20; k++)
                    {
                        float t = k / 20f, u = 1 - t;
                        points.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d);
                    }
                    at = d; break;
                }
                case 'Z': Close(); break;
                default: throw new FormatException($"Unsupported path command {command}");
            }
        }
        Close();
        return new(contours);
    }
}

/// <summary>A drawing over the whole measured area, as premultiplied BGRA. Its opacity is its shape.</summary>
public sealed record Sheet
{
    public byte[] Pixels { get; }
    public int Size { get; }
    /// <summary>Opacity at which the shape ends.</summary>
    public int Edge { get; init; } = 128;
    public Sheet(byte[] pixels, int size)
    {
        if (size is < 16 or > 2048 || pixels.LongLength != 4L * size * size) throw new ArgumentException("Sheet size", nameof(size));
        Pixels = pixels; Size = size;
    }
    /// <summary>How solid the drawing is here. Outside its shape, as solid as its most opaque part, for its shadow.</summary>
    internal float FadeNear(float x, float y)
    {
        if (Edge >= 128) return 1;
        float at = (Size - 1) / Extent;
        int i = Math.Clamp((int)((y + Margin) * at + .5f), 0, Size - 1) * Size + Math.Clamp((int)((x + Margin) * at + .5f), 0, Size - 1);
        if (Pixels[i * 4 + 3] >= Edge) return FadeAt(i);
        if (strongest < 0)
        {
            // Several rows may get here at once. They all arrive at the same number.
            float most = 0;
            for (int k = 0; k < Size * Size; k++) if (Pixels[k * 4 + 3] >= Edge) most = MathF.Max(most, FadeAt(k));
            strongest = most;
        }
        return strongest;
    }
    private float strongest = -1;
    private float FadeAt(int nearest) => Pixels[nearest * 4 + 3] / 255f;
    /// <summary>Design units to the left of and above the 256-unit square, and the side of the measured area.</summary>
    public const float Margin = 24, Extent = 304;
    internal Vector4 At(float x, float y)
    {
        float fx = Math.Clamp((x + Margin) / Extent * (Size - 1), 0, Size - 1.001f), fy = Math.Clamp((y + Margin) / Extent * (Size - 1), 0, Size - 1.001f);
        int ix = (int)fx, iy = (int)fy;
        fx -= ix; fy -= iy;
        Vector4 P(int i) => new(Pixels[i + 2], Pixels[i + 1], Pixels[i], Pixels[i + 3]);
        int o = (iy * Size + ix) * 4, down = Size * 4;
        return Vector4.Lerp(Vector4.Lerp(P(o), P(o + 4), fx), Vector4.Lerp(P(o + down), P(o + down + 4), fx), fy) / 255;
    }
}

/// <summary>Signed distance to an outline (positive inside, even-odd) and the arc length of the nearest point.</summary>
internal sealed class Field
{
    internal const float Min = -24, Span = 304;
    internal readonly int N;
    internal readonly float[] Distance, Along;
    internal readonly float Length;
    private readonly float step;

    internal Field(Outline outline, int n)
    {
        N = n;
        step = Span / (n - 1);
        Distance = new float[n * n];
        Along = new float[n * n];
        var segments = new List<(Vector2 A, Vector2 D, float Inverse, float Start, float Length)>();
        float total = 0;
        foreach (var c in outline.Contours)
            for (int k = 0; k < c.Length; k++)
            {
                Vector2 a = c[k], d = c[(k + 1) % c.Length] - a;
                float l = d.Length();
                if (l < 1e-4f) continue;
                segments.Add((a, d, 1 / (l * l), total, l));
                total += l;
            }
        Length = total;
        var list = segments.ToArray();
        // Only the segments that some point of a small square could have nearest are measured there, in their original order.
        const int Tile = 16;
        int tiles = (n + Tile - 1) / Tile;
        Parallel.For(0, tiles, row =>
        {
            var reach = new float[list.Length];
            var near = new int[list.Length];
            var crossing = new int[list.Length];
            int top = row * Tile, bottom = Math.Min(n, top + Tile);
            for (int column = 0; column < tiles; column++)
            {
                int left = column * Tile, right = Math.Min(n, left + Tile);
                int count = Nearby(list, new Vector2(Min + (left + right - 1) * .5f * step, Min + (top + bottom - 1) * .5f * step), Tile * step, reach, near);
                for (int y = top; y < bottom; y++)
                    for (int x = left; x < right; x++)
                    {
                        var p = new Vector2(Min + x * step, Min + y * step);
                        float best = float.MaxValue, along = 0;
                        foreach (int k in near.AsSpan(0, count))
                        {
                            ref readonly var s = ref list[k];
                            var ap = p - s.A;
                            float t = Math.Clamp(Vector2.Dot(ap, s.D) * s.Inverse, 0, 1);
                            float q = (ap - t * s.D).LengthSquared();
                            if (q < best) { best = q; along = s.Start + t * s.Length; }
                        }
                        Distance[y * n + x] = MathF.Sqrt(best);
                        Along[y * n + x] = along;
                    }
            }
            for (int y = top; y < bottom; y++)
            {
                // Whether a segment crosses this height does not depend on x.
                float py = Min + y * step;
                int count = 0;
                for (int k = 0; k < list.Length; k++)
                {
                    float ay = py - list[k].A.Y;
                    if (ay >= 0 ? ay < list[k].D.Y : ay >= list[k].D.Y) crossing[count++] = k;
                }
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(Min + x * step, py);
                    bool inside = false;
                    foreach (int k in crossing.AsSpan(0, count))
                    {
                        ref readonly var s = ref list[k];
                        var ap = p - s.A;
                        float cross = s.D.X * ap.Y - s.D.Y * ap.X;
                        if (ap.Y >= 0 ? cross > 0 : cross < 0) inside = !inside;
                    }
                    if (!inside) Distance[y * n + x] = -Distance[y * n + x];
                }
            }
        });
    }

    /// <summary>Segments that may be the nearest one to any point of a square, with room to spare for rounding.</summary>
    /// <param name="side">Side of the square. Its half diagonal is less than three quarters of this.</param>
    private static int Nearby((Vector2 A, Vector2 D, float Inverse, float Start, float Length)[] list, Vector2 centre, float side, float[] reach, int[] near)
    {
        float least = float.MaxValue, extent = 0;
        for (int k = 0; k < list.Length; k++)
        {
            ref readonly var s = ref list[k];
            var ap = centre - s.A;
            float t = Math.Clamp(Vector2.Dot(ap, s.D) * s.Inverse, 0, 1);
            reach[k] = (ap - t * s.D).Length();
            least = MathF.Min(least, reach[k]);
            extent = MathF.Max(extent, MathF.Max(ap.Length(), s.Length));
        }
        // Rounding grows with the coordinates. Whatever cannot be compared is kept.
        float limit = least + 1.5f * side + .01f + extent * 1e-4f;
        int count = 0;
        for (int k = 0; k < list.Length; k++) if (!(reach[k] > limit)) near[count++] = k;
        return count;
    }

    /// <summary>Measures a drawing by its opacity, with an exact Euclidean transform in both directions.</summary>
    internal Field(Sheet sheet)
    {
        int n = N = sheet.Size;
        step = Span / (n - 1);
        Distance = new float[n * n];
        Along = []; // a drawing has no outline to walk along
        float[] inside = Transform(sheet, true), outside = Transform(sheet, false);
        Parallel.For(0, n, y =>
        {
            for (int i = y * n; i < (y + 1) * n; i++)
            {
                float a = sheet.Pixels[i * 4 + 3] / 255f;
                if (sheet.Edge < 128) a = sheet.Pixels[i * 4 + 3] >= sheet.Edge ? 1 : 0;
                // Partial coverage tells where the edge crosses the pixel.
                Distance[i] = (a > 0 && a < 1 ? a - .5f : a >= 1 ? MathF.Sqrt(outside[i]) - .5f : .5f - MathF.Sqrt(inside[i])) * step;
            }
        });
    }

    private static float[] Transform(Sheet sheet, bool solid)
    {
        int n = sheet.Size;
        const float Far = 1e9f;
        var grid = new float[n * n];
        for (int i = 0; i < grid.Length; i++) grid[i] = sheet.Pixels[i * 4 + 3] >= sheet.Edge == solid ? 0 : Far;
        void Line(int start, int stride)
        {
            Span<float> f = stackalloc float[n], z = stackalloc float[n + 1];
            Span<int> v = stackalloc int[n];
            for (int q = 0; q < n; q++) f[q] = grid[start + q * stride];
            int k = 0;
            v[0] = 0; z[0] = float.NegativeInfinity; z[1] = float.PositiveInfinity;
            for (int q = 1; q < n; q++)
            {
                float s;
                do { int r = v[k]; s = (f[q] - f[r] + (float)q * q - (float)r * r) / (2 * (q - r)); } while (s <= z[k] && --k >= 0);
                k++;
                v[k] = q; z[k] = s; z[k + 1] = float.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                grid[start + q * stride] = (float)(q - v[k]) * (q - v[k]) + f[v[k]];
            }
        }
        Parallel.For(0, n, x => Line(x, n));
        Parallel.For(0, n, y => Line(y * n, 1));
        return grid;
    }

    internal float At(float x, float y)
    {
        float fx = Math.Clamp((x - Min) / step, 0, N - 1.001f), fy = Math.Clamp((y - Min) / step, 0, N - 1.001f);
        int ix = (int)fx, iy = (int)fy;
        fx -= ix; fy -= iy;
        int i = iy * N + ix;
        float a = Distance[i] + (Distance[i + 1] - Distance[i]) * fx;
        float b = Distance[i + N] + (Distance[i + N + 1] - Distance[i + N]) * fx;
        return a + (b - a) * fy;
    }

    internal float AlongAt(float x, float y)
    {
        if (Along.Length == 0) return 0;
        int ix = Math.Clamp((int)MathF.Round((x - Min) / step), 0, N - 1), iy = Math.Clamp((int)MathF.Round((y - Min) / step), 0, N - 1);
        return Along[iy * N + ix];
    }
}
