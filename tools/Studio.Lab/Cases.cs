using System.IO;
using Studio.Art;
using Studio.Lumen;

/// <summary>Layers that a review found missing: cover art, cutouts and faint marks.</summary>
internal static class Cases
{
    internal static void Run(string output)
    {
        var a = Catalog.All[0];
        var photo = Painter.Png(Painter.Draw(Catalog.All[5], 256));
        Design With(double opacity) => a with { Positions = [new(Opacity: opacity), new(), new(), new()], SymbolInk = "#101010", Shape = Shape.Classic };
        Design[] list = [With(1), With(.4), With(1) with { Effect = Embellish.Cutout }, a with { Shape = Shape.Classic, CoverArt = true, Image = Flat() },
            a with { Shape = Shape.Classic, CoverArt = true, Image = photo }, With(1) with { Stickers = [new("heart", "#D0304A", new(50, -20, .8, 0, .5))] }];
        for (int i = 0; i < list.Length; i++)
        {
            File.WriteAllBytes(Path.Combine(output, $"{i:D2}-old-256.png"), Painter.Png(Painter.Draw(list[i], 256)));
            File.WriteAllBytes(Path.Combine(output, $"{i:D2}-new-256.png"), Painter.Png(Painter.Draw(list[i] with { Matter = Matter.Porcelain }, 256)));
            foreach (int s in new[] { 16, 24, 32, 48 }) foreach (var v in new[] { "old", "new" })
                File.WriteAllBytes(Path.Combine(output, $"{i:D2}-{v}-{s}.png"), Painter.Png(Painter.Draw(v == "old" ? list[i] : list[i] with { Matter = Matter.Porcelain }, s)));
        }
    }
    private static byte[] Flat()
    {
        var pixels = new byte[32 * 32 * 4];
        for (int i = 0; i < pixels.Length; i += 4) { pixels[i + 2] = 230; pixels[i + 3] = 255; }
        return PngFile.Encode(pixels, 32, 32);
    }
}
