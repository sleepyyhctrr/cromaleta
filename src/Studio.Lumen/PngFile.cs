using System.Buffers.Binary;
using System.IO.Compression;

namespace Studio.Lumen;

/// <summary>A minimal PNG writer, so that the same pixels always give the same file on any system.</summary>
public static class PngFile
{
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    })];

    public static byte[] Encode(ReadOnlySpan<byte> bgra, int width, int height)
    {
        if (bgra.Length != width * height * 4) throw new ArgumentException("Pixel count");
        var raw = new byte[height * (width * 4 + 1)];
        for (int y = 0, o = 0; y < height; y++)
        {
            raw[o++] = 0;
            for (int x = 0; x < width; x++, o += 4)
            {
                int i = (y * width + x) * 4;
                raw[o] = bgra[i + 2]; raw[o + 1] = bgra[i + 1]; raw[o + 2] = bgra[i]; raw[o + 3] = bgra[i + 3];
            }
        }
        using var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.Optimal, true)) z.Write(raw);
        using var file = new MemoryStream();
        file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Span<byte> head = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, width);
        BinaryPrimitives.WriteInt32BigEndian(head[4..], height);
        head[8] = 8; head[9] = 6; head[10] = head[11] = head[12] = 0;
        Chunk(file, "IHDR"u8, head); Chunk(file, "IDAT"u8, packed.ToArray()); Chunk(file, "IEND"u8, []);
        return file.ToArray();
    }

    private static void Chunk(Stream file, ReadOnlySpan<byte> kind, ReadOnlySpan<byte> data)
    {
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
        file.Write(word); file.Write(kind); file.Write(data);
        uint crc = uint.MaxValue;
        foreach (var b in kind) crc = Table[(crc ^ b) & 255] ^ (crc >> 8);
        foreach (var b in data) crc = Table[(crc ^ b) & 255] ^ (crc >> 8);
        BinaryPrimitives.WriteUInt32BigEndian(word, ~crc);
        file.Write(word);
    }
}
