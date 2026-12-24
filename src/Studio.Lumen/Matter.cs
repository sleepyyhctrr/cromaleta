using System.Numerics;

namespace Studio.Lumen;

public enum Matter { Satin, Glass, Steel, Leather, Magma, Wax, Wood, Porcelain, Paper }

/// <summary>What a point of a surface is made of, before any light reaches it.</summary>
internal struct Sample
{
    internal float Height, Rough, Metal, Occlusion;
    internal Vector3 Albedo, Glow;
}

internal static class Noise
{
    internal static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }
    }
    internal static float Value(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        a += (b - a) * fx; c += (d - c) * fx;
        return a + (c - a) * fy;
    }
    internal static float Fbm(float x, float y, int seed, int octaves)
    {
        float sum = 0, amp = .5f;
        for (int i = 0; i < octaves; i++) { sum += amp * Value(x, y, seed + i); x = x * 2.03f + 17.1f; y = y * 2.03f - 9.7f; amp *= .5f; }
        return sum;
    }
    /// <summary>Distance to the nearest cell border and an identifier for the cell.</summary>
    internal static (float Border, float Center, float Id) Cells(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float best = 9, bx = 0, by = 0, id = 0;
        Span<Vector2> near = stackalloc Vector2[9];
        int n = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                var c = new Vector2(ix + i + .15f + .7f * Hash(ix + i, iy + j, seed) - x, iy + j + .15f + .7f * Hash(ix + i, iy + j, seed + 57) - y);
                near[n++] = c;
                float q = c.LengthSquared();
                if (q < best) { best = q; bx = c.X; by = c.Y; id = Hash(ix + i, iy + j, seed + 91); }
            }
        var m = new Vector2(bx, by);
        float border = 9;
        foreach (var c in near)
        {
            var d = c - m;
            if (d.LengthSquared() < 1e-6f) continue;
            border = MathF.Min(border, Vector2.Dot((m + c) * .5f, Vector2.Normalize(d)));
        }
        return (border, MathF.Sqrt(best), id);
    }
    internal static float Step(float a, float b, float x)
    {
        x = Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }
}

