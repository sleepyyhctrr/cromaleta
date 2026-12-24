using System.Security.Cryptography;
using System.Windows.Media;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class RingsTests
{
    private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static RingData SampleLife() => new(
        [
            new(2, 1024),
            new(18, 420_000),
            new(0, 0),
            new(0, 0),
            new(0, 0),
            new(9, 120_000),
            new(24, 980_000),
            new(4, 14_000)
        ],
        Bytes: 1_535_024,
        Files: 57,
        ForgottenFor: TimeSpan.FromDays(45),
        Scale: RingPeriodScale.Months);

    [Fact]
    public void PictureIsDeterministicAcrossCallsAndDistinctPerLife()
    {
        EngineTests.Sta(() =>
        {
            var wood = Color.FromRgb(176, 124, 78);
            var lifeA = SampleLife();
            var lifeB = lifeA with { Periods = [new(12, 50_000), new(12, 50_000), new(12, 50_000), new(12, 50_000)] };

            var a1 = Painter.Png(Rings.Picture(lifeA, wood, 128));
            var a2 = Painter.Png(Rings.Picture(lifeA, wood, 128));
            var b = Painter.Png(Rings.Picture(lifeB, wood, 128));

            Assert.Equal(Sha256(a1), Sha256(a2));
            Assert.NotEqual(Sha256(a1), Sha256(b));
            return 0;
        });
    }

    [Fact]
    public void DressUsesCoverArtAndPreservesStickersAndLabel()
    {
        EngineTests.Sta(() =>
        {
            var sticker = new Sticker("star", "#FFD166", new Placement(X: 30, Y: -20, Scale: 0.7));
            var original = new Design
            {
                Name = "Cuaderno",
                English = "Notebook",
                Color = "#4C7CF3",
                End = "#1F3B8A",
                Shape = Shape.Classic,
                Label = "2026",
                Badge = "heart",
                Stickers = [sticker]
            };

            var result = Rings.Dress(original, SampleLife(), 512);
            Assert.True(result.Applied);
            Assert.Equal(DressSkip.None, result.Reason);
            var dressed = result.Design;

            Assert.True(dressed.CoverArt);
            Assert.False(dressed.FullImage);
            Assert.NotNull(dressed.Image);
            Assert.InRange(dressed.Image!.Length, 100, 4_000_000);
            Assert.Equal("2026", dressed.Label);
            Assert.Equal("heart", dressed.Badge);
            Assert.Single(dressed.Stickers);
            Assert.Equal(sticker, dressed.Stickers[0]);
            // Smooth/Matte with Edge=0 avoids horizontal planks and bright metallic rims over end-grain rings.
            Assert.Equal(Texture.Smooth, dressed.Texture);
            Assert.Equal(Finish.Matte, dressed.Finish);
            Assert.Equal(0, dressed.Edge);
            Assert.Equal(original.Order, dressed.Order);
            Assert.True(Painter.Ico(dressed).Length > 1000);
            return 0;
        });
    }

    [Fact]
    public void DressNeverOverwritesExistingUserImage()
    {
        EngineTests.Sta(() =>
        {
            var userPng = Painter.Png(Painter.Draw(new Design { Color = "#22AA66" }, 64));
            var withCover = new Design { Image = userPng, CoverArt = true, Label = "Mine" };
            var skippedCover = Rings.Dress(withCover, SampleLife());
            Assert.False(skippedCover.Applied);
            Assert.Equal(DressSkip.HasImage, skippedCover.Reason);
            Assert.Same(userPng, skippedCover.Design.Image);
            Assert.Equal("Mine", skippedCover.Design.Label);

            var withFull = new Design { Image = userPng, FullImage = true };
            var skippedFull = Rings.Dress(withFull, SampleLife());
            Assert.False(skippedFull.Applied);
            Assert.Equal(DressSkip.HasImage, skippedFull.Reason);
            Assert.Same(userPng, skippedFull.Design.Image);
            Assert.True(skippedFull.Design.FullImage);
            return 0;
        });
    }

    [Theory]
    [InlineData(Shape.Classic)]
    [InlineData(Shape.Soft)]
    [InlineData(Shape.Cut)]
    [InlineData(Shape.Card)]
    public void ACutMadeInOneThreadCanBePointedAtFromAnother(Shape shape)
    {
        // The window makes it aside, and then asks it at every move of the mouse. A flap makes a front of its own.
        var cut = EngineTests.Sta(() => Rings.Cut(SampleLife(), new Design { Shape = shape, Flap = 6 }));
        Assert.InRange(cut.At(new(128, 150)), 0, 7);
        Assert.False(cut.Contour(1).IsEmpty());
    }

    [Fact]
    public void AnOutlineLeftOpenHasTheSameRings()
    {
        EngineTests.Sta(() =>
        {
            const string open = "M 16,83 L 240,83 240,228 16,228";
            Design Of(string outline) => new() { Shape = Shape.Custom, Outline = outline };
            Assert.Equal(Sha256(Painter.Png(Rings.Picture(SampleLife(), Of(open + " Z"), 96))), Sha256(Painter.Png(Rings.Picture(SampleLife(), Of(open), 96))));
            return 0;
        });
    }

    [Theory]
    [InlineData(Shape.Soft)]
    [InlineData(Shape.Cut)]
    [InlineData(Shape.Card)]
    public void DressSupportsNonClassicFrontPanels(Shape shape)
    {
        EngineTests.Sta(() =>
        {
            var result = Rings.Dress(new Design { Shape = shape }, SampleLife(), 256);
            Assert.True(result.Applied);
            Assert.Equal(shape, result.Design.Shape);
            Assert.True(Painter.Ico(result.Design).Length > 1000);
            return 0;
        });
    }
}
