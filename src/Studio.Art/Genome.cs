using Studio.Lumen;

namespace Studio.Art;

/// <summary>Deterministic breeding. Same parents and seed, same children, on any machine and any language:
/// the only randomness is SplitMix64 over the seed, the only formatting is the invariant culture.</summary>
public static class Breeding
{
    public static Design Cross(Design a, Design b, ulong seed)
    {
        var dice = new Dice(seed);
        var body = Blend(ShadeOf(a.Color), ShadeOf(b.Color), dice, .03, .15, 6);
        var end = Blend(ShadeOf(a.End), ShadeOf(b.End), dice, .02, .12, 4);
        string ink = dice.Unit() < .5 ? a.Ink : b.Ink;
        string markInk = dice.Unit() < .5 ? (a.SymbolInk ?? "") : (b.SymbolInk ?? "");
        var matter = dice.Unit() < .5 ? a.Matter : b.Matter;
        if (matter == Matter.Magma && body.L > .62) body = body with { L = .62 };
        string hex = Oklch.Hex(body.L, body.C, body.H);
        return Keep(a with
        {
            Matter = matter,
            Color = hex, End = Oklch.Hex(end.L, end.C, end.H), Middle = dice.Unit() < .5 ? a.Middle : b.Middle,
            Ink = Legible(ink, hex, matter), SymbolInk = markInk == "" ? null : Legible(markInk, hex, matter),
            Shape = dice.Unit() < .5 ? a.Shape : b.Shape, Symbol = dice.Unit() < .5 ? a.Symbol : b.Symbol,
            Finish = dice.Unit() < .5 ? a.Finish : b.Finish, Fill = dice.Unit() < .5 ? a.Fill : b.Fill,
            Texture = dice.Unit() < .5 ? a.Texture : b.Texture, Effect = dice.Unit() < .5 ? a.Effect : b.Effect,
            GlyphStyle = dice.Unit() < .5 ? a.GlyphStyle : b.GlyphStyle,
            Light = dice.Unit() < .5 ? a.Light : (dice.Unit() < .5 ? b.Light : (a.Light + b.Light) / 2),
            Shadow = dice.Unit() < .5 ? a.Shadow : (dice.Unit() < .5 ? b.Shadow : (a.Shadow + b.Shadow) / 2),
            Angle = Math.Clamp(Hue(a.Angle, b.Angle, dice.Unit()) + dice.Norm() * 6, -360, 360),
            Edge = Math.Clamp((a.Edge + b.Edge) / 2 + dice.Norm() * .8, 0, 12),
            Stop = Math.Clamp((a.Stop + b.Stop) / 2 + dice.Norm() * .06, 0, 1),
            Lamp = dice.Unit() < .5 ? a.Lamp : b.Lamp,
            Paper = dice.Unit() < .5 ? a.Paper : b.Paper,
        }, a);
    }

    public static Design Mutate(Design a, ulong seed, double strength = .5)
    {
        double s = Math.Clamp(strength, 0, 1);
        if (s == 0) return a;
        var dice = new Dice(seed);
        var body = Nudge(ShadeOf(a.Color), dice, s);
        var end = Nudge(ShadeOf(a.End), dice, s * .6);
        var matter = dice.Unit() < .15 * s ? (dice.Unit() < .1 ? null : AllMatters[dice.Pick(AllMatters.Length)]) : a.Matter;
        if (matter == Matter.Magma && body.L > .62) body = body with { L = .62 };
        string hex = Oklch.Hex(body.L, body.C, body.H);
        return Keep(a with
        {
            Matter = matter,
            Color = hex, End = Oklch.Hex(end.L, end.C, end.H),
            Ink = Legible(a.Ink, hex, matter),
            SymbolInk = a.SymbolInk == null ? null : Legible(a.SymbolInk, hex, matter),
            Shape = dice.Unit() < .15 * s ? Shapes[dice.Pick(Shapes.Length)] : a.Shape,
            Symbol = dice.Unit() < .12 * s ? Catalog.All[dice.Pick(Catalog.All.Count)].Symbol : a.Symbol,
            Finish = dice.Unit() < .1 * s ? Finishes[dice.Pick(Finishes.Length)] : a.Finish,
            Fill = dice.Unit() < .08 * s ? Fills[dice.Pick(Fills.Length)] : a.Fill,
            Texture = dice.Unit() < .12 * s ? Textures[dice.Pick(Textures.Length)] : a.Texture,
            Effect = dice.Unit() < .1 * s ? Effects[dice.Pick(Effects.Length)] : a.Effect,
            Light = Math.Clamp(a.Light + dice.Norm() * .08 * s, 0, 1),
            Shadow = Math.Clamp(a.Shadow + dice.Norm() * .08 * s, 0, 1),
            Angle = Math.Clamp(a.Angle + dice.Norm() * 20 * s, -360, 360),
            Edge = Math.Clamp(a.Edge + dice.Norm() * 1.2 * s, 0, 12),
            Stop = Math.Clamp(a.Stop + dice.Norm() * .1 * s, 0, 1),
        }, a);
    }

