using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;
using Studio.Lumen;
using Xunit;
using Shape = Studio.Art.Shape;

namespace Studio.Core.Tests;

public sealed class ImagePageTests
{
    static readonly UiLanguage[] Languages = Enum.GetValues<UiLanguage>();

    [Fact]
    public void EveryWordThatIsOfferedIsUnderstoodAsWhatItOffers()
    {
        foreach (var language in Languages)
            foreach (var part in Enum.GetValues<PhrasePart>())
            {
                string[] words = MainWindow.Instead(part, language);
                var values = new HashSet<string>();
                foreach (string word in words)
                {
                    var reading = Phrase.Read(word, new Design());
                    Assert.True(reading.Unknown.Count == 0 && reading.Understood.Count == 1 && reading.Understood[0].Part == part, $"{language} {part}: {word}");
                    Assert.True(values.Add(reading.Understood[0].Value), $"{language} {part}: {word} says the same as another");
                }
            }
        // The three languages offer the same things, but for a word that English does not have.
        foreach (var part in new[] { PhrasePart.Matter, PhrasePart.Color, PhrasePart.Mood, PhrasePart.Shape, PhrasePart.Symbol, PhrasePart.Light, PhrasePart.Lamp, PhrasePart.Fill })
            Assert.Single(Languages.Select(l => string.Join("|", MainWindow.Instead(part, l).Select(w => Phrase.Read(w, new Design()).Understood[0].Value).Order())).Distinct());
    }

    [Fact]
    public void TheExamplesAreUnderstoodWhole()
    {
        foreach (var language in Languages)
            foreach (string example in MainWindow.PhraseExamples(language))
            {
                var reading = Phrase.Read(example, new Design());
                Assert.True(reading.Unknown.Count == 0 && reading.Understood.Count >= 3, example);
            }
    }

    [Fact]
    public void AWordTakesWithItWhatChangesIt()
    {
        const string text = "Cristal verde, un poco triste y sin lluvia";
        var heard = MainWindow.Gather(text, Phrase.Read(text, new Design()).Understood);
        Assert.Equal(["Cristal", "Verde", "Un poco triste", "Sin lluvia"], heard.Select(h => h.Words));
        // Written after other words, it is still the same one: what was turned off stays so.
        const string later = "Una caja de cristal verde, un poco triste y sin lluvia";
        Assert.Equal(heard.Select(h => h.Key), MainWindow.Gather(later, Phrase.Read(later, new Design()).Understood).Select(h => h.Key));
    }

