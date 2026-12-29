using SkiaSharp;
using SkiaSharp.HarfBuzz;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Media;

// Selawik has the metrics of Segoe UI, so labels and layouts keep their size on every system.
public sealed class FontFamily(string source)
{
    public string Source { get; } = source;
    internal const string Text = "Cromaleta Sans", Icons = "Cromaleta Icons";
    // Set with the theme. See Assets/Fonts/build_text.py for why text needs two grades.
    public static bool OnDark { get; set; } = true;
    internal string Bundled => Source.Contains("Icons", StringComparison.Ordinal) || Source.Contains("MDL2", StringComparison.Ordinal) ? Icons : Text;
    public static implicit operator Avalonia.Media.FontFamily(FontFamily f) => new(f.Bundled == Icons
        ? "fonts:cromaleta#Cromaleta Icons"
        : "fonts:cromaleta#Cromaleta Sans" + (OnDark ? " Dark" : "") + ", Noto Sans, Noto Sans CJK SC, PingFang SC, Helvetica Neue, sans-serif");
}

public sealed record Typeface(FontFamily Family, FontStyle Style, FontWeight Weight, FontStretch Stretch)
{
    public Typeface(string familyName) : this(new FontFamily(familyName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal) { }
}

public static class BundledFonts
{
    static readonly ConcurrentDictionary<string, SKTypeface?> Loaded = new();
    static readonly Assembly Home = typeof(BundledFonts).Assembly;
    public static IEnumerable<string> Files => Home.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.Ordinal));
    public static Stream Open(string name) => Home.GetManifestResourceStream(name)!;

    static SKTypeface? Load(string name) => Loaded.GetOrAdd(name, static n =>
    {
        using var stream = Home.GetManifestResourceStream(n);
        return stream == null ? null : SKTypeface.FromStream(stream);
    });
    internal static SKTypeface Get(Typeface face)
    {
        string file = face.Family.Bundled == FontFamily.Icons ? "CromaletaIcons.ttf"
            : face.Weight.Value >= 700 ? "CromaletaSans-Bold.ttf" : face.Weight.Value >= 600 ? "CromaletaSans-SemiBold.ttf" : "CromaletaSans-Regular.ttf";
        return Load(file) ?? throw new FileNotFoundException(file);
    }
}

public sealed class FormattedText
{
    readonly SKTypeface main;
    readonly SKFontStyle style;
    readonly Brush ink;
    readonly string text;
    double size;
    List<(SKTypeface Face, string Text, float X)> runs = [];
    float width, ascent, height;

    public FormattedText(string text, CultureInfo culture, FlowDirection direction, Typeface typeface, double size, Brush ink, double pixelsPerDip)
    {
        this.text = text; this.ink = ink; this.size = size;
        main = BundledFonts.Get(typeface);
        style = new SKFontStyle(typeface.Weight.Value, (int)SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
        Measure();
    }
    public double Width => width;
    public double Height => height;
    public void SetFontSize(double value) { size = value; Measure(); }

    static SKFont Font(SKTypeface face, double size) => new(face, (float)size) { Subpixel = true, Hinting = SKFontHinting.None, Edging = SKFontEdging.Antialias };

    void Measure()
    {
        // Split by grapheme, so an emoji or an accent never loses its base character to another font.
        var parts = new List<(SKTypeface Face, string Text)>();
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            string element = elements.GetTextElement();
            int code = char.ConvertToUtf32(element, 0);
            bool emoji = element.Contains('\uFE0F') || code is >= 0x1F000 and <= 0x1FAFF;
            var face = !emoji && main.ContainsGlyph(code) ? main
                : SKFontManager.Default.MatchCharacter(null, style, emoji ? ["und-Zsye"] : null, code) ?? main;
            if (parts.Count > 0 && (parts[^1].Face.Handle == face.Handle || string.IsNullOrWhiteSpace(element))) parts[^1] = (parts[^1].Face, parts[^1].Text + element);
            else parts.Add((face, element));
        }
        runs = [];
        width = 0;
        foreach (var (face, part) in parts)
        {
            using var font = Font(face, size);
            using var shaper = new SKShaper(face);
            runs.Add((face, part, width));
            width += shaper.Shape(part, font).Width;
        }
        using var metrics = Font(main, size);
        ascent = -metrics.Metrics.Ascent;
        height = ascent + metrics.Metrics.Descent + metrics.Metrics.Leading;
    }

    internal void Draw(SKCanvas canvas, Point origin)
    {
        using var paint = new SKPaint { IsAntialias = true };
        if (!ink.Apply(paint, new SKRect(0, 0, width, height))) return;
        foreach (var (face, part, x) in runs)
        {
            using var font = Font(face, size);
            using var shaper = new SKShaper(face);
            canvas.DrawShapedText(shaper, part, (float)origin.X + x, (float)origin.Y + ascent, SKTextAlign.Left, font, paint);
        }
        paint.Shader?.Dispose();
    }
}
