using System.IO;
using Studio.Art;
using Studio.Lumen;

/// <summary>The same piece with the lamp in four places. If the difference is not obvious, the lamp is a decoration.</summary>
internal static class Lamps
{
    internal static void Run(string output)
    {
        (string English, Matter Matter, string Top, string Bottom)[] pieces =
        [
            ("Projects", Matter.Leather, "#A9592F", "#7E3B1E"), ("Aurora", Matter.Glass, "#7FE3D0", "#2FA7B8"),
            ("Brushed Titanium", Matter.Steel, "#C9CDD4", "#9BA3AF"), ("Photos", Matter.Porcelain, "#F3F1EC", "#DCD9D2")
        ];
        for (int i = 0; i < pieces.Length; i++)
        {
            var (english, matter, top, bottom) = pieces[i];
            var design = Catalog.All.First(d => d.English == english) with { Matter = matter, Color = top, End = bottom };
            Lamp?[] lamps = [null, new(.85, -.6), new(-.9, .3), new(.1, .9)];
            for (int k = 0; k < lamps.Length; k++)
                foreach (int size in new[] { 256, 32 })
                    File.WriteAllBytes(Path.Combine(output, $"{i}-{k}-{size}.png"), Painter.Png(Painter.Draw(design with { Lamp = lamps[k] }, size)));
        }
    }
}
