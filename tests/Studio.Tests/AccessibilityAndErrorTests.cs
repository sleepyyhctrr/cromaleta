using System.IO;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class AccessibilityAndErrorTests
{
    [Fact]
    public void HighContrastPaletteUsesSystemColorsAndIgnoresThemeAndAccent() => EngineTests.Sta(() =>
    {
        var reference = Appearance.Resources(1, 0, true);
        Color ColorOf(ResourceDictionary dictionary, string key) =>
            Assert.IsType<SolidColorBrush>(dictionary[key]).Color;
        Assert.Equal(SystemColors.WindowColor, ColorOf(reference, "Canvas"));
        Assert.Equal(SystemColors.WindowColor, ColorOf(reference, "Panel"));
        Assert.Equal(SystemColors.WindowTextColor, ColorOf(reference, "Text"));
        Assert.Equal(SystemColors.HighlightColor, ColorOf(reference, "Accent"));
        Assert.Equal(SystemColors.HighlightColor, ColorOf(reference, "CtaBg"));
        Assert.Equal(SystemColors.HighlightTextColor, ColorOf(reference, "CtaFg"));
        Assert.Equal(SystemColors.GrayTextColor, ColorOf(reference, "Muted"));
        Assert.Equal(SystemColors.ControlColor, ColorOf(reference, "Field"));
        Assert.Equal(SystemColors.ControlTextColor, ColorOf(reference, "Line"));
        foreach (int theme in new[] { 1, 2, 3, 4, 5 })
            foreach (int accent in Enumerable.Range(0, Appearance.Accents.Count))
            {
                var other = Appearance.Resources(theme, accent, true);
                foreach (string key in new[] { "Canvas", "Panel", "Rail", "Card", "Field", "Line", "Text", "Muted", "Grid", "Quiet", "Accent", "CtaBg", "CtaFg", "Tint", "ActivePill", "Track", "Hover", "Danger", "Good" })
                    Assert.Equal(ColorOf(reference, key), ColorOf(other, key));
            }
        return true;
    });

    static readonly Regex ThrownLiteral = new(
        "throw new\\s+[A-Za-z0-9_.<>]+\\s*\\(\\s*\\$?\"((?:[^\"\\\\]|\\\\.)*)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Studio.Core"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root");
    }

    [Fact]
    public void EveryThrownLiteralInCoreAndArtHasAFriendlyTranslation()
    {
        var root = RepositoryRoot();
        var literals = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string folder in new[] { Path.Combine("src", "Studio.Core"), Path.Combine("src", "Studio.Art") })
            foreach (string file in Directory.EnumerateFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
                foreach (Match match in ThrownLiteral.Matches(File.ReadAllText(file)))
                    literals.Add(Regex.Unescape(match.Groups[1].Value));
        Assert.True(literals.Count >= 35, $"Only {literals.Count} thrown literals found");
        foreach (string literal in literals)
            foreach (UiLanguage language in Enum.GetValues<UiLanguage>())
            {
                string friendly = language.Error(literal) ?? "";
                Assert.False(string.IsNullOrWhiteSpace(friendly), $"{language}: empty for {literal}");
                Assert.NotEqual(literal, friendly);
                Assert.Equal(friendly, language.Text(literal));
            }
        var missingChinese = literals.Where(l => Chinese.Text(l) == l).ToArray();
        Assert.True(missingChinese.Length == 0, "Missing Chinese error translations: " + string.Join(" | ", missingChinese));
        foreach (string literal in literals)
        {
            string es = UiLanguage.Spanish.Error(literal)!;
            string en = UiLanguage.English.Error(literal)!;
            string zh = UiLanguage.SimplifiedChinese.Error(literal)!;
            Assert.NotEqual(es, en);
            Assert.NotEqual(en, zh);
            Assert.NotEqual(es, zh);
        }
    }

    [Fact]
    public void FriendlySeparatesBilingualMessagesAndNeverLeaksPathsOrRawEnglish()
    {
        const string details = "f27da913-148c-4246-85d8-70fd99176647 · Disk full";
        string manual = "Manual review required / Revisar en Historial · " + details;
        Assert.Equal("Manual review required · " + details, UiLanguage.English.Error(manual));
        Assert.Equal("Revisión manual necesaria · " + details, UiLanguage.Spanish.Error(manual));
        Assert.Equal("请在历史记录中手动检查 · " + details, UiLanguage.SimplifiedChinese.Error(manual));
        const string moved = "The folder was moved or is unavailable. Restore it manually. / La carpeta se movió o no está disponible. Restáurala a mano.";
        Assert.Equal("The folder was moved or is unavailable. Restore it manually.", UiLanguage.English.Error(moved));
        Assert.Equal("La carpeta se movió o no está disponible. Restáurala a mano.", UiLanguage.Spanish.Error(moved));
        Assert.DoesNotContain("folder", UiLanguage.SimplifiedChinese.Error(moved)!, StringComparison.OrdinalIgnoreCase);
        foreach (var language in Enum.GetValues<UiLanguage>())
        {
            string secret = language.Friendly(new Exception("boom at C:\\Users\\private\\secret.txt"));
            Assert.DoesNotContain("C:\\Users", secret);
            Assert.DoesNotContain("boom", secret);
            Assert.DoesNotContain("secret", secret);
        }
        foreach (var language in new[] { UiLanguage.Spanish, UiLanguage.SimplifiedChinese })
        {
            Assert.DoesNotContain("Access", language.Friendly(new UnauthorizedAccessException("Access to the path 'C:\\private' is denied.")));
            Assert.DoesNotContain("Access", language.Friendly(new Win32Exception(5)));
            Assert.DoesNotContain("used by another process", language.Friendly(new IOException("The process cannot access the file because it is being used by another process.", unchecked((int)0x80070020))));
            Assert.DoesNotContain("space", language.Friendly(new IOException("There is not enough space on the disk.", unchecked((int)0x80070070))), StringComparison.OrdinalIgnoreCase);
        }
        Assert.Contains("uso", UiLanguage.Spanish.Friendly(new IOException("locked", unchecked((int)0x80070020))), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("espacio", UiLanguage.Spanish.Friendly(new IOException("full", unchecked((int)0x80070070))), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("demasiado larga", UiLanguage.Spanish.Friendly(new PathTooLongException("C:\\x")));
        Assert.NotEqual(UiLanguage.English.Friendly(new DirectoryNotFoundException("C:\\x")), UiLanguage.Spanish.Friendly(new DirectoryNotFoundException("C:\\x")));
        Assert.NotEqual(UiLanguage.English.Friendly(new Win32Exception(5)), UiLanguage.SimplifiedChinese.Friendly(new Win32Exception(5)));
    }

    [Fact]
    public void QuickPaletteMatchesTactileCraftAndElementalFavoritesByLibraryKey()
    {
        var tactile = Catalog.All.First(d => d.Collection == "Tactile");
        var craft = Catalog.All.First(d => d.Collection == "Craft");
        var elemental = Catalog.All.First(d => d.Collection == "Elemental");
        var classic = Catalog.All.First(d => d.Collection is not ("Tactile" or "Craft" or "Elemental"));
        var favorites = new[] { MainWindow.FavKey(tactile), MainWindow.FavKey(craft), MainWindow.FavKey(elemental), MainWindow.FavKey(classic) };
        Assert.StartsWith("id:", MainWindow.FavKey(tactile));
        Assert.StartsWith("id:", MainWindow.FavKey(craft));
        Assert.StartsWith("id:", MainWindow.FavKey(elemental));
        var palette = QuickWindow.ComposePalette([], favorites, null, Catalog.All);
        Assert.Equal(12, palette.Count);
        Assert.Equal(new[] { tactile, craft, elemental, classic }, palette.Take(4).ToArray());
        // A raw symbol key still resolves for classic designs, and a preset takes precedence.
        var preset = classic with { Name = "Mine", English = "Mine", Collection = "Presets" };
        var withPreset = QuickWindow.ComposePalette([preset], [classic.Symbol], null, Catalog.All);
        Assert.Equal(preset, withPreset[0]);
        Assert.Equal(classic, withPreset[1]);
    }
}
