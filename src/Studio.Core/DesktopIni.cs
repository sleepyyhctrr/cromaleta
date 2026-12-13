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

    public static bool HasIcon(byte[]? input)
    {
        bool shell = false;
        foreach (var line in Decode(input).ReplaceLineEndings("\n").Split('\n'))
        {
            var clean = line.Trim();
            if (clean.StartsWith('[')) shell = clean.Trim('[', ']').Trim().Equals(".ShellClassInfo", StringComparison.OrdinalIgnoreCase);
            if (!shell) continue;
            var pair = clean.Split('=', 2);
            if (pair.Length == 2 && !string.IsNullOrWhiteSpace(pair[1]) &&
                pair[0].Trim().ToUpperInvariant() is "ICONRESOURCE" or "ICONFILE") return true;
        }
        return false;
    }

    public static byte[] WithIcon(byte[]? original, string fileName)
    {
        if (!IconName().IsMatch(fileName)) throw new ArgumentException("Invalid icon name");
        var output = new StringBuilder();
        bool shell = false, found = false;
        string key = $"IconResource={fileName},0\r\n";
        foreach (var line in Decode(original).ReplaceLineEndings("\n").Split('\n'))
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
                    output.Append("[.ShellClassInfo]\r\n").Append(key);
                    continue;
                }
            }
            if (shell && trimmed.Split('=', 2)[0].Trim().ToUpperInvariant() is "ICONRESOURCE" or "ICONFILE" or "ICONINDEX")
                continue;
            if (line.Length > 0 || output.Length > 0) output.Append(line).Append("\r\n");
        }
        if (!found) output.Append("[.ShellClassInfo]\r\n").Append(key);
        if (Utf16.GetByteCount(output.ToString()) + 2 > Limit) throw new InvalidDataException("INI too large");
        return [.. Utf16.Preamble, .. Utf16.GetBytes(output.ToString())];
    }
}

