using System.Windows;
using System.Windows.Media;
using Studio.App;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class SymbolShelfTests
{
    [Fact]
    public void ThousandsOfSymbolsCanAllBeDrawnAndNamed()
    {
        var all = SymbolShelf.Find("");
        Assert.True(all.Length > 4200, all.Length.ToString());
        Assert.Equal(all.Length, all.Distinct().Count());
        foreach (string key in all)
        {
            var bounds = Painter.GlyphGeometry(key).Bounds;
            Assert.True(!bounds.IsEmpty && bounds.X > -2 && bounds.Y > -2 && bounds.Right < 26 && bounds.Bottom < 26, key + " " + bounds);
            foreach (var language in new[] { UiLanguage.Spanish, UiLanguage.English, UiLanguage.SimplifiedChinese })
                Assert.False(string.IsNullOrWhiteSpace(language.Symbol(key)), key);
        }
    }

    [Theory]
    [InlineData("coche", "tabler-car")]
    [InlineData("CAÑON", null)]
    [InlineData("arbol", "tabler-tree")]
    [InlineData("corazon roto", "tabler-heart-broken")]
    [InlineData("umbrella", "tabler-umbrella")]
    [InlineData("汽车", "tabler-car")]
    public void TheyAreFoundInTheThreeLanguages(string text, string? expected)
    {
        var found = SymbolShelf.Find(text);
        if (expected != null) Assert.Contains(found.Take(40), k => k == expected || k.StartsWith(expected, StringComparison.Ordinal));
        Assert.True(found.Length < 1500, "Too much for a word");
    }

    [Fact]
    public void WhatIsPastedOrWrittenInAnotherLanguageIsLookedForToo()
    {
        // The space of a Chinese or Japanese keyboard also parts two words.
        Assert.NotEmpty(SymbolShelf.Find("红 心"));
        Assert.Equal(SymbolShelf.Find("红 心"), SymbolShelf.Find("红\u3000心"));
        // Half of a character, or one that is none, finds nothing and breaks nothing.
        foreach (string broken in new[] { "\ud83d", "\udc36x", "\ufffe" }) { Assert.NotNull(SymbolShelf.Find(broken)); Assert.Null(Emoji.In(broken)); }
        // The names that are read in the program, without its capitals or accents, and before those that only have the word inside another.
        Assert.Equal("star", SymbolShelf.Find("etoile", key => key == "star" ? "Étoile" : key)[0]);
        Assert.DoesNotContain("tabler-star", SymbolShelf.Find("stern")); Assert.Contains("tabler-star", SymbolShelf.Find("stern", key => UiLanguage.German.Symbol(key)));
    }

    [Fact]
    public void AFamilyHasAllItsPeople()
    {
        if (Emoji.In("👨") == null) Assert.Skip("This Windows has no emojis with colours.");
        const string family = "👨\u200D👩\u200D👧\u200D👦";
        Assert.Equal(family, Emoji.In(family));
        static double Wide(string emoji)
        {
            var art = Emoji.Draw(emoji, 128)!; var pixels = new byte[128 * 128 * 4]; art.CopyPixels(pixels, 512, 0);
            int[] Used(Func<int, int, int> at) => [.. Enumerable.Range(0, 128).Where(a => Enumerable.Range(0, 128).Any(b => pixels[at(a, b) * 4 + 3] > 40))];
            int[] across = Used((x, y) => y * 128 + x), down = Used((y, x) => y * 128 + x);
            return (across[^1] - across[0] + 1d) / (down[^1] - down[0] + 1);
        }
        // One of them alone is narrow and tall.
        Assert.InRange(Wide(family), .8, 1.3);
    }

    [Fact]
    public void ANewSymbolIsAStickerLikeTheOthers()
    {
        var design = (Catalog.All[0] with { Symbol = "tabler-car-crane", GlyphStyle = GlyphStyle.Sticker, Positions = [new(), new(), new(), new()] }).Validate();
        Assert.NotEmpty(Painter.Ico(design));
        Assert.ThrowsAny<Exception>(() => (design with { Symbol = "tabler-this-is-not-one" }).Validate());
    }

    [Fact]
    public void AnEmojiKeepsItsColoursAndIsToldFromAPhoto()
    {
        if (Emoji.In("🐶") == null) Assert.Skip("This Windows has no emojis with colours.");
        Assert.Equal("🐶", Emoji.In(" 🐶🐱 "));
        Assert.Null(Emoji.In("perro"));
        Assert.Null(Emoji.In("7"));
        Assert.Null(Emoji.In(""));
        var heart = Emoji.Draw("❤", 64)!;
        var pixels = new byte[64 * 64 * 4];
        heart.CopyPixels(pixels, 256, 0);
        int middle = (34 * 64 + 32) * 4;
        Assert.True(pixels[middle + 2] > 150 && pixels[middle + 2] > pixels[middle] + 60, "The heart is not red");
        Assert.All(Emoji.Common, e => Assert.NotNull(Emoji.Draw(e, 32)));
        Assert.Equal(Emoji.Common.Length, Emoji.Common.Distinct().Count());
        var sticker = Emoji.Sticker("🐶", new())!;
        Assert.True(sticker.IsEmoji && !sticker.IsPhoto);
        var saved = System.Text.Json.JsonSerializer.Deserialize<Design>(System.Text.Json.JsonSerializer.Serialize(Catalog.All[0] with { Stickers = [sticker] }))!.Validate();
        Assert.True(saved.Stickers[0].IsEmoji);
        Assert.True(Photo.Cut(Painter.Png(heart), new()).IsPhoto);
    }
}
