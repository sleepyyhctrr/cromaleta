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
        Assert.Empty(engine.History.List());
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
}
