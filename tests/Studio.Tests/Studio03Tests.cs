using System.IO;
using System.Text;
using System.Windows.Media.Imaging;
using Studio.Art;
using Xunit;

namespace Studio.Core.Tests;

public sealed class Studio03Tests : IDisposable
{
    readonly string temp = Directory.CreateTempSubdirectory("Cromaleta-v03-").FullName;
    public void Dispose()
    {
        if (Path.GetFullPath(temp).StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-v03-"), StringComparison.OrdinalIgnoreCase))
            Directory.Delete(temp, true);
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData(Harmony.Monochromatic)]
    [InlineData(Harmony.Analogous)]
    [InlineData(Harmony.Complementary)]
    [InlineData(Harmony.Triadic)]
    [InlineData(Harmony.Tetradic)]
    public void PaletteRangeAndContrast(Harmony harmony)
    {
        foreach (var seed in new[] { "#326EFF", "#FFFFFF", "#000000", "#FF0055", "#888888" })
            for (int n = 2; n <= 12; n++)
            {
                var colors = Palette.Generate(seed, harmony, n);
                Assert.Equal(n, colors.Length);
                Assert.Equal(seed, colors[0]);
                Assert.Equal(n, colors.Distinct().Count());
                new Palette("Prueba", colors).Validate();
            }
        Assert.Throws<ArgumentOutOfRangeException>(() => Palette.Generate("#000000", harmony, 13));
        Assert.Throws<InvalidDataException>(() => new Palette("Empty", []).Validate());
        Assert.Throws<FormatException>(() => new Palette("Bad", ["#794FFE", "#FFFGGG"]).Validate());
    }

    [Theory]
    [InlineData("package.json", "node")]
    [InlineData("Cargo.toml", "rust")]
    [InlineData("PYPROJECT.toml", "python")]
    [InlineData("Studio.sln", "dotnet")]
    [InlineData("Studio.slnx", "dotnet")]
    [InlineData("Dockerfile", "docker")]
    [InlineData(".obsidian", "obsidian")]
    [InlineData("go.mod", "go")]
    [InlineData("build.gradle.kts", "java")]
    [InlineData("Gemfile", "ruby")]
    [InlineData("composer.json", "php")]
    [InlineData("pubspec.yaml", "flutter")]
    [InlineData("CMakeLists.txt", "cmake")]
    [InlineData("ProjectSettings", "unity")]
    public void ProjectsRecognizeNamesWithoutReadingContent(string marker, string kind)
    {
        var path = Path.Combine(temp, marker);
        if (kind is "obsidian" or "unity") Directory.CreateDirectory(path);
        else File.WriteAllBytes(path, [0xff, 0x00, 0x9a]);
        Directory.CreateDirectory(Path.Combine(temp, ".git"));
        var specific = new Rule(MatchKind.Project, kind, Catalog.All[1]).Validate();
        var git = new Rule(MatchKind.Project, "Git", Catalog.All[2]).Validate();
        Assert.True(specific.Matches(temp, 0));
        Assert.Equal(specific.Style, Rule.FirstStyle([specific, git], temp, 0));
        Assert.Equal(git.Style, Rule.FirstStyle([git, specific], temp, 0));
    }

    [Fact]
    public void CachedRulesRespectChangesAndOnlyReuseCategoryWithinOneFolder()
    {
        var a = Directory.CreateDirectory(Path.Combine(temp, "Projects")).FullName;
        var b = Directory.CreateDirectory(Path.Combine(temp, "Descargas")).FullName;
        var code = new Rule(MatchKind.Category, "code", Catalog.All[0]);
        var downloads = new Rule(MatchKind.Category, "downloads", Catalog.All[1]);
        var photo = new Rule(MatchKind.Category, "PHOTOS", Catalog.All[2]);
        var name = new Rule(MatchKind.Pattern, "^Projects$", Catalog.All[3]).Validate();
        var copy = name with { Value = "^Descargas$" };
        Assert.False(copy.Matches(a, 0));
        Assert.True(copy.Matches(b, 0));
        Assert.True(name.Matches(a, 0));
        Rule[] rules = [downloads, photo, code, name];
        Assert.Equal(code.Style, Rule.FirstStyle(rules, a, 0));
        Assert.Equal(downloads.Style, Rule.FirstStyle(rules, b, 0));
        File.WriteAllBytes(Path.Combine(a, "foto.jpg"), []);
        Assert.Equal(photo.Style, Rule.FirstStyle(rules, a, 0));
    }

    [Fact]
    public void ContentRulesShareOneFolderOnlyAndPreserveFirstMatch()
    {
        Rule Missing(string ext) => new(MatchKind.Content, ext, Catalog.All[0]);
        var image = new Rule(MatchKind.Content, "..JpG", Catalog.All[1]);
        var text = new Rule(MatchKind.Content, "txt", Catalog.All[2]);
        var name = new Rule(MatchKind.Name, Path.GetFileName(temp), Catalog.All[3]);
        var sub = Directory.CreateDirectory(Path.Combine(temp, "not-a-file.jpg")).FullName;
        File.WriteAllBytes(Path.Combine(sub, "nested.jpg"), []);
        File.WriteAllBytes(Path.Combine(temp, "readme.TxT"), []);
        Rule[] rules = [Missing(".mp4"), image, text];
        Assert.False(image.Matches(temp, 0));
        Assert.Equal(text.Style, Rule.FirstStyle(rules, temp, 0));
        Assert.Equal(image.Style, Rule.FirstStyle(rules, sub, 1));
        File.WriteAllBytes(Path.Combine(temp, "añadida.JPG"), []);
        Assert.Equal(image.Style, Rule.FirstStyle(rules, temp, 0));
        Assert.Equal(text.Style, Rule.FirstStyle([Missing("zip"), text, image], temp, 0));
        Assert.Equal(name.Style, Rule.FirstStyle([Missing("zip"), name, image], temp, 0));
        Assert.True(image.Matches(temp, 0));
    }

    [Fact]
    public void NonContentMatchDoesNotEnumerateAnUnavailableFolder()
    {
        var path = Path.Combine(temp, "absent");
        var name = new Rule(MatchKind.Name, "absent", Catalog.All[0]);
        var content = new Rule(MatchKind.Content, "png", Catalog.All[1]);
        Assert.Equal(name.Style, Rule.FirstStyle([name, content], path, 0));
        Assert.Throws<DirectoryNotFoundException>(() => Rule.FirstStyle([content, name], path, 0));
    }

    [Fact]
    public void DoesNotMistakeNestedProjectsOrLookalikesForProjects()
    {
        Directory.CreateDirectory(Path.Combine(temp, "Cargo.toml"));
        File.WriteAllText(Path.Combine(temp, "Cargo.toml", "package.json"), "");
        File.WriteAllText(Path.Combine(temp, "folder.sln.old"), "");
        Assert.Empty(Rule.DetectProjects(temp));
        Assert.Throws<InvalidDataException>(() => new Rule(MatchKind.Project, "invalid", new()).Validate());
    }

    [Fact]
    public void CatalogSymbolsCompileAtSmallSizesAndInBold()
    {
        EngineTests.Sta(() =>
        {
            Assert.Equal(355, Catalog.Names.Count);
            Assert.Equal(182, Catalog.Filled.Count);
            foreach (var key in Catalog.Glyphs.Keys)
            {
                Assert.False(Painter.GlyphGeometry(key).Bounds.IsEmpty, key);
                var d = new Design { Symbol = key }.Validate();
                Assert.Equal(16, Painter.Draw(d, 16).PixelWidth);
                Assert.Equal(48, Painter.Draw(d with { GlyphStyle = GlyphStyle.Bold }, 48).PixelWidth);
                Assert.NotEmpty(Catalog.Title(key, true));
                Assert.NotEmpty(Catalog.Title(key, false));
            }
            return 0;
        });
    }

    [Fact]
    public void RetiredSymbolsStillLoadInSavedDesigns()
    {
        string[] oldKeys = ["lock", "sun", "moon", "lab", "chart", "users", "box", "term", "bug", "globe", "headphones", "photo", "disc", "bolt", "pixel", "rocket", "cup", "flag", "bike", "coffee", "flower", "paw", "peak", "wave", "pine", "drop", "gem", "time", "layers", "palette"];
        foreach (string key in oldKeys)
        {
            Assert.False(Catalog.Names.ContainsKey(key));
            new Design { Symbol = key, Badge = key }.Validate();
        }
    }

    [Fact]
    public void CatalogUsesEachPhysicalModelOnce()
    {
        Assert.Equal(109, Enum.GetValues<Shape>().Length);
        Assert.Equal(94, Catalog.All.Count);
        Assert.Equal(Catalog.All.Count, Catalog.All.Select(d => d.Shape).Distinct().Count());
        Assert.All(Catalog.All, d => Assert.True(d.Shape >= Shape.Vault, d.English));
    }

    [Fact]
    public void DistinctModelsUseWholeSmallCanvas()
    {
        EngineTests.Sta(() =>
        {
            var hashes = new HashSet<string>();
            foreach (var shape in Enum.GetValues<Shape>())
            {
                var design = new Design { Shape = shape };
                var sample = Painter.Draw(design, 24);
                Assert.True(hashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Painter.Png(sample)))), shape.ToString());
                int[] pixels = new int[24 * 24];
                sample.CopyPixels(pixels, 96, 0);
                Assert.True(pixels.Count(p => ((uint)p >> 24) > 127) >= 300, shape.ToString());
                using var s = new MemoryStream(Painter.Ico(design));
                Assert.Equal(Painter.Sizes.Length, new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.Count);
            }
            return 0;
        });
    }

    [Theory]
    [InlineData("linearGradient")]
    [InlineData("radialGradient")]
    public void SvgGradientWithNestedTransforms(string kind)
    {
        var path = Path.Combine(temp, "pixel.svg");
        File.WriteAllText(path, $"""
            <svg viewBox="0 0 100 100" xmlns="http://www.w3.org/2000/svg">
              <defs><{kind} id="ink"><stop offset="0" stop-color="#f00"/><stop offset="100%" stop-color="#00f"/></{kind}></defs>
              <g transform="translate(20,30) scale(2)"><rect transform="rotate(90 10 10)" width="20" height="20" fill="url(#ink)"/></g>
            </svg>
            """);
        EngineTests.Sta(() =>
        {
            var img = SafeImage.LoadPng(SafeImage.Import(path));
            int[] p = new int[512 * 512]; img.CopyPixels(p, 2048, 0);
            Assert.Equal(0, p[50 * 512 + 50]);
            Assert.Equal(0, p[255 * 512 + 340]);
            Assert.NotEqual(0, p[255 * 512 + 210]);
            Assert.NotEqual(p[255 * 512 + 210], p[165 * 512 + 210]);
            return 0;
        });
    }

    [Theory]
    [InlineData("<script/>")]
    [InlineData("<image href='file:///missing.jpg'/>")]
    [InlineData("<rect fill='url(https://example.invalid/a)'/>")]
    [InlineData("<rect width='1' height='1' fill='url(#missing)'/>")]
    [InlineData("<rect onload='x'/>")]
    [InlineData("<rect width='-5' height='5'/>")]
    [InlineData("<rect width='5' height='-5'/>")]
    [InlineData("<g transform='translate(0) scale(9999)'><circle r='2'/></g>")]
    [InlineData("<g transform='scale(0)'><rect width='1' height='1'/></g>")]
    [InlineData("<defs><linearGradient id='x' href='javascript:x'/></defs>")]
    [InlineData("<path id='abc'/><path id='abc'/>")]
    [InlineData("<foreignObject/>")]
    public void StaticSvgRejectsActiveOrAmbiguousData(string body)
    {
        var path = Path.Combine(temp, "bad.svg");
        File.WriteAllText(path, $"<svg>{body}</svg>");
        EngineTests.Sta(() => Assert.Throws<InvalidDataException>(() => SafeImage.Import(path)));
    }

    [Fact]
    public void ManagedPlanTracksTopmostApplicationAndUndo()
    {
        var engine = new Engine(new Journal(Path.Combine(temp, "state")));
        var dir = Directory.CreateDirectory(Path.Combine(temp, "folders")).FullName;
        var ini = Path.Combine(dir, "desktop.ini");
        byte[] old = Encoding.ASCII.GetBytes("[.ShellClassInfo]\r\nIconResource=other.ico,1\r\n");
        File.WriteAllBytes(ini, old);
        var ico = EngineTests.Sta(() => Painter.Ico(new Design()));
        var token = TestContext.Current.CancellationToken;
        var first = engine.Apply(new(dir, "One", ico, Symbol: "spark"));
        var preview = Assert.Single(engine.PlanManaged(token));
        Assert.Equal(first.Id, preview.ManagedId);
        Assert.Equal("spark", preview.Symbol);
        var second = engine.Apply(new(dir, "Two", ico, preview.Revision, preview.ManagedId, "tabler-apple"));
        Assert.Equal(second.Id, Assert.Single(engine.PlanManaged(token)).ManagedId);
        engine.Undo(second.Id);
        Assert.Equal(first.Id, Assert.Single(engine.PlanManaged(token)).ManagedId);
        engine.Undo(first.Id);
        Assert.Empty(engine.PlanManaged(token));
        Assert.Equal(old, File.ReadAllBytes(ini));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GlobalThemeRejectsExternalChangesBeforeAndAfterPreview(bool ini)
    {
        var engine = new Engine(new Journal(Path.Combine(temp, "state")));
        var folder = Directory.CreateDirectory(Path.Combine(temp, "folders")).FullName;
        var ico = EngineTests.Sta(() => Painter.Ico(new Design()));
        var entry = engine.Apply(new(folder, "A", ico));
        var preview = Assert.Single(engine.PlanManaged(TestContext.Current.CancellationToken));
        var file = Path.Combine(folder, ini ? "desktop.ini" : entry.IconName);
        long length = new FileInfo(file).Length;
        using (var stream = File.Open(file, FileMode.Append, FileAccess.Write)) stream.WriteByte(42);
        var changed = File.ReadAllBytes(file);
        var target = Assert.Single(engine.PlanManaged(TestContext.Current.CancellationToken));
        Assert.NotNull(target.Error);
        Assert.Throws<IOException>(() => engine.Apply(new(folder, "B", ico, preview.Revision, preview.ManagedId)));
        Assert.Equal(changed, File.ReadAllBytes(file));
        Assert.Single(engine.History.List(TestContext.Current.CancellationToken));
        Assert.Throws<OperationCanceledException>(() => engine.PlanManaged(new CancellationToken(true)));
        using (var stream = File.Open(file, FileMode.Open, FileAccess.Write)) stream.SetLength(length);
        engine.Undo(entry.Id);
    }
}
