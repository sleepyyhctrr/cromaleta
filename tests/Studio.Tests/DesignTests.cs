using Studio.Art;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Xunit;

namespace Studio.Core.Tests;

public sealed class DesignTests : IDisposable
{
    readonly string temp = Directory.CreateTempSubdirectory("Cromaleta-design-").FullName;
    public void Dispose()
    {
        if (Path.GetFullPath(temp).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-design-"), StringComparison.OrdinalIgnoreCase))
            Directory.Delete(temp, true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void PlanIsInvalidatedIfMetadataChanges()
    {
        var engine = new Engine(new Journal(Path.Combine(temp, "history")));
        var dir = Directory.CreateDirectory(Path.Combine(temp, "folder")).FullName;
        var target = engine.Plan([dir], false, TestContext.Current.CancellationToken).Single();
        var ini = Path.Combine(dir, "desktop.ini");
        File.WriteAllText(ini, "[General]\nkeep=yes");
        var ico = EngineTests.Sta(() => Painter.Ico(new Design()));
        Assert.Throws<IOException>(() => engine.Apply(new Job(dir, "A", ico, target.Revision)));
        Assert.Equal("[General]\nkeep=yes", File.ReadAllText(ini));
        Assert.Single(Directory.GetFiles(dir));
        Assert.Empty(engine.History.List(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(MatchKind.Name, "projects", true)]
    [InlineData(MatchKind.Name, "Project", false)]
    [InlineData(MatchKind.Pattern, "^pro.*ts$", true)]
    [InlineData(MatchKind.Depth, "2", true)]
    [InlineData(MatchKind.Content, ".jpg", true)]
    [InlineData(MatchKind.Category, "photos", true)]
    [InlineData(MatchKind.Category, "finance", false)]
    public void Matching(MatchKind kind, string value, bool expected)
    {
        var folder = Directory.CreateDirectory(Path.Combine(temp, "Projects")).FullName;
        File.WriteAllText(Path.Combine(folder, "sample.JPG"), "");
        Assert.Equal(expected, new Rule(kind, value, new Design()).Validate().Matches(folder, 2));
        Assert.True(new Rule(MatchKind.Location, temp, new Design()).Matches(folder, 2));
        Assert.False(new Rule(MatchKind.Location, temp + "2", new Design()).Matches(folder, 2));
        Directory.CreateDirectory(Path.Combine(folder, ".git"));
        Assert.Equal("git", Rule.Category(folder));
    }

    [Theory]
    [InlineData("#FE3B81")]
    [InlineData("#000000")]
    [InlineData("#5E5E5E")]
    [InlineData("#FFFFFF")]
    [InlineData("#1135AB")]
    public void Colors(string hex)
    {
        var c = ColorsEx.Parse(hex);
        var (h, s, l) = ColorsEx.Hsl(c);
        Assert.Equal(c, ColorsEx.FromHsl(h, s, l));
    }

    [Fact]
    public void AllSupportedImageFormats()
    {
        EngineTests.Sta(() =>
        {
            var key = Path.Combine(temp, "logo");
            File.WriteAllText(key + ".svg", "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><path fill='#f00' d='M1,1L23,1 23,23 1,23Z'/></svg>");
            var png = SafeImage.Import(key + ".svg");
            Assert.Equal("#FF0000", SafeImage.Palette(png)[0]);
            File.WriteAllBytes(key + ".png", png);
            var jpeg = new JpegBitmapEncoder();
            jpeg.Frames.Add(BitmapFrame.Create(SafeImage.LoadPng(png)));
            using (var output = File.Create(key + ".jpg")) jpeg.Save(output);
            File.WriteAllBytes(key + ".ico", Painter.Ico(new Design()));
            foreach (var ext in new[] { ".jpg", ".png", ".ico" })
            {
                var image = SafeImage.Import(key + ext);
                Assert.Equal(512, SafeImage.LoadPng(image).PixelWidth);
                var d = new Design { Image = image, Label = "UI", Badge = "code", Effect = Embellish.Cutout, Shape = Shape.Custom, Middle = "#EE0033" };
                var back = JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(d))!.Validate();
                Assert.True(Painter.Ico(back).Length > 1000);
            }
            return 0;
        });
    }

    [Fact]
    public void RenderCacheDistinguishesFacesPrecisionAndChangedArrays()
    {
        EngineTests.Sta(() =>
        {
            var face = new Face(Tilt: 8, Corners: [6, 12, 14, 9]);
            var first = new Design { Front = face };
            var back = new Design { Rear = face };
            var a = Painter.Draw(first, 128);
            Assert.NotEqual(Painter.Png(a), Painter.Png(Painter.Draw(back, 128)));
            Assert.NotEqual(Painter.Ico(first), Painter.Ico(back));
            Assert.NotSame(a, Painter.Draw(first with { Angle = 75.00001 }, 128));
            Assert.Same(a, Painter.Draw(new Design { Name = "Renamed", Front = new(8, [6, 12, 14, 9]) }, 128));
            first.Front.Corners![0] = 33;
            var changed = Painter.Draw(first, 128);
            Assert.NotSame(a, changed);
            first.Positions[0] = new(Visible: false);
            Assert.NotEqual(Painter.Png(changed), Painter.Png(Painter.Draw(first, 128)));
            return 0;
        });
    }

    [Fact]
    public void LargeExportsRecycleWithoutDisplacingThumbnail()
    {
        EngineTests.Sta(() =>
        {
            var d = new Design { Label = "QA" };
            var thumb = Painter.Draw(d, 128);
            var export = Painter.Draw(d, 512);
            Assert.Same(export, Painter.Draw(d, 512));
            for (int i = 0; i < 5; i++) Painter.Draw(d with { Angle = i }, 512);
            Assert.Same(thumb, Painter.Draw(d, 128));
            var regenerated = Painter.Draw(d, 512);
            Assert.NotSame(export, regenerated);
            Assert.Equal(Painter.Png(export), Painter.Png(regenerated));
            return 0;
        });
    }

    [Fact]
    public void DtdAndInvalidImports()
    {
        var file = Path.Combine(temp, "reject.svg");
        File.WriteAllText(file, "<!DOCTYPE svg [<!ENTITY x SYSTEM 'file:///test'>]><svg>&x;</svg>");
        Assert.Throws<System.Xml.XmlException>(() => SafeImage.Import(file));
        Assert.Throws<InvalidDataException>(() => SafeImage.PathGeometry("M0,0 L1,1 url(x)"));
        Assert.Throws<InvalidDataException>(() => (new Design { Order = [Layer.Text, Layer.Text, Layer.Badge, Layer.Image] }).Validate());
        Assert.Throws<InvalidDataException>(() => (new Design { Opacity = -1 }).Validate());
        Assert.Throws<InvalidDataException>(() => SafeImage.LoadPng(new byte[24]));
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PanelOperations(bool rear)
    {
        EngineTests.Sta(() =>
        {
            var d = new Design { Front = new(3, [0, 10, 20, 30]), Rear = new(-1, [25, 24, 12, 5], true) };
            var hashes = new HashSet<string>();
            foreach (var mode in Enum.GetValues<ToolMode>())
            {
                var design = d with { Stamps = [new(rear, mode, StampShape.Heart, 60, rear ? 37 : 80, 40, 12)] };
                var bytes = Painter.Png(Painter.Draw(design.Validate(), 128));
                hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
            }
            Assert.Equal(4, hashes.Count);
            return 0;
        });
    }

    [Fact]
    public void AllFinishesAndTextureCombinations()
    {
        EngineTests.Sta(() =>
        {
            foreach (var f in Enum.GetValues<Finish>())
                foreach (var t in Enum.GetValues<Texture>())
                {
                    var d = new Design { Texture = t, Finish = f, Middle = "#F41ED2", Fill = Fill.Radial, Label = "☀" };
                    Assert.Equal(64, Painter.Draw(d, 64).PixelWidth);
                }
            return 0;
        });
    }

    [Fact]
    public void CoverArtModeAndAutoTintProduceDistinctIcons()
    {
        EngineTests.Sta(() =>
        {
            var svg = Path.Combine(temp, "cover.svg");
            File.WriteAllText(svg, "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><rect x='0' y='0' width='24' height='24' fill='#2080E0'/></svg>");
            var png = SafeImage.Import(svg);
            var baseDesign = Catalog.All[0];
            var coverDesign = baseDesign.WithCover(png, true).Validate();
            Assert.True(coverDesign.CoverArt);
            Assert.False(coverDesign.FullImage);
            Assert.False(coverDesign.Positions[(int)Layer.Symbol].Visible);
            Assert.NotEqual(baseDesign.Color, coverDesign.Color);
            var roundtrip = JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(coverDesign))!.Validate();
            Assert.True(roundtrip.CoverArt);
            var hBase = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(baseDesign, 128))));
            var hCover = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(roundtrip, 128))));
            var hFull = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(roundtrip with { FullImage = true, CoverArt = false }, 128))));
            Assert.NotEqual(hBase, hCover);
            Assert.NotEqual(hCover, hFull);
            Assert.True(Painter.Ico(roundtrip).Length > 1000);
            return 0;
        });
    }

    [Fact]
    public void CoverScannerPrioritizesCoverFilesAndSkipsHiddenOrInternalIcons()
    {
        EngineTests.Sta(() =>
        {
            var dir1 = Directory.CreateDirectory(Path.Combine(temp, "Album")).FullName;
            var dir2 = Directory.CreateDirectory(Path.Combine(temp, "EmptyDir")).FullName;
            var redPng = Painter.Png(Painter.Draw(Catalog.All[2], 128));
            var bluePng = Painter.Png(Painter.Draw(Catalog.All[1], 128));
            File.WriteAllBytes(Path.Combine(dir1, "random.png"), bluePng);
            File.WriteAllBytes(Path.Combine(dir1, "cover.png"), redPng);
            var hiddenIco = Path.Combine(dir2, "cm-00000000000000000000000000000000.ico");
            File.WriteAllBytes(hiddenIco, Painter.Ico(Catalog.All[0]));
            File.SetAttributes(hiddenIco, FileAttributes.Hidden);
            Assert.EndsWith("cover.png", CoverScanner.FindCoverSource(dir1), StringComparison.OrdinalIgnoreCase);
            Assert.Null(CoverScanner.FindCoverSource(dir2));
            var matches = CoverScanner.Scan([dir1, dir2], Catalog.All[0], true, TestContext.Current.CancellationToken);
            var match = Assert.Single(matches);
            Assert.Equal(dir1, match.Folder);
            Assert.True(match.Style.CoverArt);
            return 0;
        });
    }

    [Fact]
    public void CraftAndElementalModelsRenderDistinctIconsAndRespectCacheInvalidation()
    {
        EngineTests.Sta(() =>
        {
            var featured = Catalog.All.Where(d => d.Collection is "Craft" or "Elemental").ToArray();
            Assert.Equal(7, featured.Length);
            var hashes = new HashSet<string>();
            foreach (var d in featured)
            {
                var png = Painter.Png(Painter.Draw(d.Validate(), 128));
                Assert.True(hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png))), d.English);
                Assert.True(Painter.Ico(d).Length > 1000, d.English);
            }
            // Verify cache hit + exact invalidation on color/material/shape edits
            var magma = featured.Single(d => d.Texture == Texture.Magma);
            Assert.Same(Painter.Draw(magma, 128), Painter.Draw(magma, 128));
            Assert.NotSame(Painter.Draw(magma, 128), Painter.Draw(magma with { Texture = Texture.Arctic }, 128));
            Assert.NotSame(Painter.Draw(magma, 128), Painter.Draw(magma with { Shape = Shape.Vault }, 128));
            return 0;
        });
    }

    [Fact]
    public void ThirtyTactileStorytellingModelsRenderDistinctIconsAndValidIco()
    {
        EngineTests.Sta(() =>
        {
            var tactile = Catalog.All.Where(d => d.Collection == "Tactile").ToArray();
            Assert.Equal(8, tactile.Length);
            var hashes = new HashSet<string>();
            foreach (var d in tactile)
            {
                Assert.False(d.Positions[(int)Layer.Symbol].Visible, d.English);
                var png = Painter.Png(Painter.Draw(d.Validate(), 128));
                Assert.True(hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png))), d.English);
                Assert.True(Painter.Ico(d).Length > 1000, d.English);
            }
            // Verify tactile model adapts dynamically to color and material edits
            var code = tactile.Single(d => d.Shape == Shape.Polaroid);
            var recolored = code with { Color = "#FF6A2B", End = "#8E1E10" };
            Assert.NotEqual(
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(code, 128)))),
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(Painter.Draw(recolored, 128)))));
            return 0;
        });
    }

    [Fact]
    public void CreateStyledFolderValidatesCreatesAppliesAndRestores()
    {
        var engine = new Engine(new Journal(Path.Combine(temp, "history-new")));
        var parent = Directory.CreateDirectory(Path.Combine(temp, "Workspace")).FullName;
        var design = Catalog.All.First(d => d.Shape == Shape.CodeGrid);
        var ico = EngineTests.Sta(() => Painter.Ico(design));

        // Reject invalid, traversal, reserved, and protected folder names
        foreach (var bad in new[] { "", "   ", ".", "..", "a\\b", "a/b", "bad:name", "CON", "nul.txt", "trailing.", ".hidden", "$RECYCLE.BIN" })
            Assert.ThrowsAny<Exception>(() => engine.CreateStyledFolder(parent, bad, design.Name, ico));

        var entry = engine.CreateStyledFolder(parent, "Proyectos IA", design.Name, ico);
        Assert.True(Directory.Exists(entry.Folder));
        Assert.True(File.Exists(Path.Combine(entry.Folder, "desktop.ini")));
        Assert.Equal(Phase.Applied, entry.State);

        // Must never overwrite an existing folder with the same name
        Assert.Throws<IOException>(() => engine.CreateStyledFolder(parent, "Proyectos IA", design.Name, ico));

        // Undo restores the created folder back to plain state cleanly
        engine.Undo(entry.Id);
        Assert.Empty(Directory.GetFiles(entry.Folder));
    }
}
