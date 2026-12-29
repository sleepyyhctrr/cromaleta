using Avalonia;
using Avalonia.Controls;
using Avalonia.Harfbuzz;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Platform;
using Avalonia.Threading;

namespace System.Windows.Media
{
    /// <summary>WPF's "Display" text, which the Windows interface uses: every letter advances a whole number of screen
    /// pixels, and so does every line. Labels then break, align and end at the same place as on Windows.</summary>
    public static class PixelText
    {
        static double scale = 1;
        public static double Scale
        {
            get => scale;
            set
            {
                if (value <= 0 || Math.Abs(scale - value) < .001) return;
                scale = value;
                Changed?.Invoke();
            }
        }
        internal static event Action? Changed;
        internal static double Round(double length) => Math.Round(length * scale, MidpointRounding.AwayFromZero) / scale;

        // Letters that Windows draws a pixel wider or narrower at one size. Measured by Assets/Fonts/measure/Hinted.cs.
        static readonly Lazy<Dictionary<(string Style, int Eighths), Dictionary<char, int>>> Exceptions = new(() =>
        {
            var all = new Dictionary<(string, int), Dictionary<char, int>>();
            using var reader = new StreamReader(BundledFonts.Open("hinted.txt"));
            while (reader.ReadLine() is { } line)
            {
                var part = line.Split(' ', 3);
                var letters = all[(part[0], int.Parse(part[1], Globalization.CultureInfo.InvariantCulture))] = [];
                for (int i = 0; i + 1 < part[2].Length; i += 2) letters[part[2][i]] = part[2][i + 1] is >= '0' and <= '9' and var up ? up - '0' : -(part[2][i + 1] - 'a' + 1);
            }
            return all;
        });
        // Letter pairs that sit closer or wider, in 1/2048 em. Measured by Assets/Fonts/measure/Pairs.cs.
        static readonly Lazy<Dictionary<string, Dictionary<(char, char), int>>> Pairs = new(() =>
        {
            var all = new Dictionary<string, Dictionary<(char, char), int>>();
            using var reader = new StreamReader(BundledFonts.Open("pairs.txt"));
            while (reader.ReadLine() is { } line)
            {
                var part = line.Split('\t');
                if (!all.TryGetValue(part[0], out var pairs)) all[part[0]] = pairs = [];
                foreach (var item in part.AsSpan(2)) pairs[(part[1][0], item[0])] = int.Parse(item.AsSpan(1), Globalization.CultureInfo.InvariantCulture);
            }
            return all;
        });
        static bool Ours(GlyphTypeface face) => face.FamilyName.StartsWith("Cromaleta Sans", StringComparison.Ordinal);
        static string Style(GlyphTypeface face) => face.Weight >= Avalonia.Media.FontWeight.Bold ? "Bold" : face.Weight >= Avalonia.Media.FontWeight.SemiBold ? "SemiBold" : "Regular";
        static Dictionary<char, int>? Special(GlyphTypeface face, int eighths) => Ours(face) ? Exceptions.Value.GetValueOrDefault((Style(face), eighths)) : null;

        sealed class Shaper(ITextShaperImpl inner) : ITextShaperImpl
        {
            public ITextShaperTypeface CreateTypeface(GlyphTypeface typeface) => inner.CreateTypeface(typeface);
            public ShapedBuffer ShapeText(ReadOnlyMemory<char> text, TextShaperOptions options)
            {
                var buffer = inner.ShapeText(text, options);
                // Windows rounds the letter size to whole pixels first, and each letter's width at that size after.
                double size = options.FontRenderingEmSize, pixels = Math.Max(1, Math.Round(size * scale, MidpointRounding.AwayFromZero));
                // The shaper's own pair spacing is left out: it is not the one Windows uses. Marks and joined scripts keep what the shaper decided.
                double Width(GlyphInfo g) => options.GlyphTypeface.TryGetHorizontalGlyphAdvance(g.GlyphIndex, out ushort design) && design != 0
                    ? (double)design / options.GlyphTypeface.Metrics.DesignEmHeight : g.GlyphAdvance / size;
                var special = Special(options.GlyphTypeface, (int)Math.Round(size * scale * 8));
                var pairs = Ours(options.GlyphTypeface) ? Pairs.Value.GetValueOrDefault(Style(options.GlyphTypeface)) : null;
                for (int i = 0; i < buffer.Length; i++)
                {
                    var g = buffer[i];
                    if (g.GlyphAdvance == 0) continue;
                    double width = Math.Round(Width(g) * pixels, MidpointRounding.AwayFromZero);
                    if (special != null && g.GlyphCluster < text.Length && special.TryGetValue(text.Span[g.GlyphCluster], out int more)) width += more;
                    if (pairs != null && g.GlyphCluster + 1 < text.Length && pairs.TryGetValue((text.Span[g.GlyphCluster], text.Span[g.GlyphCluster + 1]), out int closer))
                        width += Math.Floor(closer * pixels / 2048 + .5);
                    buffer[i] = new GlyphInfo(g.GlyphIndex, g.GlyphCluster, width / scale, g.GlyphOffset);
                }
                return buffer;
            }
        }
        internal static AppBuilder UsePixelText(this AppBuilder builder) => builder.UseTextShapingSubsystem(
            () => AvaloniaLocator.CurrentMutable.Bind<ITextShaperImpl>().ToConstant(new Shaper(new HarfBuzzTextShaper())), "Cromaleta");

        // Follows the screen of the window, also when it moves to a denser one.
        internal static void Follow(TopLevel root)
        {
            root.ScalingChanged += (_, _) => Scale = root.RenderScaling;
            if (root is Avalonia.Controls.Window window) window.Opened += (_, _) => Scale = root.RenderScaling;
            if (root.PlatformImpl != null) Scale = root.RenderScaling;
        }
    }
}

namespace System.Windows.Controls
{
    public class TextBlock : Avalonia.Controls.TextBlock
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.TextBlock);
        double automatic = double.NaN, raise;
        protected override void RenderTextLayout(Avalonia.Media.DrawingContext context, Point origin) => base.RenderTextLayout(context, new Point(origin.X, origin.Y - Media.PixelText.Round(raise)));

        void Fit()
        {
            // A height given by the application stays. Otherwise a line is the font's own height in whole pixels.
            bool chosen = !double.IsNaN(LineHeight) && LineHeight != automatic;
            if (!FontManager.Current.TryGetGlyphTypeface(new Avalonia.Media.Typeface(FontFamily, FontStyle, FontWeight, FontStretch), out var face)) return;
            var m = face.Metrics;
            // Windows rounds the part above the baseline and the part below it, and adds them.
            double unit = FontSize / m.DesignEmHeight, next = Media.PixelText.Round(Math.Abs(m.Ascent) * unit) + Media.PixelText.Round(Math.Abs(m.Descent) * unit);
            // Windows puts the extra room of a tall line under the letters. Avalonia would share it out.
            raise = chosen ? Math.Max(0, LineHeight - next) / 2 : 0;
            if (!chosen && next > 0 && next != automatic) LineHeight = automatic = next;
        }
        protected override Size MeasureOverride(Size available) { Fit(); return base.MeasureOverride(available); }
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        void Again() { InvalidateTextLayout(); InvalidateMeasure(); }
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); Media.PixelText.Changed += Again; }
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); Media.PixelText.Changed -= Again; }
    }
}
