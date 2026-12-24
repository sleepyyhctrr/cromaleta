using System.Windows.Media;
using Studio.App;
using Xunit;

namespace Studio.Core.Tests;

public sealed class AppearanceTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void AccentIsReadableOnEachSurface(int theme) => EngineTests.Sta(() =>
    {
        foreach (var (index, option) in Appearance.Accents.Index())
        {
            var dictionary = Appearance.Resources(theme, index);
            Color ColorOf(string key) => Assert.IsType<SolidColorBrush>(dictionary[key]).Color;
            void Readable(string text, string background, double threshold = 4.5)
            {
                double a = Luminance(ColorOf(text)) + .05, b = Luminance(ColorOf(background)) + .05;
                double ratio = Math.Max(a, b) / Math.Min(a, b);
                Assert.True(ratio >= threshold, $"{theme} / {option.English} / {text} on {background}: {ratio:F3}");
            }
            Assert.Equal(ColorOf("Accent"), ColorOf("CtaBg"));
            Readable("CtaFg", "CtaBg");
            foreach (var key in new[] { "Canvas", "Panel", "Card", "Rail", "Field", "ActivePill", "Tint" })
                Readable("Accent", key);
            Readable("Accent", "Track", 3);
            Readable("Muted", "Field");
            foreach (var key in new[] { "Quiet", "Danger", "Good" }) { Readable(key, "Field"); Readable(key, "Panel"); }
        }
        return true;
    });

    static double Luminance(Color c)
    {
        static double Linear(double v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
        return .2126 * Linear(c.R / 255d) + .7152 * Linear(c.G / 255d) + .0722 * Linear(c.B / 255d);
    }
}
