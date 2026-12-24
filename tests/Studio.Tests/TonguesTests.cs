using System.IO;
using System.Text.RegularExpressions;
using Studio.App;
using Xunit;

namespace Studio.Core.Tests;

public sealed class TonguesTests
{
    public static TheoryData<string> Files => [.. Tongues.All.Where(t => t.Language.IsFile()).Select(t => t.Code)];

    private static string[] Texts()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at != null && !File.Exists(Path.Combine(at.FullName, "Cromaleta.slnx"))) at = at.Parent;
        return [.. File.ReadAllLines(Path.Combine(at!.FullName, "tools", "languages", "texts.txt")).Where(l => l.Length > 0).Select(l => l.Replace("\\n", "\n"))];
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void ALanguageSaysEverythingAndKeepsWhatIsInside(string code)
    {
        var words = Tongues.Words(Tongues.Of(code)!.Value);
        if (words.Count == 0) return;
        var missing = Texts().Where(t => !words.ContainsKey(t)).ToArray();
        Assert.True(missing.Length == 0, $"{code}: {missing.Length} missing. {string.Join(" | ", missing.Take(8))}");
        static string Holes(string text) => string.Join(",", Regex.Matches(text, @"(?<!\{)\{\d+\}(?!\})").Select(m => m.Value).Distinct().Order());
        var broken = words.Where(w => Holes(w.Key) != Holes(w.Value)).Select(w => w.Key).ToArray();
        Assert.True(broken.Length == 0, $"{code}: {string.Join(" | ", broken.Take(8))}");
    }

    [Fact]
    public void ATextWithThingsInsideIsAskedForWithoutThem()
    {
        int n = 7;
        Told told = $"{n} folders in {"C:\\{x}"}, {0.5:0.00}";
        Assert.Equal("{0} folders in {1}, {2}", told.Template);
        Assert.Equal("C:\\{x} → 7", told.With("{1} → {0}"));
        Assert.StartsWith("7 folders in C:\\{x}, ", told.ToString());
        Assert.Equal("Nothing like this", UiLanguage.German.Tr("Nada así", "Nothing like this"));
    }

    [Fact]
    public void TheLanguageOfWindowsIsKnownAndAnEarlierVersionReadsEnglish()
    {
        UiLanguage For(string culture) => Localization.DefaultFor(new System.Globalization.CultureInfo(culture));
        Assert.Equal(UiLanguage.German, For("de-AT")); Assert.Equal(UiLanguage.Portuguese, For("pt-PT")); Assert.Equal(UiLanguage.TraditionalChinese, For("zh-TW"));
        Assert.Equal(UiLanguage.SimplifiedChinese, For("zh-CN")); Assert.Equal(UiLanguage.Spanish, For("es-MX")); Assert.Equal(UiLanguage.English, For("sv-SE"));
        var prefs = new Preferences { Language = UiLanguage.Turkish };
        Assert.Equal((true, false, "tr"), (prefs.English, prefs.SimplifiedChinese, prefs.Tongue));
        var saved = System.Text.Json.JsonSerializer.Deserialize<Preferences>(System.Text.Json.JsonSerializer.Serialize(prefs))!;
        Assert.Equal(UiLanguage.Turkish, saved.Language);
        saved.Language = UiLanguage.Spanish;
        Assert.Equal((UiLanguage.Spanish, null), (saved.Language, saved.Tongue));
        Assert.Equal(Enum.GetValues<UiLanguage>(), Tongues.All.Select(t => t.Language));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void AnErrorWithSomethingInsideIsAlsoTranslated(string code)
    {
        var language = Tongues.Of(code)!.Value;
        foreach (var (raw, inside) in new[] { ("Max. 128", "128"), ("Project / Proyecto · git, node", "git, node"), ("Manual review required / Revisar en Historial · a1 · {x}", "a1 · {x}") })
        {
            string own = language.Error(raw)!;
            Assert.Contains(inside, own);
            Assert.NotEqual(UiLanguage.English.Error(raw), own);
        }
    }

    [Fact]
    public void AWordWithTwoMeaningsHasTheOneOfItsDrawing()
    {
        // Bow is the weapon, Run is the sport and Back is the rear of the folder.
        Assert.Equal(("Bogen", "Laufen", "Rückseite"), (UiLanguage.German.Say("Bow"), UiLanguage.German.Say("Run"), UiLanguage.German.Say("Back")));
        Assert.Equal(("Arc", "Course à pied", "Cadenas"), (UiLanguage.French.Say("Bow"), UiLanguage.French.Say("Run"), UiLanguage.French.Say("Lock")));
    }
}
