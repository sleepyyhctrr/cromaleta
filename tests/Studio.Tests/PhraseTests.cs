using System.Globalization;
using System.Text;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class PhraseTests
{
    static readonly Design Base = Catalog.All[0];

    static bool Same(Design a, Design b) =>
        (a with { Positions = b.Positions, Order = b.Order, Stickers = b.Stickers, Stamps = b.Stamps }) == b &&
        a.Positions.SequenceEqual(b.Positions) &&
        a.Order.SequenceEqual(b.Order) &&
        a.Stickers.SequenceEqual(b.Stickers) &&
        a.Stamps.SequenceEqual(b.Stamps);

    // (es, en, zh) — the same idea three times: they must produce the very same design.
    public static readonly (string Es, string En, string Zh)[] Phrases =
    [
        ("Cristal verde con lluvia, un poco triste.", "Green glass with rain, a bit sad.", "绿色玻璃带雨，有点忧伤。"),
        ("Madera cálida con café.", "Warm wood with coffee.", "温暖的木材带咖啡。"),
        ("Azul oscuro con estrella.", "Dark blue with a star.", "深蓝带星星。"),
        ("Cuero marrón para fotos, muy alegre.", "Brown leather for photos, very happy.", "棕色皮革做照片，很快乐。"),
        ("Cristal sin brillo.", "Glass without glow.", "玻璃不亮。"),
        ("Magma naranja, nocturno.", "Orange magma, nocturnal.", "橙色岩浆，夜晚。"),
        ("Porcelana blanca con flor, serena.", "White porcelain with a flower, calm.", "白色瓷器带花，平静。"),
        ("Cera rosa con corazón, feliz.", "Pink wax with a heart, happy.", "粉色的蜡带心，开心。"),
        ("Satinado turquesa, un poco sereno.", "Turquoise satin, a bit calm.", "青绿色缎面，有点宁静。"),
        ("Papel gris con documentos, frío.", "Gray paper with documents, cold.", "灰色纸带文档，冰冷。"),
        ("Acero con herramientas, muy vivo.", "Steel with tools, very vivid.", "金属带工具，很有活力。"),
        ("Bolsa amarilla con estrella, cálida.", "Yellow pouch with a star, warm.", "黄色布袋带星，温暖。"),
        ("Cristal morado con música, un poco melancólico.", "Purple glass with music, a bit melancholy.", "紫色玻璃带音乐，有点忧郁。"),
        ("Cuaderno con espiral.", "Notebook with spiral.", "笔记本带螺旋。"),
        ("Maletín con código, brillante.", "Briefcase with code, bright.", "公文包装代码，明亮。"),
        ("Prisma azul con cohete.", "Blue prism with a rocket.", "蓝色棱镜带火箭。"),
        ("Cápsula con café, ligeramente cálida.", "Capsule with coffee, slightly warm.", "胶囊带咖啡，稍微温暖。"),
        ("Origami verde claro con hoja.", "Light green origami with a leaf.", "浅绿折纸带叶子。"),
        ("Reloj azul marino.", "Navy clock.", "深蓝时钟。"),
        ("Degradado rojo con energía.", "Red gradient with energy.", "红色渐变带能量。"),
        ("Sólido negro con audio.", "Solid black with audio.", "纯色黑色带音频。"),
        ("Cesta naranja con regalos.", "Orange basket with gifts.", "橙色篮子带礼物。"),
        ("Pasaporte dorado para viajes, alegre.", "Golden passport for travel, happy.", "金色护照做旅行，高兴。"),
        ("Terminal con datos, nocturno.", "Terminal with data, nocturnal.", "终端带数据，夜晚。"),
        ("Cristal con etiqueta \"2026\".", "Glass with label \"2026\".", "玻璃带标签\"2026\"。"),
        ("Azul con luz desde la izquierda.", "Blue with light from the left.", "蓝色，左侧光。"),
    ];

    [Fact]
    public void MandatoryExampleAgreesInThreeLanguages()
    {
        var es = Phrase.Read("Cristal verde con lluvia, un poco triste.", Base);
        var en = Phrase.Read("Green glass with rain, a bit sad.", Base);
        var zh = Phrase.Read("绿色玻璃带雨，有点忧伤。", Base);
        Assert.True(Same(es.Design, en.Design));
        Assert.True(Same(es.Design, zh.Design));
        Assert.All(new[] { es, en, zh }, r => Assert.Equal(r.Design, r.Design.Validate()));
        // The same reading, spelled three ways: glass, the green anchor, rain, half-sadness.
        foreach (var reading in new[] { es, en, zh })
        {
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Matter && i.Value == "Glass");
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Symbol && i.Value == "rain");
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Mood && i.Value == "sad");
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Intensity && i.Value == "0.5");
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Color);
        }
        Assert.Equal(Studio.Lumen.Matter.Glass, es.Design.Matter);
        Assert.Equal("rain", es.Design.Symbol);
        Assert.True(es.Design.Positions[0].Visible);
        // Half of the sad move: lightness below the phrase-less body, shadow above it.
        Assert.True(es.Design.Light < Base.Light && es.Design.Shadow > Base.Shadow);
        Assert.Empty(es.Unknown);
        Assert.Empty(en.Unknown);
        Assert.Empty(zh.Unknown);
    }

    [Fact]
    public void PhrasesAgreeAcrossLanguages()
    {
        Assert.True(Phrases.Length >= 25);
        foreach (var (esText, enText, zhText) in Phrases)
        {
            var es = Phrase.Read(esText, Base);
            var en = Phrase.Read(enText, Base);
            var zh = Phrase.Read(zhText, Base);
            Assert.True(Same(es.Design, en.Design), $"es≠en: {esText} vs {enText}");
            Assert.True(Same(es.Design, zh.Design), $"es≠zh: {esText} vs {zhText}");
            Assert.Equal(Base, es.From);
            // Everything was understood in the three languages, or nothing was in any of them.
            Assert.True(es.Unknown.Count == en.Unknown.Count && es.Unknown.Count == zh.Unknown.Count, esText);
            if (es.Unknown.Count > 0) Assert.False(Same(es.Design, Base), esText);
            Assert.All(new[] { es, en, zh }, r => Assert.Equal(r.Design, r.Design.Validate()));
        }
    }

    [Fact]
    public void PhrasesAreDeterministic()
    {
        foreach (var (es, _, _) in Phrases)
        {
            var first = Phrase.Read(es, Base);
            var second = Phrase.Read(es, Base);
            Assert.True(Same(first.Design, second.Design));
            Assert.Equal(first.Understood, second.Understood);
        }
        // A different starting design with the same values gives the same result.
        var other = Base with { };
        Assert.True(Same(Phrase.Read("Cristal verde.", Base).Design, Phrase.Read("Cristal verde.", other).Design));
    }

    [Fact]
    public void NegationRemovesInsteadOfAdding()
    {
        foreach (var text in new[] { "Cristal sin brillo.", "Glass without glow.", "玻璃不亮。" })
        {
            var reading = Phrase.Read(text, Base);
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Negation);
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Light);
            Assert.Equal(.25, reading.Design.Light, 3);
            Assert.Empty(reading.Unknown);
        }
        var hidden = Phrase.Read("sin símbolo", Base);
        Assert.True(hidden.Design.Positions[0] is { Visible: false });
        var negatedColor = Phrase.Read("sin azul", Base);
        Assert.Equal(0, Oklch.Of(ColorsEx.Parse(negatedColor.Design.Color)).C, 2);
    }

    [Fact]
    public void UnknownStretchesChangeNothingAndAreReported()
    {
        var reading = Phrase.Read("Cristal verde con blorbify", Base);
        Assert.Single(reading.Unknown);
        Assert.Equal("blorbify", reading.Text.Substring(reading.Unknown[0].Start, reading.Unknown[0].Length));
        // What was understood still applies; the rest of the design is untouched.
        Assert.Equal(Studio.Lumen.Matter.Glass, reading.Design.Matter);
        Assert.NotEqual(Base.Color, reading.Design.Color);
        Assert.Equal(Base.Symbol, reading.Design.Symbol);
        var clean = Phrase.Read("Cristal verde", Base);
        Assert.Equal(clean.Design, reading.Design);
    }

    [Fact]
    public void CorrectionsRecalculateWithoutRetyping()
    {
        var reading = Phrase.Read("Cristal verde con lluvia, un poco triste.", Base);
        var matter = reading.Understood.Single(i => i.Part == PhrasePart.Matter);
        var color = reading.Understood.Single(i => i.Part == PhrasePart.Color);
        var symbol = reading.Understood.Single(i => i.Part == PhrasePart.Symbol);
        // Remove: the glass is gone, the rest survives.
        var less = reading.Remove(matter);
        Assert.Null(less.Design.Matter);
        Assert.Equal(reading.Design.Color, less.Design.Color);
        Assert.Equal("rain", less.Design.Symbol);
        Assert.DoesNotContain(matter, less.Understood);
        // Replace: another color, another symbol, same span. Without the mood, the color keeps its OKLCH identity.
        var mood = less.Understood.Single(i => i.Part == PhrasePart.Mood);
        var redone = less.Replace(color, "#FF0000");
        Assert.NotEqual(less.Design.Color, redone.Design.Color);
        Assert.True(Oklch.Delta(ColorsEx.Parse("#FF0000"), ColorsEx.Parse(redone.Remove(mood).Design.Color)) < .02);
        Assert.Equal("music", less.Replace(symbol, "music").Design.Symbol);
        // Nonsense values are refused, the reading stays as it was.
        Assert.Equal(less, less.Replace(color, "#GGGGGG"));
        Assert.Equal(less, less.Replace(symbol, "no-such-glyph"));
        Assert.Equal(less, less.Replace(matter, "Unobtanium"));
        // ValidValue agrees about what can be offered.
        Assert.True(Phrase.ValidValue(PhrasePart.Color, "#00FF00"));
        Assert.False(Phrase.ValidValue(PhrasePart.Symbol, "no-such-glyph"));
        Assert.True(Phrase.ValidValue(PhrasePart.Mood, "calm"));
    }

    [Fact]
    public void GarbageNeverThrowsAndAlwaysYieldsAValidDesign()
    {
        var hostile = new[]
        {
            "", "   ", "!!!", "😀🎉", "áéí́", "\0\n\t", "Cristal" + new string(' ', 300) + "verde",
            "\"unclosed quote", "🄰🄱🄲", "hh̄hh", "‌‍‍", "𝕏𝕐𝕐", "con" + new string('\u0301', 50),
        };
        foreach (var junk in hostile)
        {
            var reading = Phrase.Read(junk, Base);
            Assert.Equal(reading.Design, reading.Design.Validate());
        }
        // Seeded garbage: every mix of scripts, controls and surrogates.
        ulong state = 0xC01D;
        string Next()
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            var bits = z ^ (z >> 31);
            int length = (int)(bits % 200 + 1);
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                bits = bits * 6364136223846793005UL + 1442695040888963407UL;
                sb.Append((int)(bits % 5) switch
                {
                    0 => (char)(bits >> 16),              // any code unit: controls and lone surrogates included
                    1 => (char)(0x4E00 + bits % 0x2000),  // CJK
                    2 => (char)(0x41 + bits % 26),        // letters
                    3 => (char)(0x2000 + bits % 0x100),   // punctuation
                    _ => (char)(0x30 + bits % 10),        // digits
                });
            }
            return sb.ToString();
        }
        for (int i = 0; i < 60; i++)
        {
            var reading = Phrase.Read(Next(), Base);
            Assert.Equal(reading.Design, reading.Design.Validate());
        }
    }

    [Fact]
    public void PureGarbageLeavesTheDesignUntouched()
    {
        foreach (var junk in new[] { "###", "¡¿?!", "😀🎉🎊", "〜〜〜", "..." })
        {
            var reading = Phrase.Read(junk, Base);
            Assert.Equal(Base, reading.Design);
            Assert.Empty(reading.Understood);
        }
    }

    [Fact]
    public void InputIsCutAtTwoHundredCharacters()
    {
        // The word sits beyond the 200th character: it was never read.
        Assert.Null(Phrase.Read(new string(' ', 210) + "cristal", Base).Design.Matter);
        var reading = Phrase.Read("cristal " + new string('x', 192) + " lluvia", Base);
        Assert.Equal(200, reading.Text.Length);
        Assert.Equal(Studio.Lumen.Matter.Glass, reading.Design.Matter);
        Assert.Equal(Base.Symbol, reading.Design.Symbol);
    }

    [Fact]
    public void QuotesBecomeLabelsInEveryLanguage()
    {
        foreach (var text in new[]
        {
            "Cristal con etiqueta \"2026\".", "Glass with label \"2026\".", "玻璃带标签\"2026\"。",
        })
        {
            var reading = Phrase.Read(text, Base);
            Assert.Empty(reading.Unknown);
            Assert.Equal("2026", reading.Design.Label);
            Assert.Contains(reading.Understood, i => i.Part == PhrasePart.Label && i.Value == "2026");
        }
        // A label longer than the design allows is cut, never rejected.
        Assert.Equal("ABCDEFGHIJ", Phrase.Read("\"ABCDEFGHIJKL\"", Base).Design.Label);
    }

    [Fact]
    public void ALabelIsNotCutInsideWhatIsSeenAsOne()
    {
        const string family = "👨\u200D👩\u200D👧"; // Eight units.
        Assert.Equal("Yo" + family, Phrase.Read($"\"Yo{family}{family}\"", Base).Design.Label);
        Assert.Equal("Casa", Phrase.Read($"\"Casa{family}\"", Base).Design.Label);
        Assert.Equal("ABCDEFGHI", Phrase.Read("\"ABCDEFGHI😀\"", Base).Design.Label);
        // The family of four is longer than a label by itself.
        string alone = Phrase.Read($"\"{family}\u200D👦\"", Base).Design.Label;
        Assert.Equal(family, alone);
    }

    [Fact]
    public void EveryWordOfTheVocabularyIsUnderstoodWhenItIsWritten()
    {
        foreach (var word in Phrase.Vocabulary)
        {
            var reading = Phrase.Read(word.Text, Base);
            Assert.True(reading.Unknown.Count == 0, word.Text);
            if (word.Part != PhrasePart.Connector) Assert.True(reading.Understood is [var one] && one.Part == word.Part && one.Value == word.Value, word.Text);
        }
        Assert.Equal("Satin", Assert.Single(Phrase.Read("Semi-matte", Base).Understood).Value);
        Assert.Equal(Phrase.Read("azul marino", Base).Design.Color, Phrase.Read("azul-marino", Base).Design.Color);
        // Two ideas joined by a hyphen are still two.
        Assert.Equal(2, Phrase.Read("cristal-verde", Base).Understood.Count);
        // An accent that comes apart from its letter does not break the word.
        Assert.Equal("warm", Assert.Single(Phrase.Read("ca\u0301lido", Base).Understood).Value);
    }

    [Fact]
    public void EveryVocabularyDestinationExists()
    {
        Assert.True(Phrase.Vocabulary.Count > 600);
        foreach (var word in Phrase.Vocabulary)
        {
            switch (word.Part)
            {
                case PhrasePart.Symbol:
                    if (word.Value.Length > 0) Assert.True(Catalog.Glyphs.ContainsKey(word.Value), word.Text);
                    break;
                case PhrasePart.Matter:
                    Assert.True(Enum.TryParse<Studio.Lumen.Matter>(word.Value, out var m) && Enum.IsDefined(m), word.Text);
                    break;
                case PhrasePart.Shape:
                    Assert.True(Enum.TryParse<Shape>(word.Value, out var s) && Enum.IsDefined(s), word.Text);
                    break;
                case PhrasePart.Finish:
                    Assert.True(Enum.TryParse<Finish>(word.Value, out var f) && Enum.IsDefined(f), word.Text);
                    break;
                case PhrasePart.Fill:
                    Assert.True(Enum.TryParse<Fill>(word.Value, out var fill) && Enum.IsDefined(fill), word.Text);
                    break;
                case PhrasePart.Color:
                    ColorsEx.Parse(word.Value);
                    break;
                case PhrasePart.Mood:
                    Assert.Contains(word.Value, PhraseWords.Moods);
                    break;
                case PhrasePart.Light:
                    Assert.True(double.Parse(word.Value, CultureInfo.InvariantCulture) is >= 0 and <= 1, word.Text);
                    break;
                case PhrasePart.Lamp:
                    var parts = word.Value.Split(',');
                    Assert.Equal(2, parts.Length);
                    Assert.All(parts, p => Assert.True(Math.Abs(double.Parse(p, CultureInfo.InvariantCulture)) <= 1, word.Text));
                    break;
                case PhrasePart.Intensity:
                    Assert.True(double.Parse(word.Value, CultureInfo.InvariantCulture) > 0, word.Text);
                    break;
            }
        }
    }

    [Fact]
    public void PluralAccentAndGenderVariantsAreTolerated()
    {
        var plain = Phrase.Read("Cristal verde", Base).Design;
        foreach (var text in new[]
        {
            "CRISTAL VERDE", "cristál vérdé", "cristales verdes", "cristal verdes", "Cristál Vérdé.",
            "crisTAL Verde", "cristal  verde", "cristal, verde",
        })
            Assert.True(Same(plain, Phrase.Read(text, Base).Design));
    }

    [Fact]
    public void PhraseKeepsUserContentUnlessAsked()
    {
        byte[] png =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
            0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x62, 0x00, 0x01, 0x00, 0x00,
            0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
            0x42, 0x60, 0x82,
        ];
        var own = Base with
        {
            Label = "Mi carpeta",
            Image = png,
            Stickers = [new Sticker("heart", "#FFFFFF", new(4, 4, .5, 0, 1, true))],
            Stamps = [new Stamp(false, ToolMode.Raise, StampShape.Circle, 33, 33, 40, 0)],
            Unknown = new Dictionary<string, System.Text.Json.JsonElement> { ["future"] = System.Text.Json.JsonSerializer.SerializeToElement(7) },
        };
        var kept = Phrase.Read("Cristal verde con lluvia", own).Design;
        Assert.Same(own.Image, kept.Image);
        Assert.Equal(own.Label, kept.Label);
        Assert.Equal(own.Stickers, kept.Stickers);
        Assert.Equal(own.Stamps, kept.Stamps);
        Assert.Same(own.Unknown, kept.Unknown);
        // Only when the phrase asks for a label does the label change.
        var relabeled = Phrase.Read("Cristal con etiqueta \"2026\"", own).Design;
        Assert.Equal("2026", relabeled.Label);
        Assert.Same(own.Image, relabeled.Image);
    }
}
