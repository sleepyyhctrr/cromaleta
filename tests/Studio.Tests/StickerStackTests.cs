using Studio.Lumen;
using Studio.App;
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
    public void ATwinIsFreeAsideAndInsideTheCanvas()
    {
        var picture = new byte[] { 1, 2, 3 };
        var of = S("heart", true) with { Picture = picture, Position = new Placement(76, 51, .4, 7) };
        var twin = StickerStack.Twin(of);
        Assert.False(twin.Locked);
        Assert.Same(picture, twin.Picture);
        Assert.Equal(of.Position with { X = 102, Y = 67 }, twin.Position);
        Assert.Equal(of.Position with { X = 102, Y = 94 }, StickerStack.Twin(of with { Position = of.Position with { X = 128, Y = 110 } }).Position);
    }

    [Theory]
    [InlineData((int)UiLanguage.SimplifiedChinese, "Microsoft YaHei UI")]
    [InlineData((int)UiLanguage.TraditionalChinese, "Microsoft JhengHei UI")]
    [InlineData((int)UiLanguage.Korean, "Malgun Gothic")]
    public void EachLanguageAsksForItsOwnCharactersAfterTheLatinOnes(int language, string family)
    {
        string source = Studio.App.Platform.UiFonts.For((UiLanguage)language).Source;
        Assert.StartsWith(Studio.App.Platform.UiFonts.Text.Source + ", " + family, source);
        Assert.Equal(Studio.App.Platform.UiFonts.Text.Source, Studio.App.Platform.UiFonts.For(UiLanguage.Spanish).Source);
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

    [Fact]
    public void CacheTellsPicturesApartWithoutKeepingThem()
    {
        var picture = EngineTests.Sta(() =>
        {
            byte[] Photo(string color) => Painter.Png(Painter.Draw(new Design { Color = color, End = color }, 64));
            Design With(byte[] png) => new() { Stickers = [S("heart") with { Picture = png }] };
            byte[] red = Photo("#C02020"), blue = Photo("#2020C0");
            var d = With(red);
            var first = Painter.Draw(d, 64);
            Assert.Same(first, Painter.Draw(d, 64));
            Assert.Same(first, Painter.Draw(With(red), 64));
            Assert.NotEqual(Painter.Png(first), Painter.Png(Painter.Draw(With(blue), 64)));
            d.Stickers[0] = d.Stickers[0] with { Picture = blue };
            Assert.Same(Painter.Draw(With(blue), 64), Painter.Draw(d, 64));
            return new WeakReference(red);
        });
        // The drawing is still in the cache. The picture of its owner must not be.
        for (int i = 0; i < 5 && picture.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
        Assert.False(picture.IsAlive);
    }

    static readonly Sticker[] Stuck = [new("heart", "#D0304A", new(50, -30, .8, -12)), new("star", "#FFC83D", new(-52, 20, .7, 15)), new("music", "#3B6FE0", new(48, 38, .6))];

    [Theory]
    [InlineData(48)]
    [InlineData(256)]
    public void StickersAreTheSameOnAnyMatter(int size)
    {
        // Where the stickers are opaque, not one of their pixels may depend on what is behind.
        var bare = Catalog.All.First(d => d.English == "Boarding Pass") with { Positions = [new(Visible: false), new(), new(), new()] };
        byte[] Pixels(Design d) { var data = new byte[size * size * 4]; Painter.Draw(d, size).CopyPixels(data, size * 4, 0); return data; }
        byte[] dark = Pixels(bare with { Color = "#000000", End = "#000000", Stickers = Stuck }), light = Pixels(bare with { Color = "#FFFFFF", End = "#FFFFFF", Stickers = Stuck });
        int[] opaque = [.. Enumerable.Range(0, size * size).Where(i => dark[i * 4 + 3] == 255 && Enumerable.Range(0, 4).All(c => dark[i * 4 + c] == light[i * 4 + c]))];
        byte[] plain = Pixels(bare);
        opaque = [.. opaque.Where(i => Enumerable.Range(0, 3).Any(c => plain[i * 4 + c] != dark[i * 4 + c]))];
        Assert.True(opaque.Length > size * size / 25, $"{opaque.Length} pixels to compare");
        foreach (var matter in Enum.GetValues<Matter>())
        {
            byte[] made = Pixels(bare with { Matter = matter, Stickers = Stuck });
            Assert.Equal(0, opaque.Count(i => Enumerable.Range(0, 3).Any(c => Math.Abs(made[i * 4 + c] - dark[i * 4 + c]) > 1)));
        }
    }

    [Fact]
    public void AFolderWhoseStickersAreNotKnownIsLeftAlone()
    {
        var root = Directory.CreateTempSubdirectory("croma-stickers-");
        try
        {
            var vm = new Workspace(new Journal(Path.Combine(root.FullName, "data")));
            string Folder(string name) => Directory.CreateDirectory(Path.Combine(root.FullName, name)).FullName;
            var pass = Catalog.All.First(d => d.English == "Boarding Pass"); var edited = pass with { Stickers = Stuck };
            string plain = Folder("plain"), noted = Folder("noted"), before = Folder("before");
            // As 1.3 did it: the history only keeps the name, which is that of the design before the stickers.
            foreach (var (folder, icon) in new[] { (plain, Painter.Ico(pass)), (before, Painter.Ico(edited)) }) vm.Engine.Apply(new(folder, vm.Language.Title(pass), icon, Symbol: pass.Symbol));
            Assert.Equal(plain, Assert.Single(FolderLooks.Choose(vm, [plain, before])).Target.Folder);
            // Another copy of Cromaleta, with a history of its own, does not know what was put here.
            Assert.Empty(FolderLooks.Choose(new Workspace(new Journal(Path.Combine(root.FullName, "another"))), [before, plain]));
            vm.Engine.Apply(new(noted, vm.Language.Title(edited), vm.Looks.Icon(edited), Symbol: edited.Symbol));
            Assert.Equal(Stuck, Assert.Single(FolderLooks.Choose(vm, [noted])).Own.Stickers);
        }
        finally
        {
            // Windows only shows the icon of a folder that is marked as read-only.
            foreach (var entry in root.EnumerateFileSystemInfos("*", SearchOption.AllDirectories)) entry.Attributes = FileAttributes.Normal;
            root.Delete(true);
        }
    }

    [Fact]
    public void NobodyMakesAFlatSymbolAnyMore()
    {
        static bool Flat(Design d) => d.Positions[0].Visible && d.GlyphStyle != GlyphStyle.Sticker;
        var saved = new Design { Symbol = "star", GlyphStyle = GlyphStyle.Outline, Effect = Embellish.Engraved };
        Assert.True(Flat(saved));
        // One that was saved with it still opens as it was.
        Assert.Equal(saved, saved.Validate());
        foreach (string text in new[] { "Cristal verde con lluvia", "Green glass with rain", "绿色玻璃，雨" })
            foreach (var from in new[] { Catalog.All[3], saved, saved with { Effect = Embellish.Cutout } })
            {
                var made = Phrase.Read(text, from).Design;
                Assert.True(made.Positions[0].Visible && !Flat(made) && made.Effect != Embellish.Cutout, text);
            }
        Assert.DoesNotContain(Breeding.Populate([saved, Catalog.All[5]], 24, 7), Flat);
        Assert.DoesNotContain(Breeding.Populate([saved], 24, 7), Flat);
    }
}