    /// <summary>A population of siblings: crossed, then thinned so no two children sit close in OKLab.</summary>
    public static Design[] Populate(Design[] parents, int count, ulong seed) => Breed(parents, count, seed, null);

    /// <summary>Guided evolution: each generation leans toward what history says you like, never enough to make
    /// every child the same — the pull is capped and each child keeps half of its own drift.</summary>
    public static Design[] Evolve(Design[] parents, IReadOnlyList<Design> history, int count, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (history.Count == 0) return Populate(parents, count, seed);
        double l = history.Average(h => ShadeOf(h.Color).L), c = history.Average(h => ShadeOf(h.Color).C);
        double cos = history.Average(h => Math.Cos(ShadeOf(h.Color).H * Math.PI / 180));
        double sin = history.Average(h => Math.Sin(ShadeOf(h.Color).H * Math.PI / 180));
        var pull = new Attractor(l, c, (Math.Atan2(sin, cos) * 180 / Math.PI + 360) % 360,
            history.Average(h => h.Light), history.Average(h => h.Shadow),
            Math.Clamp(.15 + .05 * history.Count, .15, .6));
        return Breed(parents, count, seed, pull);
    }

    private sealed record Attractor(double L, double C, double H, double Light, double Shadow, double Weight);

    private static Design[] Breed(Design[] parents, int count, ulong seed, Attractor? pull)
    {
        ArgumentNullException.ThrowIfNull(parents);
        if (parents.Length == 0 || parents.Any(p => p == null)) throw new ArgumentException(null, nameof(parents));
        count = Math.Clamp(count, 1, 256);
        var dice = new Dice(seed);
        var children = new List<Design>(count);
        for (int attempt = 1; children.Count < count && attempt <= count * 40; attempt++)
        {
            ulong sub = seed ^ (0x9E3779B97F4A7C15UL * (ulong)attempt) ^ dice.Next();
            Design child = parents.Length == 1
                ? Mutate(parents[0], sub, .3 + .5 * (attempt % 16) / 15d)
                : Cross(parents[dice.Pick(parents.Length)], parents[dice.Pick(parents.Length)], sub);
            if (pull != null)
            {
                var shade = ShadeOf(child.Color);
                var endShade = ShadeOf(child.End);
                double w = pull.Weight * (.5 + .5 * dice.Unit());
                double targetL = shade.L + (pull.L - shade.L) * w;
                if (child.Matter == Matter.Magma) targetL = Math.Min(targetL, .62);
                string hex = Oklch.Hex(targetL, shade.C + (pull.C - shade.C) * w, Hue(shade.H, pull.H, w));
                child = child with
                {
                    Color = hex,
                    End = Oklch.Hex(Math.Clamp(endShade.L + (Math.Max(.04, pull.L * .72) - endShade.L) * w, .04, .97),
                        Math.Clamp(endShade.C + (pull.C - endShade.C) * w, 0, .37), Hue(endShade.H, pull.H, w)),
                    Ink = Legible(child.Ink, hex, child.Matter),
                    SymbolInk = child.SymbolInk == null ? null : Legible(child.SymbolInk, hex, child.Matter),
                    Light = Math.Clamp(child.Light + (pull.Light - child.Light) * w, 0, 1),
                    Shadow = Math.Clamp(child.Shadow + (pull.Shadow - child.Shadow) * w, 0, 1),
                };
            }
            // Siblings must stay distinguishable: reject near-duplicates in OKLab.
            if (children.Any(s => Oklch.Delta(ColorsEx.Parse(s.Color), ColorsEx.Parse(child.Color)) < .05)) continue;
            children.Add(child);
        }
        while (children.Count < count) children.Add(Mutate(parents[0], seed ^ (ulong)children.Count * 0x2545F4914F6CDD1DUL, .8));
        return [.. children];
    }

