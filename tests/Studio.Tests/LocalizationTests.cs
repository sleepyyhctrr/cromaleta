using Studio.App;
using Studio.Art;
using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Studio.Core.Tests;

public sealed class LocalizationTests
{
    const UiLanguage ChineseUi = UiLanguage.SimplifiedChinese;

    [Theory]
    [InlineData("zh-CN", nameof(UiLanguage.SimplifiedChinese))]
    [InlineData("zh-SG", nameof(UiLanguage.SimplifiedChinese))]
    [InlineData("zh-TW", nameof(UiLanguage.TraditionalChinese))]
    [InlineData("es-MX", nameof(UiLanguage.Spanish))]
    [InlineData("en-US", nameof(UiLanguage.English))]
    public void InitialLanguageFollowsLocale(string locale, string expected)
    {
        Assert.Equal(expected, Localization.DefaultFor(CultureInfo.GetCultureInfo(locale)).ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LegacyPreferencesKeepSavedLanguage(bool english)
    {
        var json = JsonSerializer.Serialize(new { English = english });
        var prefs = JsonSerializer.Deserialize<Preferences>(json)!;
        Assert.Equal(english ? UiLanguage.English : UiLanguage.Spanish, prefs.Language);
    }

    [Theory]
    [InlineData("Presets")]
    [InlineData("Covers")]
    [InlineData("Personal")]
    public void UserNamesMatchingBuiltInLabelsStayUntranslated(string collection)
    {
        var design = new Design { Collection = collection, Name = "Music", English = "Music" };
        Assert.NotEqual("Music", Chinese.Name("Music"));
        Assert.Equal("Music", ChineseUi.Title(design));
        var terms = Chinese.SearchTerms(design with { Shape = Shape.CalculatorDesk, Texture = Texture.Wood });
        Assert.DoesNotContain(Chinese.Name("Music"), terms);
        Assert.Contains("计算器", terms);
        Assert.Contains("木纹", terms);
    }

    [Fact]
    public void ChineseRecoveryWarningPreservesTheEntryAndDiagnostic()
    {
        const string details = "f27da913-148c-4246-85d8-70fd99176647 · Disk full";
        var message = "Manual review required / Revisar en Historial · " + details;
        Assert.Equal("请在历史记录中手动检查 · " + details, ChineseUi.Error(message));
        Assert.Equal("Manual review required · " + details, UiLanguage.English.Error(message));
        Assert.Equal("Revisión manual necesaria · " + details, UiLanguage.Spanish.Error(message));
    }

    [Fact]
    public void EveryBuiltInDesignHasASearchableChineseTitle()
    {
        Assert.NotEmpty(Catalog.All);
        Assert.All(Catalog.All, design =>
        {
            var title = ChineseUi.Title(design);
            Assert.False(string.IsNullOrWhiteSpace(title) || title == design.English,
                $"Missing Chinese design name for {design.English}");
            Assert.Contains(title, Chinese.SearchTerms(design));
        });
    }

    [Fact]
    public void EverySymbolHasAChineseName()
    {
        Assert.NotEmpty(Catalog.Names);
        Assert.All(Catalog.Names, pair =>
        {
            var name = ChineseUi.Symbol(pair.Key);
            Assert.False(string.IsNullOrWhiteSpace(name) || name == pair.Value.En,
                $"Missing Chinese symbol name for {pair.Key}");
        });
    }

    [Fact]
    public void ChineseEditorCoversAllShapesAndMaterials()
    {
        Assert.Equal(Enum.GetValues<Shape>().Length, Localization.Shapes.Length);
        Assert.Equal(Enum.GetValues<Texture>().Length, Localization.Textures.Length);
        Assert.All(Localization.Shapes.Concat(Localization.Textures).Where(label => label != "Windows 11"),
            label => Assert.NotEqual(label, Chinese.Text(label)));
        Assert.All(Catalog.All, design =>
        {
            var terms = Chinese.SearchTerms(design);
            Assert.Contains(Chinese.Text(Localization.Shapes[(int)design.Shape]), terms);
            Assert.Contains(Chinese.Text(Localization.Textures[(int)design.Texture]), terms);
        });
    }
}
