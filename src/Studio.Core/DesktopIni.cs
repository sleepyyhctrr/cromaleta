using System.Text;
using System.Text.RegularExpressions;

namespace Studio.Core;

public static partial class DesktopIni
{
    internal const int Limit = 1024 * 1024;
    private static readonly UnicodeEncoding Utf16 = new(false, true, true);
    private static readonly UTF8Encoding Utf8 = new(true, true);

    [GeneratedRegex(@"^[a-zA-Z0-9_-]{1,80}\.ico\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IconName();

    private static string Decode(byte[]? input)
    {
        if (input is null or { Length: 0 }) return "";
        if (input.Length > Limit) throw new InvalidDataException("desktop.ini > 1 MiB");
        try
        {
            ReadOnlySpan<byte> raw = input;
            var text = raw.StartsWith(Utf16.Preamble) ? Utf16.GetString(raw[2..]) :
                Utf8.GetString(raw.StartsWith(Utf8.Preamble) ? raw[3..] : raw);
            if (text.Contains('\0')) throw new InvalidDataException("NUL in desktop.ini");
            return text;
        }
        catch (DecoderFallbackException e)
        {
            throw new InvalidDataException("Unsupported desktop.ini encoding", e);
        }
    }

    private static readonly byte[] SimplePrefix = [0xFF, 0xFE, .. Utf16.GetBytes("[.ShellClassInfo]\r\nIconResource=") ];
    private static readonly byte[] SimpleSuffix = Utf16.GetBytes(",0\r\n");

    public static bool HasIcon(byte[]? input)
    {
        if (input is null or { Length: 0 }) return false;
        bool shell = false;
        foreach (var line in Decode(input).AsSpan().EnumerateLines())
        {
            var clean = line.Trim();
            if (clean.StartsWith('[')) shell = clean.Trim("[]").Trim().Equals(".ShellClassInfo", StringComparison.OrdinalIgnoreCase);
            if (!shell) continue;
            int eq = clean.IndexOf('=');
            if (eq > 0 && !clean[(eq + 1)..].IsWhiteSpace())
            {
                var name = clean[..eq].Trim();
                if (name.Equals("ICONRESOURCE", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("ICONFILE", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    internal static bool MatchesWithIcon(byte[]? original, string fileName, byte[] after)
    {
        if (original is null or { Length: 0 })
        {
            if (!IconName().IsMatch(fileName)) return false;
            int expectedLength = SimplePrefix.Length + fileName.Length * 2 + SimpleSuffix.Length;
            if (after.Length != expectedLength) return false;
            var span = after.AsSpan();
            if (!span[..SimplePrefix.Length].SequenceEqual(SimplePrefix) ||
                !span[^SimpleSuffix.Length..].SequenceEqual(SimpleSuffix))
                return false;
            var nameBytes = span.Slice(SimplePrefix.Length, fileName.Length * 2);
            for (int i = 0; i < fileName.Length; i++)
                if (nameBytes[i * 2] != (byte)fileName[i] || nameBytes[i * 2 + 1] != 0)
                    return false;
            return true;
        }
        return WithIcon(original, fileName).AsSpan().SequenceEqual(after);
    }

    public static byte[] WithIcon(byte[]? original, string fileName)
    {
        if (!IconName().IsMatch(fileName)) throw new ArgumentException("Invalid icon name");
        if (original is null or { Length: 0 })
        {
            int len = SimplePrefix.Length + fileName.Length * 2 + SimpleSuffix.Length;
            var fast = new byte[len];
            SimplePrefix.CopyTo(fast, 0);
            Utf16.GetBytes(fileName, fast.AsSpan(SimplePrefix.Length));
            SimpleSuffix.CopyTo(fast, len - SimpleSuffix.Length);
            return fast;
        }
        var output = new StringBuilder(original.Length + 64);
        bool shell = false, found = false;
        foreach (var line in Decode(original).AsSpan().EnumerateLines())
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith('['))
            {
                if (!trimmed.EndsWith(']')) throw new InvalidDataException("Invalid INI section");
                shell = trimmed[1..^1].Trim().Equals(".ShellClassInfo", StringComparison.OrdinalIgnoreCase);
                if (shell)
                {
                    if (found) throw new InvalidDataException("Duplicate .ShellClassInfo");
                    found = true;
                    output.Append("[.ShellClassInfo]\r\nIconResource=").Append(fileName).Append(",0\r\n");
                    continue;
                }
            }
            if (shell)
            {
                int eq = trimmed.IndexOf('=');
                var name = (eq >= 0 ? trimmed[..eq] : trimmed).Trim();
                if (name.Equals("ICONRESOURCE", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("ICONFILE", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("ICONINDEX", StringComparison.OrdinalIgnoreCase))
                    continue;
            }
            if (line.Length > 0 || output.Length > 0) output.Append(line).Append("\r\n");
        }
        if (!found) output.Append("[.ShellClassInfo]\r\nIconResource=").Append(fileName).Append(",0\r\n");
        string finalText = output.ToString();
        int byteCount = Utf16.GetByteCount(finalText);
        if (byteCount + 2 > Limit) throw new InvalidDataException("INI too large");
        var result = new byte[byteCount + 2];
        result[0] = 0xFF; result[1] = 0xFE;
        Utf16.GetBytes(finalText, result.AsSpan(2));
        return result;
    }
}