    private static Oklch.Shade Nudge(Oklch.Shade s, Dice dice, double amount) => new(
        Math.Clamp(s.L + dice.Norm() * .10 * amount, .05, .97),
        Math.Clamp(s.C * (1 + dice.Signed() * .7 * amount), 0, .37),
        (s.H + dice.Norm() * 20 * amount + 720) % 360);

    private static Oklch.Shade Blend(Oklch.Shade a, Oklch.Shade b, Dice dice, double dl, double dc, double dh) => new(
        Math.Clamp(a.L + (b.L - a.L) * dice.Unit() + dice.Norm() * dl, .05, .97),
        Math.Clamp(a.C + (b.C - a.C) * dice.Unit() + dice.Norm() * dc, 0, .37),
        (Hue(a.H, b.H, dice.Unit()) + dice.Norm() * dh + 720) % 360);

    /// <summary>Keeps an ink when it stays legible over the new body; otherwise white or ink black, whichever reads.
    /// Magma renders dark volcanic rock beneath the glow, so white ink is preferred whenever contrast allows.</summary>
    private static string Legible(string ink, string body, Matter? matter = null)
    {
        var bg = ColorsEx.Parse(body);
        if (matter == Matter.Magma && Oklch.Contrast(System.Windows.Media.Colors.White, bg) >= 3) return "#FFFFFF";
        if (Oklch.Contrast(ColorsEx.Parse(ink), bg) >= 3) return ink;
        return Oklch.Contrast(System.Windows.Media.Colors.White, bg) >=
            Oklch.Contrast(ColorsEx.Parse("#141414"), bg) ? "#FFFFFF" : "#141414";
    }

    private static Oklch.Shade ShadeOf(string hex) => Oklch.Of(ColorsEx.Parse(hex));

    private static Design Keep(Design child, Design fallback)
    {
        try { return StickerStack.Stuck(child).Validate(); }
        catch { return fallback; }
    }

    private static double Hue(double from, double to, double t)
    {
        double d = ((to - from + 540) % 360) - 180;
        return from + d * t;
    }

    private static readonly Matter[] AllMatters = Enum.GetValues<Matter>();
    private static readonly Shape[] Shapes = Enum.GetValues<Shape>().Where(s => s is not Shape.Custom and not Shape.Native).ToArray();
    private static readonly Finish[] Finishes = Enum.GetValues<Finish>();
    private static readonly Fill[] Fills = Enum.GetValues<Fill>();
    private static readonly Texture[] Textures = Enum.GetValues<Texture>();
    private static readonly Embellish[] Effects = Enum.GetValues<Embellish>();
}

/// <summary>SplitMix64: fixed sequence for a fixed seed, no hidden state, no clock. A class, because whoever receives it has to move it on:
/// a copy would give the same numbers again to the next trait.</summary>
internal sealed class Dice
{
    private ulong state;
    public Dice(ulong seed) => state = seed;
    public ulong Next()
    {
        state += 0x9E3779B97F4A7C15UL;
        ulong z = state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    public double Unit() => (Next() >> 11) * (1.0 / (1UL << 53));
    public double Signed() => Unit() * 2 - 1;
    public double Norm() => Unit() + Unit() + Unit() - 1.5;
    public int Pick(int n) => (int)(Next() % (ulong)n);
}
