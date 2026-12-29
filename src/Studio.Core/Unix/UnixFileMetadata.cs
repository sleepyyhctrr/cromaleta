using Microsoft.Win32.SafeHandles;
using System.Text;
using System.Text.Json;

namespace Studio.Core.Unix;

public sealed record UnixAttribute(string Name, byte[] Value);

/// <summary>File metadata that can be copied to a new inode and checked before removing the old one.</summary>
public sealed record UnixFileMetadata(int Mode, uint Owner, uint Group, UnixAttribute[] Attributes)
{
    internal const int Limit = 65536;

    static bool Supported(string? name) => name is { Length: > 0 } && !name.Contains('\0') &&
        Encoding.UTF8.GetByteCount(name) <= 255 && (Native.Mac
            ? name.StartsWith("com.apple.", StringComparison.Ordinal) && name is not (FinderIcon.InfoAttribute or FinderIcon.ForkAttribute)
                && name != "com.apple.decmpfs"
            : name.StartsWith("user.", StringComparison.Ordinal) && name.Length > 5);

    internal bool IsValid => Mode is >= 0 and <= 0x1FF && Attributes is { Length: <= 256 } &&
        Attributes.All(a => a != null && Supported(a.Name) && a.Value is { Length: <= Limit }) &&
        Attributes.Select(a => a.Name).Distinct(StringComparer.Ordinal).Count() == Attributes.Length &&
        Attributes.Sum(a => a.Value.Length + Encoding.UTF8.GetByteCount(a.Name) + 1) <= Limit;

    internal static UnixFileMetadata Read(SafeFileHandle h, Stat stat, bool finder)
    {
        if (stat.Flags != 0 || stat.Permissions > 0x1FF || Native.Mac && Native.HasMacAcl(h))
            throw new InvalidDataException("Unsupported file metadata");
        var attributes = new List<UnixAttribute>();
        int budget = Limit;
        foreach (var name in Native.AttributeNames(h).Order(StringComparer.Ordinal))
        {
            if (finder && name is FinderIcon.InfoAttribute or FinderIcon.ForkAttribute) continue;
            if (!Supported(name) || attributes.Count >= 256) throw new InvalidDataException("Unsupported file metadata");
            budget -= Encoding.UTF8.GetByteCount(name) + 1;
            var value = Native.GetAttribute(h, name, budget) ?? throw new IOException("File changed");
            budget -= value.Length;
            attributes.Add(new(name, value));
        }
        return new(stat.Permissions, stat.Owner, stat.Group, [.. attributes]);
    }

    internal bool Matches(UnixFileMetadata? expected) => expected == null ? Attributes.Length == 0 :
        Mode == expected.Mode && Owner == expected.Owner && Group == expected.Group && Attributes.Length == expected.Attributes.Length &&
        Attributes.OrderBy(a => a.Name, StringComparer.Ordinal).Zip(expected.Attributes.OrderBy(a => a.Name, StringComparer.Ordinal))
            .All(pair => pair.First.Name == pair.Second.Name && pair.First.Value.AsSpan().SequenceEqual(pair.Second.Value));

    internal string Revision => Journal.Hash(JsonSerializer.SerializeToUtf8Bytes(this));
}

internal sealed record UnixFile(byte[] Data, UnixFileMetadata Metadata)
{
    internal string Hash => Journal.Hash(Data);

    internal static bool Matches(UnixFile? file, string? hash, UnixFileMetadata? metadata, int mode = 0) =>
        file == null ? hash == null : file.Hash == hash && file.Metadata.Matches(metadata) && (mode == 0 || mode == file.Metadata.Mode);
}
