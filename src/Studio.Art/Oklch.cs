using System.Windows.Media;

namespace Studio.Art;

/// <summary>OKLCH, the polar form of Ottosson's OKLab: the same distance means the same difference to an eye.</summary>
public static class Oklch
{
    public readonly record struct Shade(double L, double C, double H);

    public static Shade Of(Color color)
    {
        double r = Linear(color.R), g = Linear(color.G), b = Linear(color.B);
        double l = Math.Cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b);
        double m = Math.Cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b);
        double s = Math.Cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
        double lightness = .2104542553 * l + .7936177850 * m - .0040720468 * s;
        double a = 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s;
        double beta = .0259040371 * l + .7827717662 * m - .8086757660 * s;
        double hue = Math.Atan2(beta, a) * 180 / Math.PI;
        return new(Math.Clamp(lightness, 0, 1), Math.Sqrt(a * a + beta * beta), (hue + 360) % 360);
    }

    public static bool Fits(double l, double c, double h)
    {
        var (r, g, b) = ToLinear(l, c, h);
        return r is >= -1e-4 and <= 1.0001 && g is >= -1e-4 and <= 1.0001 && b is >= -1e-4 and <= 1.0001;
    }

    /// <summary>Painters' gamut mapping: keep lightness and hue, shrink chroma until the shade fits sRGB.</summary>
    public static Color Rgb(double l, double c, double h)
    {
        l = Math.Clamp(l, 0, 1);
        c = Math.Max(0, c);
        if (!Fits(l, c, h))
        {
            double low = 0, high = c;
            for (int i = 0; i < 24; i++)
            {
                double mid = (low + high) / 2;
                if (Fits(l, mid, h)) low = mid; else high = mid;
            }
            c = low;
        }
        var (r, g, b) = ToLinear(l, c, h);
        return Color.FromRgb(Eight(r), Eight(g), Eight(b));
    }

    public static string Hex(double l, double c, double h) => ColorsEx.Hex(Rgb(l, c, h));

    /// <summary>WCAG contrast ratio, the measure used for legibility of the symbol over the body.</summary>
    public static double Contrast(Color a, Color b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    /// <summary>Perceptual distance in OKLab: two shades at 0.05 are clearly different on screen.</summary>
    public static double Delta(Color a, Color b)
    {
        var p = Of(a); var q = Of(b);
        double ax = p.C * Math.Cos(p.H * Math.PI / 180), ay = p.C * Math.Sin(p.H * Math.PI / 180);
        double bx = q.C * Math.Cos(q.H * Math.PI / 180), by = q.C * Math.Sin(q.H * Math.PI / 180);
        double dl = p.L - q.L;
        return Math.Sqrt(dl * dl + (ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    }

    public static double Luminance(Color c) => .2126 * Linear(c.R) + .7152 * Linear(c.G) + .0722 * Linear(c.B);

    private static (double R, double G, double B) ToLinear(double l, double c, double h)
    {
        double a = c * Math.Cos(h * Math.PI / 180), b = c * Math.Sin(h * Math.PI / 180);
        double x = l + .3963377774 * a + .2158037573 * b;
        double y = l - .1055613458 * a - .0638541728 * b;
        double z = l - .0894841775 * a - 1.2914855480 * b;
        double x3 = x * x * x, y3 = y * y * y, z3 = z * z * z;
        return (4.0767416621 * x3 - 3.3077115913 * y3 + .2309699292 * z3,
                -1.2684380046 * x3 + 2.6097574011 * y3 - .3413193763 * z3,
                -.0041960863 * x3 - .7034186147 * y3 + 1.7076147010 * z3);
    }

    private static double Linear(byte v)
    {
        double c = v / 255d;
        return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
    }

    private static byte Eight(double v) => (byte)Math.Clamp(Math.Round(255 * (v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055)), 0, 255);
}
