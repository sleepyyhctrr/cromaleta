using System.IO;
using System.Windows.Media;

namespace Studio.Art;

public enum Harmony { Monochromatic, Analogous, Complementary, Triadic, Tetradic }

public sealed record Palette(string Name, string[] Colors)
{
    public Palette Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 60 || Colors is not { Length: >= 2 and <= 12 })
            throw new InvalidDataException("Palette · 2–12");
        foreach (var color in Colors) ColorsEx.Parse(color);
        return this;
    }

    public static string[] Generate(string seed, Harmony harmony, int count)
    {
        if (count is < 2 or > 12 || !Enum.IsDefined(harmony)) throw new ArgumentOutOfRangeException();
        var (h, s, l) = ColorsEx.Hsl(ColorsEx.Parse(seed));
        int families = harmony switch
        {
            Harmony.Monochromatic => 1,
            Harmony.Complementary => 2,
            Harmony.Triadic => 3,
            Harmony.Tetradic => 4,
            _ => count
        };
        var colors = new string[count];
        colors[0] = seed.ToUpperInvariant();
        for (int i = 1; i < count; i++)
        {
            double offset = harmony == Harmony.Analogous
                ? (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * Math.Min(30, 120d / count)
                : i % families * 360d / families;
            int band = i / families;
            double direction = l > .5 ? -1 : 1;
            double lightness = Math.Clamp(l, .22, .78);
            if (band != 0)
            {
                double range = direction > 0 ? .92 - l : l - .08;
                lightness = l + direction * range * band / ((count - 1) / families);
            }
            colors[i] = ColorsEx.Hex(ColorsEx.FromHsl((h + offset + 360) % 360,
                harmony == Harmony.Monochromatic ? s : Math.Max(s, .35), lightness));
        }
        return colors;
    }

    public static Design Tint(Design style, string hex)
    {
        var c = ColorsEx.Parse(hex);
        return style with
        {
            Color = hex, Middle = null,
            End = ColorsEx.Hex(ColorsEx.Mix(c, System.Windows.Media.Colors.Black, .26))
        };
    }
}
