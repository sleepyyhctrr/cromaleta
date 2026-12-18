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
    [InlineData("zh-TW", nameof(UiLanguage.English))]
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
        Assert.Empty(Chinese.SearchTerms(design));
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
}
