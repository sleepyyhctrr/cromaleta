using System.IO;
using Studio.Art;
using System.Text.Json;
using Xunit;

namespace Studio.Core.Tests;

public sealed class StickerStackTests
{
    static Sticker S(string symbol, bool locked = false) => new(symbol, "#FFFFFF", new Placement(), locked);

    [Fact]
    public void MoveSwapsAdjacentUnlockedStickersOnly()
    {
        Sticker[] items = [S("heart"), S("spark")];
        var moved = StickerStack.Move(items, 0, 1);
        Assert.NotSame(items, moved);
        Assert.Equal(("spark", "heart"), (moved[0].Symbol, moved[1].Symbol));
        Assert.Equal(("heart", "spark"), (items[0].Symbol, items[1].Symbol));
        Assert.Equal(items, StickerStack.Move(moved, 1, -1));
        Assert.Same(items, StickerStack.Move(items, -1, 1));
        Assert.Same(items, StickerStack.Move(items, 2, -1));
        Assert.Same(items, StickerStack.Move(items, 0, 0));
        Assert.Same(items, StickerStack.Move(items, 0, 2));
        Sticker[] blocked = [S("heart", true), S("spark")];
        Assert.Same(blocked, StickerStack.Move(blocked, 0, 1));
        Assert.Same(blocked, StickerStack.Move(blocked, 1, -1));
    }

    [Fact]
    public void RemovePreservesOriginalAndRejectsLocksAndInvalidIndices()
    {
        Sticker[] items = [S("heart"), S("spark")];
        var removed = StickerStack.Remove(items, 0);
        Assert.Equal(items[1], Assert.Single(removed));
        Assert.Equal(("heart", 2), (items[0].Symbol, items.Length));
        Assert.Same(items, StickerStack.Remove(items, -1));
        Assert.Same(items, StickerStack.Remove(items, 2));
        Sticker[] locked = [S("heart", true), S("spark")];
        Assert.Same(locked, StickerStack.Remove(locked, 0));
    }

    [Fact]
    public void LockedOnlyAllowsUnlockWithSameFields()
    {
        Sticker locked = S("heart", true);
        Sticker[] items = [locked, S("spark")];
        var unlock = locked with { Locked = false };
        var replaced = StickerStack.Replace(items, 0, unlock);
        Assert.NotSame(items, replaced);
        Assert.Same(locked, items[0]);
        Assert.Equal(unlock, replaced[0]);
        Assert.Same(items, StickerStack.Replace(items, 0, locked));
        Assert.Same(items, StickerStack.Replace(items, 0, S("spark")));
        Assert.Same(items, StickerStack.Replace(items, 2, unlock));
        Assert.Equal(S("spark"), StickerStack.Replace(replaced, 0, S("spark"))[0]);
    }

    [Fact]
    public void PresetRoundTripPreservesStickersAndOlderDesignsHaveNone()
    {
        var old = JsonSerializer.Deserialize<Design>("{}")!.Validate();
        Assert.Empty(old.Stickers);
        var d = old with { Stickers = [S("heart", true), S("spark")], PositionLocks = 5 };
        var copy = JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(d))!.Validate();
        Assert.Equal(d.Stickers, copy.Stickers);
        Assert.True(copy.IsPinned(Layer.Symbol));
        Assert.False(copy.IsPinned(Layer.Text));
        Assert.True(copy.IsPinned(Layer.Image));
    }

    [Fact]
    public void RejectsUnboundedOrMalformedStickerData()
    {
        var d = new Design();
        Assert.Throws<InvalidDataException>(() => (d with { Stickers = [S("unknown-key")] }).Validate());
        Assert.Throws<InvalidDataException>(() => (d with { Stickers = [S("heart") with { Position = new Placement(double.NaN) }] }).Validate());
        Assert.Throws<InvalidDataException>(() => (d with { Stickers = [.. Enumerable.Repeat(S("heart"), StickerStack.Limit + 1)] }).Validate());
        Assert.Throws<InvalidDataException>(() => (d with { PositionLocks = 16 }).Validate());
        Assert.Throws<FormatException>(() => (d with { Stickers = [S("spark") with { Ink = "#GGGGGG" }] }).Validate());
    }

    [Fact]
    public void CachedArtworkTracksStickerChangesAndHiddenOverlays()
    {
        var d = new Design { Stickers = [new("heart", "#EE6689", new Placement(68, 42, .48))] };
        byte[] Pixels() => Painter.Png(Painter.Draw(d, 128));
        var heart = Pixels();
        d.Stickers[0] = d.Stickers[0] with { Symbol = "star" };
        Assert.NotEqual(heart, Pixels());
        d.Stickers[0] = d.Stickers[0] with { Position = new Placement(Visible: false) };
        Assert.Equal(Painter.Png(Painter.Draw(d with { Stickers = [] }, 128)), Pixels());
    }
}
