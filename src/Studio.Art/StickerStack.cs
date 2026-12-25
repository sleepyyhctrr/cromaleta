namespace Studio.Art;

public sealed record Sticker(string Symbol, string Ink, Placement Position, bool Locked = false)
{
    /// <summary>A picture of its owner, cut as any other sticker. An earlier version draws the symbol in its place.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public byte[]? Picture { get; init; }
    /// <summary>The picture is an emoji, or a photo of its owner.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool IsEmoji => Picture != null && Symbol == Emoji.Mark;
    [System.Text.Json.Serialization.JsonIgnore] public bool IsPhoto => Picture != null && Symbol != Emoji.Mark;
}

// Extras travel with the original symbol layer. Arrays referenced by undo snapshots are immutable.
public static class StickerStack
{
    public const int Limit = 7;
    /// <summary>A sticker is small. Its picture does not have to weigh as much as a photograph.</summary>
    public const int MaxPicture = 1_000_000;

    /// <summary>The first sticker of a design is its symbol. Whatever puts a symbol on a folder puts a sticker: the flat white mark of the first
    /// versions is only drawn for the designs that were saved with it.</summary>
    public static Design Stuck(Design d) => !d.Positions[0].Visible || d.GlyphStyle == GlyphStyle.Sticker && d.Effect != Embellish.Cutout ? d
        : d with { GlyphStyle = GlyphStyle.Sticker, Effect = d.Effect == Embellish.Cutout ? Embellish.Ink : d.Effect };

    public static Sticker[] Move(Sticker[] items, int index, int delta)
    {
        if (delta is not (1 or -1) || (uint)index >= items.Length) return items;
        int target = index + delta;
        if ((uint)target >= items.Length || items[index].Locked || items[target].Locked) return items;
        var copy = items.ToArray();
        (copy[index], copy[target]) = (copy[target], copy[index]);
        return copy;
    }

    /// <summary>Another one like it, free and a little aside so that both are seen. By an edge it goes to the other side.</summary>
    public static Sticker Twin(Sticker of)
    {
        static double Aside(double at, double step) => at + step > 110 ? at - step : at + step;
        return of with { Locked = false, Position = of.Position with { X = Aside(of.Position.X, 26), Y = Aside(of.Position.Y, 16) } };
    }

    public static Sticker[] Remove(Sticker[] items, int index)
    {
        if ((uint)index >= items.Length || items[index].Locked) return items;
        return [..items.AsSpan(0, index), ..items.AsSpan(index + 1)];
    }

    public static Sticker[] Replace(Sticker[] items, int index, Sticker value)
    {
        if ((uint)index >= items.Length || value == null) return items;
        var current = items[index];
        if (value == current || current.Locked && value != (current with { Locked = false })) return items;
        var copy = items.ToArray();
        copy[index] = value;
        return copy;
    }
}