    [Fact]
    public void ChildrenKeepWhatTheirOwnerPutAndTheSameSeedBringsTheSameOnes()
    {
        EngineTests.Sta(() =>
        {
            byte[] picture = Painter.Png(Painter.Draw(new Design { Color = "#22AA66" }, 64));
            var mine = Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather) with
            {
                Stickers = [new("heart", "#D0304A", new(40, -20, .6))], Label = "2026", Badge = "music", Image = picture, CoverArt = true, Stamps = [new Stamp(true, ToolMode.Cut, StampShape.Square, 20, 90, 20)], Flap = 4, Opacity = .9
            };
            var young = MainWindow.FirstBrood([mine], 12, 4821).Select(c => MainWindow.Over(mine, c)).ToArray();
            Assert.Equal(12, young.DistinctBy(d => d.Color).Count());
            foreach (var child in young)
            {
                Assert.Same(mine.Stickers, child.Stickers); Assert.Same(picture, child.Image); Assert.Same(mine.Stamps, child.Stamps); Assert.Same(mine.Positions, child.Positions);
                Assert.Equal((mine.Label, mine.Badge, mine.CoverArt, mine.Outline, mine.Flap, mine.Opacity, mine.Name), (child.Label, child.Badge, child.CoverArt, child.Outline, child.Flap, child.Opacity, child.Name));
                child.Validate();
            }
            Assert.Equal(young.Select(d => d.Color), MainWindow.FirstBrood([mine], 12, 4821).Select(d => d.Color));
            Assert.NotEqual(young.Select(d => d.Color), MainWindow.FirstBrood([mine], 12, 4822).Select(d => d.Color));
            // There is something to choose from: other hues, and not only another shade of the same.
            Assert.True(young.Select(d => (int)(Oklch.Of(ColorsEx.Parse(d.Color)).H / 60)).Distinct().Count() >= 3);
            return 0;
        });
    }

    static RingData Years(int count) => new([.. Enumerable.Range(0, count).Select(i => new RingPeriod(12 + i * 7 % 9, 480_000))], 9_000_000, 320, TimeSpan.FromDays(9), RingPeriodScale.Years);

    [Fact]
    public void EveryRingIsOutsideTheOneBeforeAndCanBePointedAt()
    {
        EngineTests.Sta(() =>
        {
            var data = Years(9);
            foreach (var shape in new[] { Shape.Classic, Shape.Soft, Shape.Cut, Shape.Card, Shape.Envelope, Shape.Briefcase, Shape.Umbrella, Shape.CameraLens })
            {
                var cut = Rings.Cut(data, new Design { Shape = shape });
                Assert.Equal(9, cut.Ends.Count); Assert.Equal(1, cut.Ends[^1]);
                Geometry? before = null;
                for (double at = .1; at < .99; at += .1)
                {
                    var now = cut.Contour(at);
                    if (before != null) Assert.True(now.FillContainsWithDetail(before) == IntersectionDetail.FullyContains, $"{shape} at {at:0.0}");
                    before = now;
                }
                for (int ring = 0; ring < 9; ring++)
                {
                    double from = ring == 0 ? 0 : cut.Ends[ring - 1];
                    Assert.Equal(ring, cut.At(cut.On((from + cut.Ends[ring]) / 2, 1.1)));
                }
                Assert.Equal(-1, cut.At(new(-5, -5)));
            }
            return 0;
        });
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(24)]
    public void ASmallIconShowsAFewCleanRings(int periods)
    {
        EngineTests.Sta(() =>
        {
            const int size = 48;
            var own = new Design { Shape = Shape.Soft }; var data = Years(periods); var cut = Rings.Cut(data, own);
            var art = new FormatConvertedBitmap(Painter.Draw(Rings.Dress(own, data).Design, size), PixelFormats.Bgra32, null, 0);
            var pixels = new byte[size * size * 4]; art.CopyPixels(pixels, size * 4, 0);
            double Light(Point p)
            {
                double x = Math.Clamp(p.X / 256 * size - .5, 0, size - 1.01), y = Math.Clamp(p.Y / 256 * size - .5, 0, size - 1.01); int ix = (int)x, iy = (int)y;
                double Of(int a, int b) { int o = ((iy + b) * size + ix + a) * 4; return .114 * pixels[o] + .587 * pixels[o + 1] + .299 * pixels[o + 2]; }
                double fx = x - ix, fy = y - iy; return (Of(0, 0) * (1 - fx) + Of(1, 0) * fx) * (1 - fy) + (Of(0, 1) * (1 - fx) + Of(1, 1) * fx) * fy;
            }
            // From the pith to the bark on both sides, where a ring has most room. A line is darker than what is around it.
            var counts = new List<int>();
            foreach (double turn in new[] { 0, .2, -.2, Math.PI, Math.PI + .2, Math.PI - .2 })
            {
                double[] along = [.. Enumerable.Range(0, 81).Select(i => Light(cut.On(.04 + .90 * i / 80, turn)))]; int lines = 0;
                for (int i = 3; i < along.Length - 3; i++)
                    if (along[i] == along[(i - 3)..(i + 4)].Min() && along[i] < along[i - 3] && along[Math.Max(0, i - 9)..i].Max() - along[i] > 1.2 && along[(i + 1)..Math.Min(along.Length, i + 10)].Max() - along[i] > 1.2) lines++;
                counts.Add(lines + 1); // The bark closes the last one.
            }
            Assert.InRange(counts.Average(), 2.5, 6.5);
            return 0;
        });
    }

    [Fact]
    public void RingsOfOursGrowAndAPictureOfItsOwnerIsNotCovered()
    {
        EngineTests.Sta(() =>
        {
            var own = new Design { Name = "Mío", Label = "Tesis", Stickers = [new("star", "#FFD166", new(30, -20, .6))] };
            var (first, applied) = MainWindow.DressRings(own, Years(5));
            var (later, again) = MainWindow.DressRings(first, Years(7));
            Assert.True(applied && again); Assert.NotEqual(first.Image, later.Image); Assert.Same(own.Stickers, later.Stickers); Assert.Equal("Tesis", later.Label);
            byte[] photo = Painter.Png(Painter.Draw(new Design { Color = "#22AA66" }, 64));
            var (kept, covered) = MainWindow.DressRings(own with { Image = photo, CoverArt = true }, Years(5));
            Assert.False(covered); Assert.Same(photo, kept.Image);
            return 0;
        });
    }
}
