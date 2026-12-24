using System.Globalization;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class GenomeTests
{
    static readonly Design A = Catalog.All[2];
    static readonly Design B = Catalog.All[9];
    static readonly Design C = Catalog.All[31];

    // The smallest valid PNG: a 1×1 transparent pixel, so Validate() accepts the parent that owns it.
    static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
        0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x62, 0x00, 0x01, 0x00, 0x00,
        0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
        0x42, 0x60, 0x82,
    ];

    [Fact]
    public void CrossIsDeterministicAndMixesBothParents()
    {
        Assert.Equal(Breeding.Cross(A, B, 42), Breeding.Cross(A, B, 42));
        Assert.Equal(Breeding.Cross(A, B, 43), Breeding.Cross(A, B, 43));
        Assert.NotEqual(Breeding.Cross(A, B, 42), Breeding.Cross(A, B, 43));
        Assert.NotEqual(Breeding.Cross(A, B, 42), Breeding.Cross(B, A, 42));
        // The child really carries both: over enough seeds, genes of each parent appear.
        int fromA = 0, fromB = 0;
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var child = Breeding.Cross(A, B, seed);
            Assert.Equal(child, child.Validate());
            if (child.Shape == A.Shape) fromA++;
            if (child.Shape == B.Shape) fromB++;
        }
        Assert.True(fromA > 3 && fromB > 3);
    }

    [Fact]
    public void CrossingKeepsEverythingTheGenomeDoesNotCarry()
    {
        var own = A with
        {
            Name = "Mío", English = "Mine", Collection = "Personal", Label = "Fotos 2026",
            Image = Png,
            Stickers = [new Sticker("heart", "#FFFFFF", new(4, 4, .5, 0, 1, true))],
            Stamps = [new Stamp(false, ToolMode.Raise, StampShape.Circle, 33, 33, 40, 0)],
            Unknown = new Dictionary<string, System.Text.Json.JsonElement> { ["future"] = System.Text.Json.JsonSerializer.SerializeToElement(7) },
        };
        Assert.Equal(own, own.Validate());
        var child = Breeding.Cross(own, B, 7);
        // Image, Label, Stickers, Stamps and Unknown come from the first parent, untouched.
        Assert.True(object.ReferenceEquals(child.Image, own.Image));
        Assert.Equal(own.Label, child.Label);
        Assert.Equal(own.Stickers, child.Stickers);
        Assert.Equal(own.Stamps, child.Stamps);
        Assert.Same(own.Unknown, child.Unknown);
        Assert.Equal(own.Name, child.Name);
        Assert.Equal(child, child.Validate());
    }

    [Fact]
    public void MutationFollowsItsStrength()
    {
        Assert.Equal(A, Breeding.Mutate(A, 99, 0));
        Assert.Equal(A, Breeding.Mutate(A, 99, -.5));   // clamped to nothing
        var wild = Breeding.Mutate(A, 99, 2);          // clamped to full strength
        Assert.NotEqual(A.Color, wild.Color);
        Assert.Equal(wild, wild.Validate());
        // Repetition is exact.
        Assert.Equal(wild, Breeding.Mutate(A, 99, 2));
        Assert.NotEqual(Breeding.Mutate(A, 100, 1), Breeding.Mutate(A, 101, 1));
    }

    [Fact]
    public void PopulationsRepeatAndStayApart()
    {
        var parents = new[] { A, B, C };
        var first = Breeding.Populate(parents, 12, 77);
        var again = Breeding.Populate(parents, 12, 77);
        Assert.Equal(first, again);
        Assert.NotEqual(first, Breeding.Populate(parents, 12, 78));
        Assert.Equal(12, first.Length);
        Assert.All(first, d => Assert.Equal(d, d.Validate()));
        // Siblings keep a visible distance in OKLab.
        for (int i = 0; i < first.Length; i++)
            for (int j = i + 1; j < first.Length; j++)
                Assert.True(Oklch.Delta(ColorsEx.Parse(first[i].Color), ColorsEx.Parse(first[j].Color)) >= .03,
                    $"children {i} and {j} are twins");
        // One parent still breeds a family, through mutation.
        var clones = Breeding.Populate([A], 8, 5);
        Assert.Equal(8, clones.Length);
        Assert.All(clones, d => Assert.Equal(d, d.Validate()));
    }

    [Fact]
    public void ChildrenStayLegible()
    {
        var parents = new[] { A, B, C, Catalog.All[40], Catalog.All[55] };
        for (ulong seed = 1; seed <= 12; seed++)
        {
            foreach (var child in Breeding.Populate(parents, 10, seed))
            {
                Assert.True(Oklch.Contrast(ColorsEx.Parse(child.SymbolInk ?? child.Ink), ColorsEx.Parse(child.Color)) >= 3,
                    $"{child.SymbolInk ?? child.Ink} over {child.Color}");
                Assert.True(child.Color.StartsWith('#') && ColorsEx.Parse(child.Color) is { });
            }
            var mutant = Breeding.Mutate(parents[3], seed * 31, .9);
            Assert.True(Oklch.Contrast(ColorsEx.Parse(mutant.SymbolInk ?? mutant.Ink), ColorsEx.Parse(mutant.Color)) >= 3);
        }
    }

    [Fact]
    public void BreedingIgnoresTheCurrentCulture()
    {
        var old = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Design invCross; Design[] invPop;
        try
        {
            invCross = Breeding.Cross(A, B, 42);
            invPop = Breeding.Populate([A, B, C], 6, 3);
        }
        finally { CultureInfo.CurrentCulture = old; }

        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES"); // comma decimals
        try
        {
            Assert.Equal(invCross, Breeding.Cross(A, B, 42));
            Assert.Equal(invPop, Breeding.Populate([A, B, C], 6, 3));
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void EvolutionLeansTowardWhatWasChosenWithoutUniforming()
    {
        var parents = new[] { A, B, C };
        var history = new[] { Catalog.All[10], Catalog.All[11], Catalog.All[12], Catalog.All[13] };
        var evolved = Breeding.Evolve(parents, history, 8, 1234);
        var plain = Breeding.Populate(parents, 8, 1234);
        Assert.Equal(evolved, Breeding.Evolve(parents, history, 8, 1234));
        Assert.All(evolved, d => Assert.Equal(d, d.Validate()));
        double Distance(Design d, Design target) => Oklch.Delta(ColorsEx.Parse(d.Color), ColorsEx.Parse(target.Color));
        // Guided children are closer to the history's center than unguided ones…
        var attractor = history[1];
        Assert.True(evolved.Average(d => Distance(d, attractor)) < plain.Average(d => Distance(d, attractor)));
        // …but they are not clones of it.
        Assert.All(evolved, d => Assert.True(Distance(d, attractor) > .02));
        for (int i = 0; i < evolved.Length; i++)
            for (int j = i + 1; j < evolved.Length; j++)
                Assert.True(Distance(evolved[i], evolved[j]) >= .03);
    }

    [Fact]
    public void BrokenParentListsAreRefused()
    {
        Assert.Throws<ArgumentException>(() => Breeding.Populate([], 4, 1));
        Assert.Throws<ArgumentNullException>(() => Breeding.Populate(null!, 4, 1));
        Assert.Throws<ArgumentException>(() => Breeding.Populate([A, null!], 4, 1));
        // A count out of range is clamped, not fatal.
        Assert.Single(Breeding.Populate([A], 0, 1));
        Assert.Equal(4, Breeding.Populate([A], 4, 1).Length);
    }

    [Fact]
    public void EachTraitTakesItsOwnChance()
    {
        // Both colours of a child are moved by chance. If the two moves were the same number, they would always go together.
        var a = A with { Color = "#808080", End = "#808080" };
        var moves = Enumerable.Range(1, 200).Select(i => Breeding.Mutate(a, (ulong)i, 1)).Select(d => (Body: Oklch.Of(ColorsEx.Parse(d.Color)).L, End: Oklch.Of(ColorsEx.Parse(d.End)).L)).ToArray();
        double body = moves.Average(m => m.Body), end = moves.Average(m => m.End);
        double together = moves.Sum(m => (m.Body - body) * (m.End - end)) / Math.Sqrt(moves.Sum(m => Math.Pow(m.Body - body, 2)) * moves.Sum(m => Math.Pow(m.End - end, 2)));
        Assert.InRange(Math.Abs(together), 0, .3);
    }
}
