using System.Globalization;
using System.Text;
using Studio.Lumen;

namespace Studio.Art;

public readonly record struct PhraseSpan(int Start, int Length);

/// <summary>One understood stretch of the phrase. Value is a language-free key:
/// enum names, "#RRGGBB", catalog symbol keys, mood names, invariant numbers.</summary>
public sealed record PhraseItem(PhraseSpan Span, PhrasePart Part, string Value);

/// <summary>What a phrase understood, what it did not, and the design it produced.
/// The list of understood items is the truth: remove or replace one and everything recalculates.</summary>
public sealed class PhraseReading(string text, Design from, IReadOnlyList<PhraseItem> understood, IReadOnlyList<PhraseSpan> unknown, Design design)
{
    public string Text { get; } = text;
    public Design From { get; } = from;
    public IReadOnlyList<PhraseItem> Understood { get; } = understood;
    public IReadOnlyList<PhraseSpan> Unknown { get; } = unknown;
    public Design Design { get; } = design;

    public PhraseReading Remove(PhraseItem item)
    {
        var rest = Understood.Where(i => i != item).ToList();
        return new PhraseReading(Text, From, rest, Unknown, Phrase.Apply(From, rest));
    }

    public PhraseReading Replace(PhraseItem item, string value)
    {
        if (!Phrase.ValidValue(item.Part, value)) return this;
        var next = new List<PhraseItem>();
        foreach (var i in Understood) next.Add(i == item ? i with { Value = value } : i);
        return new PhraseReading(Text, From, next, Unknown, Phrase.Apply(From, next));
    }
}

public static class Phrase
{
    public const int MaxLength = 200;

    public static PhraseReading Read(string text, Design from)
    {
        text ??= "";
        if (text.Length > MaxLength) text = text[..MaxLength];
        from = Safe(from) ?? new Design();
        var (understood, unknown) = Parse(text);
        return new PhraseReading(text, from, understood, unknown, Apply(from, understood));
    }

    public static IReadOnlyList<PhraseWord> Vocabulary => PhraseWords.All;

    /// <summary>Folds the understood items over a design. Never throws: a broken item is skipped,
    /// and a broken result falls back to the starting design.</summary>
    public static Design Apply(Design from, IReadOnlyList<PhraseItem> items)
    {
        var design = Safe(from) ?? new Design();
        double intensity = 1; bool negated = false;
        foreach (var item in items)
        {
            if (item.Part == PhrasePart.Intensity)
            {
                if (TryNumber(item.Value, out var f) && f > 0) intensity = f;
                continue;
            }
            if (item.Part == PhrasePart.Negation) { negated = true; continue; }
            var next = Item(design, item, intensity, negated);
            if (next != null) design = next;
            intensity = 1; negated = false;
        }
        try { return design.Validate(); }
        catch { return from; }
    }

    /// <summary>Whether a replacement value fits a part; the UI can ask before offering it.</summary>
    public static bool ValidValue(PhrasePart part, string value) => part switch
    {
        PhrasePart.Color => ValidHex(value),
        PhrasePart.Symbol => value is { Length: > 0 } && Catalog.Glyphs.ContainsKey(value),
        PhrasePart.Matter => Enum.TryParse<Matter>(value, out var m) && Enum.IsDefined(m),
        PhrasePart.Shape => Enum.TryParse<Shape>(value, out var s) && Enum.IsDefined(s),
        PhrasePart.Finish => Enum.TryParse<Finish>(value, out var f) && Enum.IsDefined(f),
        PhrasePart.Fill => Enum.TryParse<Fill>(value, out var f) && Enum.IsDefined(f),
        PhrasePart.Mood => PhraseWords.Moods.Contains(value),
        PhrasePart.Light => TryNumber(value, out var l) && l is >= 0 and <= 1,
        PhrasePart.Lamp => value?.Split(',') is [var x, var y] && TryNumber(x, out var lx) && TryNumber(y, out var ly)
            && Math.Abs(lx) <= 1 && Math.Abs(ly) <= 1,
        PhrasePart.Label => value is { Length: <= 10 },
        PhrasePart.Intensity => TryNumber(value, out var v) && v > 0,
        PhrasePart.Negation or PhrasePart.Connector => true,
        _ => false,
    };

