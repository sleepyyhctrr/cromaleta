using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

// parity-wpf dump <file> | parity-skia dump <file> | parity-skia compare <wpf> <skia> [sheet folder]
internal static class Program
{
    static readonly int[] Sizes = [16, 24, 32, 48, 128, 256];

    static IEnumerable<(string Name, Design Design)> Cases()
    {
        foreach (var d in Catalog.All) yield return ("catalog/" + d.English, d);
        var plain = new Design();
        foreach (var shape in Enum.GetValues<Shape>())
            if (shape != Shape.Custom) yield return ("shape/" + shape, plain with { Shape = shape });
        foreach (var t in Enum.GetValues<Texture>()) yield return ("texture/" + t, plain with { Texture = t });
        foreach (var f in Enum.GetValues<Finish>()) yield return ("finish/" + f, plain with { Finish = f });
        foreach (var f in Enum.GetValues<Fill>())
            for (int angle = 0; angle < 360; angle += 45) yield return ($"fill/{f}-{angle}", plain with { Fill = f, Angle = angle });
        foreach (var e in Enum.GetValues<Embellish>()) yield return ("effect/" + e, plain with { Effect = e });
        foreach (var g in Enum.GetValues<GlyphStyle>()) yield return ("glyph/" + g, plain with { GlyphStyle = g });
        foreach (var mode in Enum.GetValues<ToolMode>())
            foreach (var stamp in Enum.GetValues<StampShape>())
                yield return ($"stamp/{mode}-{stamp}", plain with { Stamps = [new(false, mode, stamp, 90, 150, 60, 20), new(true, mode, stamp, 180, 60, 40)] });
        yield return ("face/round", plain with { Front = new(4, [10, 20, 30, 36]), Rear = new(-4, [5, 15, 25, 35], true) });
        yield return ("label/Fotos", plain with { Label = "Fotos" });
        yield return ("label/Largo", plain with { Label = "Año 2026 ñÑ" });
        foreach (var symbol in Catalog.Glyphs.Keys.Where((_, i) => i % 6 == 0)) yield return ("symbol/" + symbol, plain with { Symbol = symbol });
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["dump", var file])
        {
            using var w = new BinaryWriter(File.Create(file));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            foreach (var (name, design) in Cases())
                foreach (int size in Sizes)
                {
                    var pixels = new byte[size * size * 4];
                    Painter.Draw(design, size).CopyPixels(pixels, size * 4, 0);
                    w.Write(name); w.Write(size); w.Write(pixels); n++;
                }
            Console.WriteLine($"{n} renders {clock.ElapsedMilliseconds} ms");
            return 0;
        }
        if (args is not ["compare", var a, var b, .. var rest]) return 1;
        using var x = new BinaryReader(File.OpenRead(a));
        using var y = new BinaryReader(File.OpenRead(b));
        var results = new List<(string Name, int Size, double Mean, int Max, double Bad, byte[] A, byte[] B)>();
        while (x.BaseStream.Position < x.BaseStream.Length)
        {
            string name = x.ReadString(); int size = x.ReadInt32();
            if (y.ReadString() != name || y.ReadInt32() != size) throw new InvalidDataException(name);
            var p = x.ReadBytes(size * size * 4); var q = y.ReadBytes(size * size * 4);
            long sum = 0; int max = 0, bad = 0;
            for (int i = 0; i < p.Length; i += 4)
            {
                int worst = 0;
                for (int c = 0; c < 4; c++) { int d = Math.Abs(p[i + c] - q[i + c]); sum += d; worst = Math.Max(worst, d); }
                max = Math.Max(max, worst); if (worst > 24) bad++;
            }
            results.Add((name, size, sum / (double)p.Length, max, 100.0 * bad / (size * size), p, q));
        }
        foreach (var g in results.GroupBy(r => r.Size))
            Console.WriteLine($"{g.Key,4}px  n={g.Count()}  mean diff {g.Average(r => r.Mean):0.000}/255  pixels>24 {g.Average(r => r.Bad):0.000}%  worst case {g.Max(r => r.Bad):0.00}%");
        foreach (var g in results.Where(r => r.Size == 256).GroupBy(r => r.Name.Split('/')[0]))
            Console.WriteLine($"  {g.Key,-9} mean {g.Average(r => r.Mean):0.000}  >24 {g.Average(r => r.Bad):0.000}%");
        var ranked = results.Where(r => r.Size >= 128).OrderByDescending(r => r.Bad).Take(14).Concat(results.Where(r => r.Size < 48).OrderByDescending(r => r.Bad).Take(8)).ToArray();
        foreach (var r in ranked) Console.WriteLine($"  {r.Name,-34} {r.Size,3}  mean {r.Mean:0.00}  max {r.Max}  >24 {r.Bad:0.00}%");
        if (rest is [var folder])
        {
            // Reference, candidate and amplified difference, side by side.
            foreach (var (r, index) in ranked.Take(12).Select((r, i) => (r, i)))
            {
                int s = r.Size; var sheet = new byte[s * 3 * s * 4];
                for (int row = 0; row < s; row++)
                    for (int col = 0; col < s; col++)
                        for (int c = 0; c < 4; c++)
                        {
                            int from = (row * s + col) * 4 + c, to = row * s * 12 + c;
                            sheet[to + col * 4] = r.A[from]; sheet[to + (s + col) * 4] = r.B[from];
                            sheet[to + (2 * s + col) * 4] = c == 3 ? (byte)255 : (byte)Math.Min(255, 4 * Math.Abs(r.A[from] - r.B[from]));
                        }
                File.WriteAllBytes(Path.Combine(folder, $"{index:00}.png"), Painter.Png(BitmapSource.Create(s * 3, s, 96, 96, PixelFormats.Pbgra32, null, sheet, s * 12)));
            }
        }
        return 0;
    }
}
