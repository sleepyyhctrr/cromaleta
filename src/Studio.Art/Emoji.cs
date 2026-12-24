using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>The emojis of this Windows, with their colours. WPF draws them in black: the layers of each one and their colours are read here
/// from the font (its tables COLR and CPAL).</summary>
public static class Emoji
{
    /// <summary>What an emoji is on the folder: a sticker with a picture. This symbol tells it from a photo.</summary>
    public const string Mark = "tabler-mood-happy";
    private sealed record Book(GlyphTypeface Face, Dictionary<int, (int First, int Count)> Glyphs, byte[] Layers, Color[] Colours);
    private static readonly Lazy<Book?> Font = new(Open);

    /// <summary>Some of the most used. Any other can be written or pasted.</summary>
    public static readonly string[] Common = Split(
        "😀😄😂🤣😊😍🥰😘😎🤓🤩🥳😇🙃😉😋😴🤔🤗🤫😱😭😡🤯🥶🤠👻💀👽🤖🎃💩" +
        "❤🧡💛💚💙💜🖤🤍💖💔💯✨⭐🌟⚡🔥💥💫🎉🎊🎁🏆🥇👑💎🔔📌📎🔒🔑🏷" +
        "👍👎👌✌🤞🤘👏🙌🙏💪👀🧠👶🧑👩👨👵👴👪🐶🐱🐭🐹🐰🦊🐻🐼🐨🐯🦁🐮🐷🐸🐵🐔🐧🐦🦆🦉🐺🐴🦄🐝🦋🐢🐍🐙🐠🐬🐳🦈🐾" +
        "🌸🌹🌻🌷🌱🌵🌴🌳🍀🍁🍄🌍🌙☀⛅🌈❄⛄🌊🍎🍌🍉🍇🍓🍒🍑🥑🥕🌽🍞🧀🍕🍔🍟🌮🍣🍜🍪🎂🍰🍫🍿☕🍵🍺🍷🥤" +
        "⚽🏀🏈⚾🎾🏐🎱🏓🥊🚴🏊🏋🎮🎲🧩🎯🎸🎹🥁🎧🎤🎬🎨📷📺📚📖✏📝📅📊📁💼🎓🔬🧪💻📱⌨🖨💾💡🔋🔧🔨⚙🧰" +
        "🚗🚕🚌🏎🚲🛵🚂✈🚀🚁⛵🚢🏠🏡🏢🏥🏫🏖🏔🏕🗺🧳💰💳🧾📦✉📞🛒🛍👕👟👗👓🎒💍💄🧸🪴🛏🛁🧹💊🩺🌐♻⚠✅❌❓❗");

    /// <summary>The first character of a text as it is seen, when this Windows has it with colours.</summary>
    public static string? In(string text) => Split(text) is [{ } first, ..] && Placed(first).Length > 0 ? first : null;
    private static string[] Split(string text) => [.. StringInfo.GetTextElementEnumerator(text.Trim()) is var e ? Each(e) : []];
    private static IEnumerable<string> Each(TextElementEnumerator e) { while (e.MoveNext()) yield return (string)e.Current; }

