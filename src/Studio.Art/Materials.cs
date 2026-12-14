using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

// Pure procedural 256x256 surface material generator (zero external bitmaps, cached & frozen once per material).
internal static class Materials
{
    private const int Size = 256;
    private static readonly Lazy<BitmapSource> GrainMap = new(BuildGrain);
    private static readonly Lazy<BitmapSource> MagmaMap = new(BuildMagma);
    private static readonly Lazy<BitmapSource> ArcticMap = new(BuildArctic);
    private static readonly Lazy<BitmapSource> NebulaMap = new(BuildNebula);
    private static readonly Lazy<BitmapSource> WoodMap = new(BuildWood);
    private static readonly Lazy<BitmapSource> LeatherMap = new(BuildLeather);
    private static readonly Lazy<BitmapSource> BrushedMap = new(BuildBrushed);
    private static readonly Lazy<BitmapSource> CarbonMap = new(BuildCarbon);
    private static readonly Lazy<BitmapSource> AuroraMap = new(BuildAurora);

    public static BitmapSource? Get(Texture texture) => texture switch
    {
        Texture.Grain => GrainMap.Value,
        Texture.Magma => MagmaMap.Value,
        Texture.Arctic => ArcticMap.Value,
        Texture.Nebula => NebulaMap.Value,
        Texture.Wood => WoodMap.Value,
        Texture.Leather => LeatherMap.Value,
        Texture.Brushed => BrushedMap.Value,
        Texture.Carbon => CarbonMap.Value,
        Texture.Aurora => AuroraMap.Value,
        _ => null
    };

