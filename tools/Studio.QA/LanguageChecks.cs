using Studio.App;
using Studio.Art;
using System.Globalization;
using System.Text.Json;

internal static class LanguageChecks
{
    internal static void Run()
    {
        foreach (var (locale, expected) in new[]
        {
            ("zh-CN", UiLanguage.SimplifiedChinese), ("zh-SG", UiLanguage.SimplifiedChinese),
            ("zh-TW", UiLanguage.TraditionalChinese), ("es-MX", UiLanguage.Spanish), ("en-US", UiLanguage.English)
        })
            if (Localization.DefaultFor(CultureInfo.GetCultureInfo(locale)) != expected)
                throw new InvalidOperationException($"Unexpected initial language for {locale}");

        foreach (bool english in new[] { false, true })
        {
            string json = JsonSerializer.Serialize(new { English = english });
            var prefs = JsonSerializer.Deserialize<Preferences>(json)!;
            if (prefs.Language != (english ? UiLanguage.English : UiLanguage.Spanish))
                throw new InvalidOperationException("An existing language preference changed.");
        }

        const UiLanguage zh = UiLanguage.SimplifiedChinese;
        foreach (var collection in new[] { "Personal", "Presets", "Covers" })
        {
            var custom = new Design { Name = "Music", English = "Music", Collection = collection };
            if (zh.Title(custom) != "Music") throw new InvalidOperationException("A user-defined name was translated.");
        }
        foreach (var design in Catalog.All)
            if (zh.Title(design) == design.English) throw new InvalidOperationException($"Missing design label: {design.English}");
        foreach (var id in Catalog.Names.Keys)
            if (zh.Symbol(id) == Catalog.Names[id].En) throw new InvalidOperationException($"Missing symbol label: {id}");
    }
}