internal static class Matters
{
    internal static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);

    /// <summary>The fire keeps the hue of the design when it has one. Grey and very dark designs burn orange.</summary>
    internal static Vector3 Ember(Vector3 color)
    {
        float high = MathF.Max(color.X, MathF.Max(color.Y, color.Z)), low = MathF.Min(color.X, MathF.Min(color.Y, color.Z));
        float chroma = high <= 0 ? 0 : (high - low) / high;
        var pure = high <= 0 ? Vector3.Zero : (color - new Vector3(low * .85f)) / MathF.Max(1e-4f, high - low * .85f);
        return Mix(new(1f, .13f, .015f), pure, Noise.Step(.45f, .8f, chroma) * Noise.Step(.05f, .22f, high));
    }

    /// <param name="detail">0 at the smallest sizes, 1 when there is room for the finest grain.</param>
    internal static Sample At(Matter matter, float x, float y, float d, float along, Vector3 color, float detail)
    {
        var s = new Sample { Albedo = color, Rough = .42f, Occlusion = 1 };
        switch (matter)
        {
            case Matter.Satin:
                s.Rough = .36f;
                s.Height = detail * .05f * Noise.Value(x * 1.7f, y * 1.7f, 3);
                break;
            case Matter.Glass:
                s.Rough = .05f;
                s.Height = detail * .55f * Noise.Fbm(x * .022f, y * .03f, 11, 2);
                break;
            case Matter.Steel:
            {
                s.Metal = 1;
                float line = Noise.Value(x * .02f, y * 1.9f, 5) * .55f + Noise.Value(x * .05f, y * 3.7f, 6) * .45f;
                s.Rough = .17f + detail * .1f * line;
                s.Height = detail * .035f * line;
                s.Albedo = Mix(color, new(.86f, .87f, .88f), .2f) * 1.12f * (1 - detail * .2f * (1 - line));
                break;
            }
            case Matter.Leather:
            {
                float wx = x + 5 * Noise.Value(x * .05f, y * .05f, 21), wy = y + 5 * Noise.Value(x * .05f, y * .05f, 22);
                var big = Noise.Cells(wx * .135f, wy * .135f, 23);
                var small = Noise.Cells(wx * .31f, wy * .31f, 24);
                float grain = Noise.Step(0, .24f, big.Border) * .72f + Noise.Step(0, .2f, small.Border) * .28f;
                s.Height = detail * 1.05f * grain + 1.1f * Noise.Fbm(x * .02f, y * .02f, 25, 2);
                s.Occlusion = 1 - detail * .42f * (1 - grain);
                s.Rough = .46f + .16f * (1 - grain) + .08f * big.Id;
                s.Albedo = color * (.8f + .26f * Noise.Fbm(x * .03f, y * .03f, 26, 3) + .1f * big.Id);
                // Stitches follow the outline at a fixed inset, each one a small thread capsule in its own groove.
                const float inset = 11.5f, pitch = 9.2f;
                float across = d - inset, u = along / pitch;
                float local = (u - MathF.Floor(u) - .5f) * pitch;
                float groove = MathF.Exp(-across * across / 7f);
                s.Height -= 1.5f * groove;
                s.Occlusion *= 1 - .4f * groove;
                float lx = MathF.Max(MathF.Abs(local) - 2.1f, 0), ly = across + local * .16f;
                float thread = 1.45f - MathF.Sqrt(lx * lx + ly * ly);
                if (thread > 0)
                {
                    float k = Noise.Step(0, .55f, thread);
                    s.Height += k * (1.4f + 1.5f * MathF.Sqrt(MathF.Min(1, thread / 1.45f)) + .22f * MathF.Sin(local * 4.2f + across * 2.4f));
                    s.Albedo = Mix(s.Albedo, Mix(color, new(.93f, .84f, .68f), .84f), k);
                    s.Rough = .72f; s.Occlusion = Math.Max(s.Occlusion, .92f * k);
                }
                break;
            }
            case Matter.Magma:
            {
                // Fewer, larger plates when the icon is tiny.
                float zoom = .0125f + .01f * detail;
                float wx = x + 24 * (Noise.Fbm(x * .03f, y * .03f, 31, 4) - .47f), wy = y + 24 * (Noise.Fbm(x * .03f, y * .03f, 32, 4) - .47f);
                var c = Noise.Cells(wx * zoom + .3f, wy * zoom * 1.15f, 33);
                float w = c.Border / zoom; // design units from the crack
                // The crust is cold in places: some cracks have closed and only a few still run hot.
                float heat = Noise.Step(.3f, .66f, Noise.Fbm(x * .0125f + 3, y * .0125f, 36, 2) + .24f * (y / 256));
                float open = (.35f + 2.1f * heat) * (.6f + .8f * Noise.Value(x * .06f, y * .06f, 34)) + (1 - detail) * 1.6f;
                float rock = Noise.Fbm(x * .085f, y * .085f, 35, 5);
                float plate = Noise.Step(open * .4f, open * .5f + 8, w);
                s.Height = 5.2f * plate + detail * 6.5f * rock * (.3f + .7f * plate) + 1.6f * c.Id;
                s.Albedo = Mix(new(.03f, .026f, .029f), new(.075f, .06f, .058f), rock * 1.3f - .2f);
                s.Rough = .56f - .16f * rock;
                float core = MathF.Exp(-w * w / (open * open)), halo = MathF.Exp(-w / (2.5f + 6.5f * heat));
                var ember = Ember(color); var hot = Mix(ember, new(1f, .5f, .08f), ember.X > .5f ? .5f : .12f);
                s.Glow = (.12f + .88f * heat) * (core * Mix(ember, hot * 1.3f, core * heat) + halo * halo * .4f * ember);
                s.Occlusion = .4f + .6f * plate;
                break;
            }
            case Matter.Wax:
                s.Rough = .3f + .1f * Noise.Fbm(x * .06f, y * .06f, 41, 2);
                s.Height = 2.6f * Noise.Fbm(x * .024f, y * .024f, 42, 2) + detail * .16f * Noise.Fbm(x * .3f, y * .3f, 43, 2);
                s.Albedo = color * (.94f + .1f * Noise.Fbm(x * .03f, y * .03f, 44, 2));
                break;
            case Matter.Wood:
            {
                // One plank cut along the grain: long, nearly parallel rings around a slow swell.
                float swell = 34 * Noise.Fbm(x * .0042f + 2, y * .011f, 51, 2);
                float ring = (y + swell) * .062f;
                float band = ring - MathF.Floor(ring);
                float late = Noise.Step(.2f, .9f, band) * (1 - Noise.Step(.9f, 1f, band));
                late *= .45f + .55f * Noise.Hash((int)MathF.Floor(ring), 0, 56);
                float fibre = Noise.Value(x * .02f, y * 1.3f, 52) * .55f + Noise.Value(x * .045f, y * 2.9f, 53) * .45f;
                float pore = Noise.Step(.8f, .93f, Noise.Value(x * .05f, y * 1.25f, 54));
                // Any other colour is paint: it stays as chosen and only hints at the timber below.
                float warm = Noise.Step(0, .12f, color.X - color.Z);
                var timber = color;
                float show = (.35f + .65f * detail) * (.22f + .78f * warm);
                s.Albedo = Mix(timber * 1.12f, timber * timber * 1.1f + timber * .32f, show * .62f * late) * (1 - detail * (.3f + .7f * warm) * (.13f * fibre + .22f * pore));
                s.Height = detail * (.14f * fibre - .28f * pore - .12f * late);
                s.Rough = .38f + .16f * fibre;
                float end = 1 - Noise.Step(1.5f, 7.5f, d);
                s.Albedo *= 1 - .2f * end;
                s.Height *= 1 - end;
                break;
            }
            case Matter.Porcelain:
                s.Rough = .07f;
                s.Height = .7f * Noise.Fbm(x * .017f, y * .017f, 61, 2);
                break;
            case Matter.Paper:
                s.Rough = .92f;
                s.Height = detail * .1f * Noise.Fbm(x * .5f, y * .5f, 71, 2);
                break;
        }
        return s;
    }
}
