using System.Buffers.Binary;
using System.IO;
using System.Windows.Media.Imaging;

namespace Studio.Art;

/// <summary>The icon a folder shows now, and the icon inside a Windows program (common in game folders).</summary>
public static class ShellIcon
{
    private const int Limit = 4_000_000;
    private static readonly Lazy<BitmapSource> Standard = new(() => Painter.Draw(
        new Design { Shape = Shape.Native, Color = "#7CC4FF", End = "#3D8FE0", Paper = false, Positions = [new(Visible: false), new(), new(), new()] }, 256));

    public static BitmapSource Read(string folder)
    {
        try { return Decode(OperatingSystem.IsMacOS() ? FinderIcon(folder) : DirectoryIcon(folder)) ?? Standard.Value; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or ArgumentException) { return Standard.Value; }
    }
    private static BitmapSource? Decode(byte[]? png)
    {
        if (png == null) return null;
        var image = new PngBitmapDecoder(new MemoryStream(png), BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
        if (image.PixelWidth > 1024 || image.PixelHeight > 1024) return null;
        image.Freeze();
        return image;
    }
    private static byte[]? Bounded(string file)
    {
        var info = new FileInfo(file);
        return info.Exists && info.LinkTarget == null && info.Length is > 24 and <= Limit ? File.ReadAllBytes(file) : null;
    }
    private static byte[]? DirectoryIcon(string folder)
    {
        var file = new FileInfo(Path.Combine(folder, ".directory"));
        if (!file.Exists || file.LinkTarget != null || file.Length > 65536) return null;
        foreach (var line in File.ReadLines(file.FullName))
        {
            if (!line.StartsWith("Icon=", StringComparison.Ordinal)) continue;
            var value = line[5..].Trim();
            // A name from the icon theme has no path. Only a PNG inside the folder is read here.
            return value.StartsWith("./", StringComparison.Ordinal) && value.IndexOf('/', 2) < 0 && value.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? Bounded(Path.Combine(folder, value[2..])) : null;
        }
        return null;
    }
    private static byte[]? FinderIcon(string folder)
    {
        var fork = Bounded(Path.Combine(folder, "Icon\r", "..namedfork", "rsrc"));
        int start = fork == null ? -1 : fork.AsSpan().IndexOf("icns"u8);
        if (start < 0) return null;
        // icns: type and length, then the same for every picture inside.
        byte[]? best = null;
        for (int at = start + 8; at + 16 <= fork!.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(fork.AsSpan(at + 4));
            if (length < 8 || length > fork.Length - at) break;
            var data = fork.AsSpan(at + 8, length - 8);
            if (data.StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71]) && (best == null || data.Length > best.Length)) best = data.ToArray();
            at += length;
        }
        return best;
    }

    /// <summary>Reads the first icon group of a Windows executable. Nothing in the file is run.</summary>
    public static BitmapSource ReadHighRes(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        byte[] Take(long offset, int count)
        {
            if (offset < 0 || count is < 0 or > Limit || offset + count > file.Length) throw new InvalidDataException("PE");
            var data = new byte[count];
            file.Position = offset; file.ReadExactly(data);
            return data;
        }
        static ushort U16(byte[] d, int at) => at + 2 <= d.Length ? BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(at)) : throw new InvalidDataException("PE");
        static uint U32(byte[] d, int at) => at + 4 <= d.Length ? BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(at)) : throw new InvalidDataException("PE");

        var dos = Take(0, 64);
        if (U16(dos, 0) != 0x5A4D) throw new InvalidDataException("PE");
        long pe = U32(dos, 60);
        var header = Take(pe, 24);
        if (U32(header, 0) != 0x4550) throw new InvalidDataException("PE");
        int sections = U16(header, 6), optionalSize = U16(header, 20);
        if (sections > 96) throw new InvalidDataException("PE");
        var optional = Take(pe + 24, optionalSize);
        uint resources = U32(optional, (U16(optional, 0) == 0x20B ? 112 : 96) + 16);
        var table = Take(pe + 24 + optionalSize, sections * 40);
        long Offset(uint address)
        {
            for (int i = 0; i < sections; i++)
            {
                uint from = U32(table, i * 40 + 12), raw = U32(table, i * 40 + 16);
                if (address >= from && address - from < raw) return U32(table, i * 40 + 20) + (address - from);
            }
            throw new InvalidDataException("PE");
        }
        long root = Offset(resources);
        List<(uint Id, uint Target)> Entries(uint at)
        {
            var head = Take(root + at, 16);
            int count = Math.Min(4096, U16(head, 12) + U16(head, 14));
            var list = Take(root + at + 16, count * 8);
            return [.. Enumerable.Range(0, count).Select(i => (U32(list, i * 8), U32(list, i * 8 + 4)))];
        }
        // Type, then name, then language: three fixed levels.
        byte[] Data(uint type, uint? id)
        {
            const uint Folder = 0x80000000;
            uint at = Entries(0).First(e => e.Id == type).Target;
            at = (id == null ? Entries(at & ~Folder)[0] : Entries(at & ~Folder).First(e => e.Id == id)).Target;
            if ((at & Folder) != 0) at = Entries(at & ~Folder)[0].Target;
            if ((at & Folder) != 0) throw new InvalidDataException("PE");
            var leaf = Take(root + at, 16);
            return Take(Offset(U32(leaf, 0)), checked((int)U32(leaf, 4)));
        }
        try
        {
            var group = Data(14, null);
            int n = Math.Min(64, (int)U16(group, 4));
            var images = Enumerable.Range(0, n).Select(i => (Head: group.AsSpan(6 + i * 14, 12).ToArray(), Bits: Data(3, U16(group, 18 + i * 14)))).ToArray();
            using var ico = new MemoryStream();
            using var w = new BinaryWriter(ico);
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)n);
            int offset = 6 + 16 * n;
            foreach (var (head, bits) in images) { w.Write(head, 0, 8); w.Write(bits.Length); w.Write(offset); offset += bits.Length; }
            foreach (var (_, bits) in images) w.Write(bits);
            ico.Position = 0;
            var source = new IconBitmapDecoder(ico, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth)!;
            source.Freeze();
            return source;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException or OverflowException) { throw new InvalidDataException("PE", ex); }
    }
}