    private static Design Item(Design d, PhraseItem item, double f, bool negated)
    {
        switch (item.Part)
        {
            case PhrasePart.Matter:
                if (negated || !Enum.TryParse<Matter>(item.Value, out var matter) || !Enum.IsDefined(matter)) return d;
                return d with { Matter = matter, Ink = InkFor(d.Color, matter) };
            case PhrasePart.Color:
            {
                if (!ValidHex(item.Value)) return d;
                var s = Oklch.Of(ColorsEx.Parse(item.Value));
                s = negated ? s with { C = 0 } : s with { C = Math.Clamp(s.C * f, 0, .37) };
                string body = Oklch.Hex(s.L, s.C, s.H);
                return d with
                {
                    Color = body, End = Oklch.Hex(Math.Max(.04, s.L * .68), s.C, s.H), Middle = null,
                    Ink = InkFor(body, d.Matter), SymbolInk = InkCompatible(d.SymbolInk, body)
                };
            }
            case PhrasePart.Mood:
            {
                if (negated) return d; // a negated mood keeps the design; the negation is still reported as understood
                var delta = Mood(item.Value);
                string Move(string hex) => Oklch.Hex(
                    Math.Clamp(Oklch.Of(ColorsEx.Parse(hex)).L + delta.DL * f, .04, .97),
                    Math.Min(.37, Oklch.Of(ColorsEx.Parse(hex)).C * (1 + (delta.MulC - 1) * f)),
                    delta.Pull > 0 ? Hue(Oklch.Of(ColorsEx.Parse(hex)).H, delta.Hue, Math.Clamp(delta.Pull * f, 0, 1)) : Oklch.Of(ColorsEx.Parse(hex)).H);
                string body = Move(d.Color);
                return d with
                {
                    Color = body, End = Move(d.End), Middle = d.Middle == null ? null : Move(d.Middle),
                    Light = Math.Clamp(d.Light + delta.DLight * f, 0, 1), Shadow = Math.Clamp(d.Shadow + delta.DShadow * f, 0, 1),
                    Ink = InkFor(body, d.Matter), SymbolInk = InkCompatible(d.SymbolInk, body)
                };
            }
            case PhrasePart.Shape:
                if (negated || !Enum.TryParse<Shape>(item.Value, out var shape) || !Enum.IsDefined(shape)) return d;
                return d with { Shape = shape };
            case PhrasePart.Symbol:
            {
                if (d.Positions is not { Length: 4 }) return d;
                var positions = d.Positions.ToArray();
                if (item.Value is { Length: > 0 } && Catalog.Glyphs.ContainsKey(item.Value)) d = d with { Symbol = item.Value };
                // The first one goes in the middle, with room around it.
                positions[0] = negated ? positions[0] with { Visible = false } : positions[0].Visible ? positions[0] : new(Scale: .82);
                return StickerStack.Stuck(d with { Positions = positions });
            }
            case PhrasePart.Light:
            {
                if (!TryNumber(item.Value, out var target)) return d;
                double wanted = negated ? .25 : target;
                return d with { Light = Math.Clamp(d.Light + (wanted - d.Light) * f, 0, 1) };
            }
            case PhrasePart.Lamp:
                if (negated) return d with { Lamp = Lamp.Usual };
                if (item.Value.Split(',') is not [var xs, var ys] || !TryNumber(xs, out var x) || !TryNumber(ys, out var y)
                    || Math.Abs(x) > 1 || Math.Abs(y) > 1) return d;
                return d with { Lamp = new Lamp(x, y) };
            case PhrasePart.Label:
                return d with { Label = negated || item.Value == null ? "" : Short(item.Value) };
            case PhrasePart.Finish:
                if (negated || !Enum.TryParse<Finish>(item.Value, out var finish) || !Enum.IsDefined(finish)) return d;
                return d with { Finish = finish };
            case PhrasePart.Fill:
                if (negated || !Enum.TryParse<Fill>(item.Value, out var fill) || !Enum.IsDefined(fill)) return d;
                return d with { Fill = fill };
            default:
                return d;
        }
    }

    /// <summary>Moods are anchored moves in OKLCH, not random values: hue is pulled toward its anchor,
    /// lightness and chroma follow the feeling, light and shadow follow with it.</summary>
    private static (double DL, double MulC, double Pull, double Hue, double DLight, double DShadow) Mood(string mood) => mood switch
    {
        "sad" => (-.12, .60, .25, 264, -.08, .06),
        "happy" => (.07, 1.25, .15, 95, .06, -.04),
        "calm" => (0, .45, 0, 0, -.04, .02),
        "night" => (-.30, .55, .20, 264, -.22, .15),
        "vivid" => (0, 1.5, 0, 0, .05, 0),
        "warm" => (0, 1, .35, 55, .02, 0),
        "cold" => (0, 1, .35, 245, 0, .03),
        _ => (0, 1, 0, 0, 0, 0)
    };

    private static double Hue(double from, double to, double t)
    {
        double d = ((to - from + 540) % 360) - 180;
        return (from + d * t + 360) % 360;
    }

    private static string InkFor(string body, Matter? matter = null)
    {
        var bg = ColorsEx.Parse(body);
        if (matter == Matter.Magma && Oklch.Contrast(System.Windows.Media.Colors.White, bg) >= 3) return "#FFFFFF";
        return Oklch.Contrast(bg, System.Windows.Media.Colors.White) >=
            Oklch.Contrast(bg, ColorsEx.Parse("#141414")) ? "#FFFFFF" : "#141414";
    }

