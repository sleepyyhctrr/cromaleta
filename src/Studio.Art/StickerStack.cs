namespace Studio.Art;

public sealed record Sticker(string Symbol, string Ink, Placement Position, bool Locked = false);

// Extras travel with the original symbol layer. Arrays referenced by undo snapshots are immutable.
public static class StickerStack
{
    public const int Limit = 7;

    public static Sticker[] Move(Sticker[] items, int index, int delta)
    {
        if (delta is not (1 or -1) || (uint)index >= items.Length) return items;
        int target = index + delta;
        if ((uint)target >= items.Length || items[index].Locked || items[target].Locked) return items;
        var copy = items.ToArray();
        (copy[index], copy[target]) = (copy[target], copy[index]);
        return copy;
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