    private static BitmapSource FromPixels(byte[] bgra, int size = Size)
    {
        var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Pbgra32, null, bgra, size * 4);
        bmp.Freeze();
        return bmp;
    }

    private static void SetPremul(byte[] buf, int idx, double r, double g, double b, double a)
    {
        double alpha = Math.Clamp(a, 0, 1);
        buf[idx] = (byte)Math.Clamp(Math.Round(b * alpha * 255), 0, 255);
        buf[idx + 1] = (byte)Math.Clamp(Math.Round(g * alpha * 255), 0, 255);
        buf[idx + 2] = (byte)Math.Clamp(Math.Round(r * alpha * 255), 0, 255);
        buf[idx + 3] = (byte)Math.Clamp(Math.Round(alpha * 255), 0, 255);
    }

    private static double Hash2(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFF) / (double)0x01000000;
        }
    }

    private static double Smooth(double t) => t * t * (3 - 2 * t);

    private static double ValueNoise(double x, double y, int seed)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = Smooth(x - x0), fy = Smooth(y - y0);
        double a = Hash2(x0, y0, seed), b = Hash2(x0 + 1, y0, seed);
        double c = Hash2(x0, y0 + 1, seed), d = Hash2(x0 + 1, y0 + 1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    private static double Fbm(double x, double y, int seed, int octaves = 4)
    {
        double sum = 0, amp = 0.5, freq = 1;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * ValueNoise(x * freq, y * freq, seed + i * 31);
            freq *= 2.02;
            amp *= 0.5;
        }
        return sum;
    }

    private static (double d1, double d2, double cellHash) Voronoi(double x, double y, int seed)
    {
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        double d1 = 99, d2 = 99, ch = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                double px = gx + 0.14 + 0.72 * Hash2(gx, gy, seed);
                double py = gy + 0.14 + 0.72 * Hash2(gx, gy, seed + 17);
                double vx = px - x, vy = py - y;
                double distSq = vx * vx + vy * vy;
                if (distSq < d1) { d2 = d1; d1 = distSq; ch = Hash2(gx, gy, seed + 53); }
                else if (distSq < d2) d2 = distSq;
            }
        return (Math.Sqrt(d1), Math.Sqrt(d2), ch);
    }

    private static BitmapSource BuildGrain()
    {
        const int s = 128;
        var buf = new byte[s * s * 4];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                double n = Hash2(x, y, 791);
                if (n > 0.72) SetPremul(buf, (y * s + x) * 4, 1, 1, 1, (n - 0.72) * 0.42);
                else if (n < 0.22) SetPremul(buf, (y * s + x) * 4, 0, 0, 0, (0.22 - n) * 0.34);
            }
        return FromPixels(buf, s);
    }

    // Volcanic basalt plates with glowing molten magma fissures
    private static BitmapSource BuildMagma()
    {
        var buf = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
        {
            double ny = y / (double)Size;
            for (int x = 0; x < Size; x++)
            {
                double nx = x / (double)Size;
                double warpX = (Fbm(nx * 5.5, ny * 5.5, 11, 3) - 0.5) * 0.52;
                double warpY = (Fbm(nx * 5.5 + 3.7, ny * 5.5 + 1.9, 23, 3) - 0.5) * 0.52;
                var (d1, d2, ch) = Voronoi(nx * 5.8 + warpX, ny * 5.8 + warpY, 101);
                double edge = d2 - d1;
                double heatWave = 0.65 + 0.55 * Fbm(nx * 4.2, ny * 4.2, 77, 3);
                double glow = Math.Clamp(1.0 - edge / (0.19 * heatWave), 0, 1);
                double core = Math.Pow(Math.Clamp(1.0 - edge / (0.068 * heatWave), 0, 1), 1.6);
                double rockTex = Fbm(nx * 24, ny * 24, 307, 3);

                // Charred obsidian basalt plate + subtle rocky highlights
                double r = 0.08 + 0.09 * rockTex + 0.04 * ch;
                double g = 0.06 + 0.06 * rockTex + 0.03 * ch;
                double b = 0.08 + 0.07 * rockTex + 0.04 * ch;

                // Incandescent lava progression: deep crimson -> blazing orange -> yellow-white core
                double g2 = glow * glow;
                r = r * (1 - glow) + (0.96 * glow + 0.35 * core);
                g = g * (1 - g2) + (0.34 * g2 + 0.68 * core);
                b = b * (1 - g2) + (0.04 * g2 + 0.36 * core);

                // Fine ember sparks near hot veins
                double spark = Hash2(x, y, 911);
                if (glow > 0.22 && spark > 0.992) { r = 1; g = 0.88; b = 0.45; }

                SetPremul(buf, (y * Size + x) * 4, r, g, b, 0.94);
            }
        }
        return FromPixels(buf);
    }

    // Translucent glacial ice with crystalline fracture veins & frost shimmer
    private static BitmapSource BuildArctic()
    {
        var buf = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
        {
            double ny = y / (double)Size;
            for (int x = 0; x < Size; x++)
            {
                double nx = x / (double)Size;
                double wx = (Fbm(nx * 7, ny * 7, 41, 3) - 0.5) * 0.28;
                double wy = (Fbm(nx * 7 + 5.1, ny * 7 + 2.3, 59, 3) - 0.5) * 0.28;
                var (d1, d2, ch) = Voronoi(nx * 4.4 + wx, ny * 4.4 + wy, 211);
                double edge = d2 - d1;
                double crack = Math.Pow(Math.Clamp(1.0 - edge / 0.055, 0, 1), 1.8);
                double subCrack = Math.Pow(Math.Clamp(1.0 - edge / 0.16, 0, 1), 2.4) * 0.35;
                double frost = Fbm(nx * 14, ny * 14, 229, 3);
                double facet = 0.72 + 0.22 * ch + 0.14 * (1 - ny);

                double r = 0.76 * facet + 0.24 * crack + 0.10 * frost;
                double g = 0.88 * facet + 0.16 * crack + 0.10 * frost;
                double b = 0.98 * facet + 0.08 * crack + 0.08 * frost;
                double a = 0.34 + 0.56 * crack + 0.26 * subCrack + 0.18 * frost * (1 - ny * 0.45);
                SetPremul(buf, (y * Size + x) * 4, r, g, b, a);
            }
        }
        return FromPixels(buf);
    }

    // Deep cosmic spiral galaxy nebula + crisp starfield
    private static BitmapSource BuildNebula()
    {
        var buf = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
        {
            double ny = (y - 146.0) / 108.0;
            for (int x = 0; x < Size; x++)
            {
                double nx = (x - 128.0) / 118.0;
                double rad = Math.Sqrt(nx * nx + ny * ny * 1.45);
                double ang = Math.Atan2(ny * 1.2, nx);
                double swirl = Math.Sin(ang * 2.0 + rad * 5.2 + Fbm(nx * 2.4 + 4, ny * 2.4 + 4, 401, 4) * 3.4);
                double arm = Math.Pow(Math.Clamp(swirl * 0.5 + 0.5, 0, 1), 1.7) * Math.Exp(-rad * 1.15);
                double dust = Fbm(nx * 3.2 + 9, ny * 3.2 + 2, 431, 4);
                double core = Math.Exp(-rad * rad * 7.5);

                double r = 0.04 + 0.28 * arm * dust + 0.38 * Math.Pow(dust, 2.2) * Math.Exp(-rad * 0.7) + 0.78 * core;
                double g = 0.06 + 0.52 * arm + 0.18 * dust * Math.Exp(-rad * 0.9) + 0.88 * core;
                double b = 0.16 + 0.82 * arm + 0.45 * dust * Math.Exp(-rad * 0.6) + 0.98 * core;

                // Twinkling crisp stars
                double st = Hash2(x, y, 503);
                if (st > 0.9965)
                {
                    double br = 0.65 + (st - 0.9965) * 100;
                    r = Math.Min(1, r + br);
                    g = Math.Min(1, g + br);
                    b = Math.Min(1, b + br * 1.05);
                }
                else if (st > 0.992 && Hash2(x + 3, y - 2, 509) > 0.75)
                {
                    r = Math.Min(1, r + 0.35); g = Math.Min(1, g + 0.42); b = Math.Min(1, b + 0.55);
                }

                SetPremul(buf, (y * Size + x) * 4, r, g, b, 0.95);
            }
        }
        return FromPixels(buf);
    }

    // Organic flowing satin timber veneer (alpha overlay so it works over oak, walnut, or painted wood)
    private static BitmapSource BuildWood()
    {
        const int s = 128;
        var buf = new byte[s * s * 4];
        for (int y = 0; y < s; y++)
        {
            double ny = y / (double)s;
            for (int x = 0; x < s; x++)
            {
                double nx = x / (double)s;
                double flow = Fbm(nx * 1.4, ny * 4.8, 601, 3) * 1.35;
                double rings = Math.Sin((ny * 15.0 + flow * 2.1 + Math.Sin(nx * 3.2) * 0.45) * Math.PI);
                double fiber = ValueNoise(nx * 10, ny * 84, 619);
                double grain = rings * 0.5 + 0.5;
                int idx = (y * s + x) * 4;
                if (grain < 0.50)
                {
                    double strength = (0.50 - grain) * 0.36 + (1 - fiber) * 0.10;
                    SetPremul(buf, idx, 0.16, 0.08, 0.02, strength);
                }
                else
                {
                    double strength = (grain - 0.50) * 0.22 + fiber * 0.09;
                    SetPremul(buf, idx, 1.0, 0.94, 0.82, strength);
                }
            }
        }
        return FromPixels(buf, s);
    }

    // Fine buttery full-grain pebbled leather micro-shading
    private static BitmapSource BuildLeather()
    {
        const int s = 256;
        var buf = new byte[s * s * 4];
        for (int y = 0; y < s; y++)
        {
            double ny = y / (double)s;
            for (int x = 0; x < s; x++)
            {
                double nx = x / (double)s;
                double n1 = ValueNoise(nx * 54.0, ny * 54.0, 709);
                double n2 = ValueNoise(nx * 54.0 - 0.35, ny * 54.0 - 0.35, 709);
                double fine = Hash2(x, y, 719) * 0.25;
                double slope = (n1 - n2) * 1.65;
                int idx = (y * s + x) * 4;
                if (slope > 0) SetPremul(buf, idx, 1, 1, 1, Math.Min(0.16, slope * 0.42 + fine * 0.06));
                else SetPremul(buf, idx, 0.03, 0.02, 0.04, Math.Min(0.19, -slope * 0.48 + fine * 0.08));
            }
        }
        return FromPixels(buf, s);
    }

    // Fine anodized horizontal brushed aluminum micro-grain + satin specular sheen
    private static BitmapSource BuildBrushed()
    {
        const int s = 256;
        var buf = new byte[s * s * 4];
        for (int y = 0; y < s; y++)
        {
            double rowHairline = (Hash2(0, y, 809) - 0.5) * 0.45 + (Hash2(1, y / 2, 811) - 0.5) * 0.25;
            for (int x = 0; x < s; x++)
            {
                double micro = (ValueNoise(x * 0.035, y * 1.6, 821) - 0.5) * 0.35 + rowHairline;
                double sheen = Math.Exp(-Math.Pow((x / (double)s * 0.72 + y / (double)s * 0.42 - 0.54) * 3.4, 2));
                int idx = (y * s + x) * 4;
                double delta = micro * 0.55 + sheen * 0.34;
                if (delta >= 0) SetPremul(buf, idx, 1, 1, 1, Math.Min(0.28, delta * 0.48));
                else SetPremul(buf, idx, 0.04, 0.06, 0.12, Math.Min(0.14, -delta * 0.36));
            }
        }
        return FromPixels(buf, s);
    }

    // Precision 2x2 diagonal twill carbon-fiber weave
    private static BitmapSource BuildCarbon()
    {
        var buf = new byte[Size * Size * 4];
        const int cell = 6;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int gx = x / cell, gy = y / cell;
                int lx = x % cell, ly = y % cell;
                bool warp = ((gx + gy) & 1) == 0;
                double u = (warp ? lx : ly) / (double)(cell - 1);
                double v = (warp ? ly : lx) / (double)(cell - 1);
                double shade = Math.Sin(u * Math.PI) * (0.45 + 0.55 * (1 - v * 0.65));
                int idx = (y * Size + x) * 4;
                if (warp) SetPremul(buf, idx, 0.92, 0.95, 1.0, 0.06 + 0.24 * shade);
                else SetPremul(buf, idx, 0.02, 0.03, 0.05, 0.18 + 0.34 * (1 - shade));
            }
        return FromPixels(buf);
    }

    // Flowing iridescent boreal aurora silk waves
    private static BitmapSource BuildAurora()
    {
        const int s = 128;
        var buf = new byte[s * s * 4];
        for (int y = 0; y < s; y++)
        {
            double ny = y / (double)s;
            for (int x = 0; x < s; x++)
            {
                double nx = x / (double)s;
                double wave1 = Math.Exp(-Math.Pow((ny - 0.46 - 0.14 * Math.Sin(nx * 5.2 + 0.6)) * 5.2, 2));
                double wave2 = Math.Exp(-Math.Pow((ny - 0.68 - 0.12 * Math.Cos(nx * 4.4 - 0.4)) * 5.8, 2));
                double shimmer = 0.72 + 0.28 * Fbm(nx * 8, ny * 6, 941, 3);
                double r = (0.18 * wave1 + 0.88 * wave2) * shimmer;
                double g = (0.96 * wave1 + 0.36 * wave2) * shimmer;
                double b = (0.76 * wave1 + 0.96 * wave2) * shimmer;
                double a = Math.Clamp((wave1 * 0.64 + wave2 * 0.56) * shimmer, 0, 0.78);
                SetPremul(buf, (y * s + x) * 4, r, g, b, a);
            }
        }
        return FromPixels(buf, s);
    }
}
