using System.IO;
using System.Numerics;
using System.Text.Json;
using Studio.Art;
using Studio.Lumen;
using Xunit;

namespace Studio.Core.Tests;

public sealed class LumenTests
{
    private static readonly Design Sample = Catalog.All[0];
    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public void EveryMatterIsRepeatableAndDistinct()
    {
        var seen = new HashSet<string>();
        foreach (var matter in Enum.GetValues<Matter>())
        {
            var design = Sample with { Matter = matter };
            var first = Relief.Build(design, 64, Stop).Render(Pose.Default);
            Assert.Equal(first, Relief.Build(design, 64, Stop).Render(Pose.Default));
            Assert.True(seen.Add(Convert.ToHexString(first)), matter.ToString());
            Assert.Contains(first.Where((_, i) => i % 4 == 3), a => a == 255);
        }
    }

    [Fact]
    public void ExportedFramesMatchTheScreen()
    {
        var design = Sample with { Matter = Matter.Leather };
        var ico = Painter.Ico(design);
        Assert.Equal(Painter.Sizes.Length, BitConverter.ToUInt16(ico, 4));
        for (int i = 0; i < Painter.Sizes.Length; i++)
        {
            int length = BitConverter.ToInt32(ico, 6 + i * 16 + 8), offset = BitConverter.ToInt32(ico, 6 + i * 16 + 12);
            using var frame = new MemoryStream(ico, offset, length);
            var decoded = new System.Windows.Media.Imaging.PngBitmapDecoder(frame, System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0];
            Assert.Equal(Painter.Sizes[i], decoded.PixelWidth);
            // Relief.Draw goes around the caches of Painter, so this is a second, independent calculation.
            var again = Relief.Draw(design, Painter.Sizes[i]);
            Assert.Equal(Painter.Png(again), ico.AsSpan(offset, length).ToArray());
        }
    }

    [Fact]
    public void LightAndPoseChangeThePictureAndTheDefaultComesBack()
    {
        var stage = Relief.Build(Sample with { Matter = Matter.Steel }, 96, Stop);
        var before = stage.Render(Pose.Default);
        Assert.NotEqual(before, stage.Render(new(Vector3.Normalize(new(.6f, -.3f, .6f)))));
        Assert.NotEqual(before, stage.Render(Pose.Default with { Yaw = .3f }));
        Assert.Equal(before, stage.Render(Pose.Default));
    }

    [Fact]
    public void EveryShapeCanBeMadeOfMatter()
    {
        foreach (var shape in Enum.GetValues<Shape>())
        {
            var data = Relief.Build(Sample with { Shape = shape, Matter = Matter.Porcelain }, 24, Stop).Render(Pose.Default);
            int solid = 0;
            for (int i = 3; i < data.Length; i += 4) if (data[i] > 200) solid++;
            Assert.True(solid > 24 * 24 / 5, $"{shape} {solid}");
        }
    }

