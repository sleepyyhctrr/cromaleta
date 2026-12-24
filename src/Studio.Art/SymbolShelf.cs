using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;

namespace Studio.Art;

/// <summary>Thousands of symbols besides those of the catalogue. They are read the first time that one is wanted, and not when the program starts.
/// Their names are found word by word in the three languages. tools/symbols/build.py makes the file.</summary>
public static class SymbolShelf
{
    private sealed record Item(string Line, string Solid);
    private static readonly Lazy<Dictionary<string, Item>> Items = new(Read);
    private static readonly Lazy<Dictionary<string, (string[] Es, string[] Zh)>> Words = new(ReadWords);
    private static readonly Dictionary<string, (Geometry Line, Geometry? Solid)> Drawn = [];
    private static readonly Lazy<(string Key, string Text)[]> Index = new(() =>
        [.. Catalog.Names.Select(n => (n.Key, Plain($"{n.Key} {n.Value.Es} {n.Value.En}"))),
            .. Items.Value.Keys.Select(k => (k, Plain(string.Join(' ', Parts(k).Select(w => Words.Value.TryGetValue(w, out var t) ? $"{w} {string.Join(' ', t.Es)} {string.Join(' ', t.Zh)}" : w)))))]);

    public static bool Has(string key) => key.StartsWith("tabler-", StringComparison.Ordinal) && Items.Value.ContainsKey(key);

    /// <summary>All of them, or those with all these words, in any of the three languages. What makes the best stickers comes first.</summary>
    /// <param name="also">Other names of the ones of the catalogue, as they are read in the language of the program.</param>
    public static string[] Find(string text, Func<string, string>? also = null)
    {
        var wanted = Plain(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<(string Key, string Text)> all = also == null || wanted.Length == 0 ? Index.Value : Index.Value.Select(i => Catalog.Names.ContainsKey(i.Key) ? (i.Key, i.Text + " " + Plain(also(i.Key))) : i);
        return [.. all.Where(i => wanted.All(w => i.Text.Contains(w, StringComparison.Ordinal)))
            // Those that begin with the word are what was meant more often than those that have it inside another.
            .OrderBy(i => wanted.Length == 0 || wanted.All(w => i.Text.StartsWith(w, StringComparison.Ordinal) || i.Text.Contains(" " + w, StringComparison.Ordinal)) ? 0 : 1).Select(i => i.Key)];
    }

    internal static string Title(string key, int language)
    {
        var words = Parts(key).Select(w => !Words.Value.TryGetValue(w, out var t) || language == 1 ? w : language == 0 ? t.Es.FirstOrDefault() ?? "" : t.Zh.FirstOrDefault() ?? "").Where(w => w.Length > 0);
        string title = string.Join(language == 2 ? "" : " ", words);
        return title.Length == 0 ? key : char.ToUpper(title[0], CultureInfo.InvariantCulture) + title[1..];
    }

    internal static (Geometry Line, Geometry? Solid) Shape(string key)
    {
        lock (Drawn)
        {
            if (Drawn.TryGetValue(key, out var made)) return made;
            var item = Items.Value[key];
            static Geometry Parse(string path) { var shape = Geometry.Parse(path); shape.Freeze(); return shape; }
            return Drawn[key] = (Parse(item.Line), item.Solid.Length > 0 ? Parse("F1 " + item.Solid) : null);
        }
    }

    private static string[] Parts(string key) => key["tabler-".Length..].Split('-');

    private static Dictionary<string, Item> Read()
    {
        using var file = typeof(SymbolShelf).Assembly.GetManifestResourceStream("Symbols.z")!;
        using var text = new StreamReader(new ZLibStream(file, CompressionMode.Decompress));
        var items = new Dictionary<string, Item>(4096, StringComparer.Ordinal);
        while (text.ReadLine() is { } line) { var fields = line.Split('|'); items.Add("tabler-" + fields[0], new(fields[1], fields[2])); }
        return items;
    }

    private static Dictionary<string, (string[], string[])> ReadWords()
    {
        using var text = new StreamReader(typeof(SymbolShelf).Assembly.GetManifestResourceStream("SymbolWords.txt")!);
        var words = new Dictionary<string, (string[], string[])>(2048, StringComparer.Ordinal);
        while (text.ReadLine() is { } line) { var fields = line.Split('|'); words.Add(fields[0], (fields[1].Split(' ', StringSplitOptions.RemoveEmptyEntries), fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries))); }
        return words;
    }

    /// <summary>Without capitals or accents, as people write when they look for something.</summary>
    public static string Plain(string text)
    {
        // Half of a character, as a text that was cut may bring, cannot be normalized.
        if (text.AsSpan().ContainsAnyInRange('\uD800', '\uDFFF') || text.Contains('\uFFFE')) text = string.Concat(text.EnumerateRunes()).Replace('\uFFFE', ' ');
        var plain = new StringBuilder(text.Length);
        foreach (char c in text.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) plain.Append(c == '-' ? ' ' : char.ToLowerInvariant(c));
        return plain.ToString();
    }
}