    public static BitmapSource? Draw(string emoji, int size)
    {
        if (Placed(emoji) is not { Length: > 0 } glyphs || Font.Value is not { } book) return null;
        var picture = new DrawingGroup();
        using (var dc = picture.Open())
            foreach (var (glyph, place) in glyphs)
            {
                var (first, count) = book.Glyphs[glyph];
                bool moved = place != default;
                if (moved) dc.PushTransform(new TranslateTransform(place.X, place.Y));
                for (int i = first; i < first + count; i++)
                {
                    int at = i * 4, colour = BinaryPrimitives.ReadUInt16BigEndian(book.Layers.AsSpan(at + 2));
                    // This number means the colour of the text.
                    dc.DrawGeometry(Painter.Solid(colour < book.Colours.Length ? book.Colours[colour] : Colors.Black), null, book.Face.GetGlyphOutline(BinaryPrimitives.ReadUInt16BigEndian(book.Layers.AsSpan(at)), 100, 100));
                }
                if (moved) dc.Pop();
            }
        var box = picture.Bounds;
        if (box.IsEmpty || box.Width < 1 || box.Height < 1) return null;
        double fit = (size - 2) / Math.Max(box.Width, box.Height);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(fit, 0, 0, fit, size / 2d - (box.X + box.Width / 2) * fit, size / 2d - (box.Y + box.Height / 2) * fit));
            dc.DrawDrawing(picture);
        }
        var made = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        made.Render(visual);
        made.Freeze();
        return made;
    }

    public static Sticker? Sticker(string emoji, Placement at) => Draw(emoji, 360) is { } picture ? Photo.Cut(Painter.Png(picture), at) with { Symbol = Mark } : null;

    // The program that writes text knows how several characters make one emoji. Most are one glyph, but a family is one for each of its people:
    // all of them, with their places from the first one, at the size of 100 where they are drawn.
    private static (int Glyph, Vector Place)[] Placed(string emoji)
    {
        if (Font.Value is not { } book) return [];
        const double written = 20;
        var drawn = new DrawingGroup();
        using (var dc = drawn.Open())
            dc.DrawText(new FormattedText(emoji, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Emoji"), written, Brushes.Black, 1), new());
        var glyphs = new List<(int Glyph, Point At)>();
        foreach (var run in Runs(drawn).Where(r => r.GlyphTypeface.FontUri == book.Face.FontUri))
        {
            double x = run.BaselineOrigin.X;
            for (int i = 0; i < run.GlyphIndices.Count; i++)
            {
                var off = run.GlyphOffsets is { } offsets && i < offsets.Count ? offsets[i] : default;
                if (book.Glyphs.ContainsKey(run.GlyphIndices[i])) glyphs.Add((run.GlyphIndices[i], new(x + off.X, run.BaselineOrigin.Y - off.Y)));
                x += run.AdvanceWidths[i];
            }
        }
        return [.. glyphs.Select(g => (g.Glyph, (g.At - glyphs[0].At) * (100 / written)))];

        static IEnumerable<GlyphRun> Runs(Drawing d) => d switch { DrawingGroup g => g.Children.SelectMany(Runs), GlyphRunDrawing r => [r.GlyphRun], _ => [] };
    }

    private static Book? Open()
    {
        try
        {
            if (!new Typeface("Segoe UI Emoji").TryGetGlyphTypeface(out var face)) return null;
            using var stream = face.GetFontStream();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            var file = copy.ToArray();
            int Short(int at) => BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(at));
            int Long(int at) => checked((int)BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(at)));
            int Table(string name) { for (int i = 0, at = 12; i < Short(4); i++, at += 16) if (System.Text.Encoding.ASCII.GetString(file, at, 4) == name) return Long(at + 8); return -1; }
            int colr = Table("COLR"), cpal = Table("CPAL");
            if (colr < 0 || cpal < 0) return null;
            var glyphs = new Dictionary<int, (int, int)>();
            for (int i = 0, at = colr + Long(colr + 4); i < Short(colr + 2); i++, at += 6) glyphs[Short(at)] = (Short(at + 2), Short(at + 4));
            var layers = file.AsSpan(colr + Long(colr + 8), Short(colr + 12) * 4).ToArray();
            var colours = new Color[Short(cpal + 2)];
            int from = cpal + Long(cpal + 8) + Short(cpal + 12) * 4;
            for (int i = 0; i < colours.Length; i++) colours[i] = Color.FromArgb(file[from + i * 4 + 3], file[from + i * 4 + 2], file[from + i * 4 + 1], file[from + i * 4]);
            return new(face, glyphs, layers, colours);
        }
        // Another font, or one that is damaged: there are simply no emojis.
        catch (Exception ex) when (ex is IOException or ArgumentException or OverflowException or IndexOutOfRangeException or NotSupportedException or UnauthorizedAccessException) { return null; }
    }
}