    [Fact]
    public void ClassicDesignsAreUntouched()
    {
        Assert.Null(Sample.Matter);
        Assert.False(Relief.Handles(Sample));
        Assert.DoesNotContain("Matter", JsonSerializer.Serialize(Sample));
        var saved = JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Sample with { Matter = Matter.Wax }))!;
        Assert.Equal(Matter.Wax, saved.Matter);
        Assert.Throws<InvalidDataException>(() => (Sample with { Matter = (Matter)99 }).Validate());
    }

    private static byte[] Lit(Design design) => Relief.Build(design with { Matter = Matter.Porcelain }, 64, Stop).Render(Pose.Default);
    private static byte[] Red()
    {
        var pixels = new byte[32 * 32 * 4];
        for (int i = 0; i < pixels.Length; i += 4) { pixels[i + 2] = 230; pixels[i + 3] = 255; }
        return PngFile.Encode(pixels, 32, 32);
    }

    [Fact]
    public void CoverArtReachesTheFrontPanel()
    {
        var pixels = Lit(Sample with { Shape = Shape.Classic, Image = Red(), CoverArt = true });
        int middle = (42 * 64 + 32) * 4;
        Assert.True(pixels[middle + 2] > 150 && pixels[middle] < 90, $"{pixels[middle + 2]} {pixels[middle]}");
    }

    [Fact]
    public void CutoutOpensTheFrontPanel()
    {
        var hidden = Sample.Positions.ToArray();
        hidden[0] = hidden[0] with { Visible = false };
        var shown = Sample.Positions.ToArray();
        shown[0] = shown[0] with { Visible = true };
        Assert.NotEqual(Lit(Sample with { Positions = hidden }), Lit(Sample with { Effect = Embellish.Cutout, Positions = shown }));
    }

    [Fact]
    public void FaintLayersFadeInsteadOfDisappearing()
    {
        byte[] At(double opacity)
        {
            var places = Sample.Positions.ToArray();
            places[0] = new(Opacity: opacity);
            // The layers are painted over the lit folder, so it is the finished picture that has to be looked at.
            var data = new byte[128 * 128 * 4];
            Painter.Draw(Sample with { Matter = Matter.Porcelain, Positions = places, SymbolInk = "#101010" }, 128).CopyPixels(data, 128 * 4, 0);
            return data;
        }
        static double Sum(byte[] data) => data.Where((_, i) => i % 4 == 1).Sum(v => (double)v);
        double none = Sum(At(0)), faint = Sum(At(.4)), full = Sum(At(1));
        Assert.True(none > faint && faint > full, $"{none} {faint} {full}");
        Assert.InRange((none - faint) / (none - full), .2, .6);
    }

    [Fact]
    public void HostileShapesAreRefusedOrSimplified()
    {
        Assert.Throws<ArgumentException>(() => new Sheet(new byte[4], 1));
        Assert.Throws<ArgumentException>(() => new Sheet(new byte[64], 32));
        Assert.Throws<ArgumentException>(() => new Sheet([], 40_000));
        Assert.Throws<ArgumentException>(() => new Outline([new Vector2[Outline.MaxPoints + 1]]));
        Assert.Throws<ArgumentException>(() => new Outline([[new(0, 0), new(float.NaN, 1), new(1, 1)]]));
        Assert.Throws<ArgumentException>(() => new Stage([], 64));
        var path = new System.Text.StringBuilder("M0,0");
        for (int i = 0; path.Length < 7900; i++) path.Append(FormattableString.Invariant($"Q{i % 3 * 4000},{i * 7 % 8000} {i * 13 % 8000},{i * 29 % 8000}"));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Lit((Sample with { Shape = Shape.Custom, Outline = path + "Z" }).Validate());
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), clock.Elapsed.ToString());
    }

    [Fact]
    public void DistanceFieldMeasuresHolesAndEdges()
    {
        var ring = new Field(Outline.Parse("M50 50 H200 V200 H50 Z M100 100 H150 V150 H100 Z"), 305);
        Assert.InRange(ring.At(75, 125), 24.4f, 25.6f);
        Assert.InRange(ring.At(125, 125), -25.6f, -24.4f);
        Assert.InRange(ring.At(40, 125), -10.6f, -9.4f);
    }

    [Fact]
    public void DistanceFieldMatchesMeasuringEverySegment()
    {
        var random = new Random(8);
        foreach (float reach in new[] { 40f, 256f, 4000f })
        {
            var points = new Vector2[90];
            for (int i = 0; i < points.Length; i++) points[i] = new(random.NextSingle() * reach, random.NextSingle() * reach);
            const int n = 137;
            var field = new Field(new Outline([points]), n);
            float step = Field.Span / (n - 1);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(Field.Min + x * step, Field.Min + y * step);
                    float best = float.MaxValue;
                    bool inside = false;
                    for (int k = 0; k < points.Length; k++)
                    {
                        Vector2 a = points[k], d = points[(k + 1) % points.Length] - a, ap = p - a;
                        float l = d.Length(), t = Math.Clamp(Vector2.Dot(ap, d) * (1 / (l * l)), 0, 1), cross = d.X * ap.Y - d.Y * ap.X;
                        best = MathF.Min(best, (ap - t * d).LengthSquared());
                        if (ap.Y >= 0 ? ap.Y < d.Y && cross > 0 : ap.Y >= d.Y && cross < 0) inside = !inside;
                    }
                    Assert.Equal(inside ? MathF.Sqrt(best) : -MathF.Sqrt(best), field.Distance[y * n + x]);
                }
        }
    }

    [Fact]
    public void AnUnwantedStageIsNotFinished()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        Assert.Throws<OperationCanceledException>(() => Relief.Build(Sample with { Matter = Matter.Wax }, 512, source.Token));
    }
}
