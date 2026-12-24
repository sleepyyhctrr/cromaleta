using System.Diagnostics;
using System.IO;
using Studio.Art;
using Studio.Lumen;

/// <summary>Real library designs, drawn as in 1.x and again in a chosen matter.</summary>
internal static class Designs
{
    private static readonly (string English, Matter Matter)[] Pairs =
    [
        ("Projects", Matter.Leather), ("Photos", Matter.Porcelain), ("Music", Matter.Satin), ("Aurora", Matter.Glass),
        ("Code", Matter.Steel), ("Garden", Matter.Wax), ("Boarding Pass", Matter.Glass), ("Calculator", Matter.Wood),
        ("Invoices", Matter.Porcelain), ("Volcanic Magma", Matter.Magma), ("Brushed Titanium", Matter.Steel), ("Pumpkin", Matter.Wax)
    ];
    internal static void Run(string output)
    {
        int n = 0;
        foreach (var (english, matter) in Pairs)
        {
            var design = Catalog.All.FirstOrDefault(d => d.English == english) ?? Catalog.All[n * 5];
            var made = (design with { Matter = matter }).Validate();
            var clock = Stopwatch.StartNew();
            var stage = Relief.Build(made, 256);
            double build = clock.Elapsed.TotalMilliseconds;
            clock.Restart(); stage.Render(Pose.Default); double light = clock.Elapsed.TotalMilliseconds;
            clock.Restart(); int ico = Painter.Ico(made).Length; double all = clock.Elapsed.TotalMilliseconds;
            Console.WriteLine(FormattableString.Invariant($"{n:D2} {design.English,-18} {matter,-10} build {build,6:F1}  light {light,6:F1}  ICO 13 sizes {all,7:F1} ms  {ico / 1024} KiB"));
            foreach (int size in new[] { 16, 24, 32, 48, 256 })
            {
                File.WriteAllBytes(Path.Combine(output, $"{n:D2}-old-{size}.png"), Painter.Png(Painter.Draw(design, size)));
                File.WriteAllBytes(Path.Combine(output, $"{n:D2}-new-{size}.png"), Painter.Png(Painter.Draw(made, size)));
            }
            n++;
        }
    }
}