    private static string? InkCompatible(string? symbolInk, string body) =>
        symbolInk == null || Oklch.Contrast(ColorsEx.Parse(symbolInk), ColorsEx.Parse(body)) >= 3 ? symbolInk : null;

    // Never half of a character, nor some of the people of a family: what is seen as one goes whole or does not go.
    private static string Short(string label)
    {
        if (label.Length <= 10) return label;
        int end = 0;
        while (end < label.Length && end + StringInfo.GetNextTextElementLength(label, end) is <= 10 and var next) end = next;
        // The first one alone does not fit: as much of it as there is room for.
        return end > 0 ? label[..end] : label[..(char.IsHighSurrogate(label[9]) ? 9 : 10)].TrimEnd('\u200D');
    }

    private static bool ValidHex(string value)
    {
        try { ColorsEx.Parse(value); return true; }
        catch { return false; }
    }

    private static bool TryNumber(string value, out double number) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    private static Design? Safe(Design? d)
    {
        try { return (d ?? new Design()).Validate(); }
        catch { return null; }
    }

    // --- Parsing ---

    private static (List<PhraseItem> Items, List<PhraseSpan> Unknown) Parse(string text)
    {
        var items = new List<PhraseItem>();
        var unknown = new List<PhraseSpan>();
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            char? closer = Quote(c);
            if (closer != null)
            {
                int end = text.IndexOf(closer.Value, i + 1);
                if (end > i)
                {
                    string label = text[(i + 1)..end].Trim();
                    if (label.Length > 0) items.Add(new(new(i, end - i + 1), PhrasePart.Label, label));
                    i = end + 1;
                }
                else i++;
                continue;
            }
            if (Cjk(c))
            {
                int max = Math.Min(i + PhraseWords.Longest, text.Length);
                bool matched = false;
                for (int end = max; end > i; end--)
                {
                    if (text[i..end].Any(ch => !Cjk(ch))) continue;
                    if (PhraseWords.TryGet(text[i..end], out var word))
                    {
                        Add(items, i, end, word);
                        i = end; matched = true; break;
                    }
                }
                if (!matched)
                {
                    unknown.Add(new(i, 1));
                    i++;
                }
                continue;
            }
            if (!char.IsLetterOrDigit(c)) { i++; continue; }
            int start = i;
            while (i < text.Length && InWord(text[i])) i++;
            var tokens = new List<(int Start, int End)> { (start, i) };
            while (tokens.Count < 3)
            {
                int p = tokens[^1].End, q = p;
                // «Semi-matte» is written with a hyphen, and it is the same as with a space.
                if (q < text.Length && text[q] == '-') q++; else while (q < text.Length && text[q] == ' ') q++;
                if (q >= text.Length || !char.IsLetterOrDigit(text[q]) || Cjk(text[q]) || Quote(text[q]) != null) break;
                int r = q;
                while (r < text.Length && InWord(text[r])) r++;
                tokens.Add((q, r));
            }
            bool matchedLatin = false;
            for (int n = tokens.Count; n >= 1 && !matchedLatin; n--)
            {
                string key = string.Join(" ", tokens.Take(n).Select(t => PhraseWords.Fold(text[t.Start..t.End])));
                // Missing accents, plurals and gender: "azules" and "azul" are the same word.
                foreach (var candidate in Keys(key))
                {
                    if (PhraseWords.TryGet(candidate, out var word))
                    {
                        Add(items, tokens[0].Start, tokens[n - 1].End, word);
                        i = tokens[n - 1].End; matchedLatin = true; break;
                    }
                }
            }
            if (!matchedLatin) { unknown.Add(new(start, i - start)); }
        }
        // Unmatched CJK has no spaces: report each run once, not character by character.
        var merged = new List<PhraseSpan>();
        foreach (var span in unknown.OrderBy(s => s.Start))
        {
            if (merged.Count > 0 && span.Start == merged[^1].Start + merged[^1].Length)
                merged[^1] = new(merged[^1].Start, merged[^1].Length + span.Length);
            else merged.Add(span);
        }
        return (items, merged);
    }

    private static void Add(List<PhraseItem> items, int start, int end, PhraseWord word)
    {
        if (word.Part == PhrasePart.Connector) return;
        items.Add(new(new(start, end - start), word.Part, word.Value));
    }

    private static IEnumerable<string> Keys(string key)
    {
        yield return key;
        if (key.EndsWith('s')) yield return key[..^1];
        if (key.EndsWith("es")) yield return key[..^2];
    }

    private static char? Quote(char c) => c switch { '"' => '"', '“' => '”', '«' => '»', _ => null };

    // An accent may come apart from its letter, as in what is pasted from other systems.
    private static bool InWord(char c) => char.IsLetterOrDigit(c) ? !Cjk(c) : CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark;

    private static bool Cjk(char c) => c is >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF';
}
