using System.Buffers.Binary;

namespace Studio.Core.Unix;

/// <summary>Finder keeps a folder's icon in an invisible file named "Icon\r": empty contents, and an icns picture
/// in its resource fork. A bit in the folder's own Finder information says that the file counts.</summary>
internal static class FinderIcon
{
    internal const string Name = "Icon\r", InfoAttribute = "com.apple.FinderInfo", ForkAttribute = "com.apple.ResourceFork";
    const ushort CustomIcon = 0x0400, Invisible = 0x4000;

    internal static bool HasFlag(byte[]? info) => info is { Length: 32 } && (BinaryPrimitives.ReadUInt16BigEndian(info.AsSpan(8)) & CustomIcon) != 0;
    /// <summary>Changes one bit. Labels, positions and everything else in the record belong to the user.</summary>
    internal static byte[]? WithFlag(byte[]? info, bool on)
    {
        var next = info is { Length: 32 } ? (byte[])info.Clone() : new byte[32];
        int flags = BinaryPrimitives.ReadUInt16BigEndian(next.AsSpan(8));
        BinaryPrimitives.WriteUInt16BigEndian(next.AsSpan(8), (ushort)(on ? flags | CustomIcon : flags & ~CustomIcon));
        return next.AsSpan().IndexOfAnyExcept((byte)0) < 0 ? null : next;
    }
    internal static byte[] FileInfo()
    {
        var info = new byte[32];
        "icon"u8.CopyTo(info); "MACS"u8.CopyTo(info.AsSpan(4));
        BinaryPrimitives.WriteUInt16BigEndian(info.AsSpan(8), Invisible);
        return info;
    }

    internal static byte[] Icns(IReadOnlyDictionary<int, byte[]> pictures)
    {
        // Retina kinds take PNG at every size. The plain 16 and 32 px kinds do not in older systems, and Finder scales those down.
        (string Kind, int Size)[] kinds = [("ic11", 32), ("ic12", 64), ("ic07", 128), ("ic13", 256), ("ic08", 256)];
        using var stream = new MemoryStream();
        stream.Write("icns\0\0\0\0"u8);
        Span<byte> length = stackalloc byte[4];
        foreach (var (kind, size) in kinds)
        {
            var png = pictures[size];
            stream.Write(System.Text.Encoding.ASCII.GetBytes(kind));
            BinaryPrimitives.WriteInt32BigEndian(length, png.Length + 8);
            stream.Write(length); stream.Write(png);
        }
        var icns = stream.ToArray();
        BinaryPrimitives.WriteInt32BigEndian(icns.AsSpan(4), icns.Length);
        return icns;
    }

    /// <summary>A resource fork with a single 'icns' resource, number -16455, as the Resource Manager lays it out.</summary>
    internal static byte[] Fork(byte[] icns)
    {
        const int Data = 256, Map = 50;
        int dataLength = icns.Length + 4;
        var fork = new byte[Data + dataLength + Map];
        void Header(int at)
        {
            BinaryPrimitives.WriteInt32BigEndian(fork.AsSpan(at), Data);
            BinaryPrimitives.WriteInt32BigEndian(fork.AsSpan(at + 4), Data + dataLength);
            BinaryPrimitives.WriteInt32BigEndian(fork.AsSpan(at + 8), dataLength);
            BinaryPrimitives.WriteInt32BigEndian(fork.AsSpan(at + 12), Map);
        }
        Header(0);
        BinaryPrimitives.WriteInt32BigEndian(fork.AsSpan(Data), icns.Length);
        icns.CopyTo(fork, Data + 4);
        int map = Data + dataLength;
        Header(map);
        void Short(int at, int value) => BinaryPrimitives.WriteInt16BigEndian(fork.AsSpan(map + at), unchecked((short)value));
        Short(24, 28);                                  // type list, from the start of the map
        Short(26, Map);                                 // name list: empty, at the end
        Short(28, 0);                                   // one type
        "icns"u8.CopyTo(fork.AsSpan(map + 30));
        Short(34, 0);                                   // one resource of it
        Short(36, 10);                                  // its reference list, from the type list
        Short(38, -16455);
        Short(40, -1);                                  // no name; attributes, offset and handle stay zero
        return fork;
    }

    // One value for the journal and for comparisons: the Finder information followed by the fork.
    internal static byte[] Pack(byte[]? info, byte[] fork)
    {
        var packed = new byte[32 + fork.Length];
        if (info is { Length: 32 }) info.CopyTo(packed, 0);
        // Finder rewrites these fields when it shows the file. They are not a change to the picture.
        packed.AsSpan(10, 22).Clear();
        packed[8] &= 0xFE;
        fork.CopyTo(packed, 32);
        return packed;
    }
}
