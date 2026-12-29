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

    [GeneratedRegex(@"^cm-[0-9a-f]{32}\.ico\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OwnIcon();

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint GetACP();
    // Old tools write desktop.ini in the system's ANSI code page. Windows reads it that way too.
    // UTF-8 as the system page has already been tried, so use the Western page in that case.
    internal static int SystemCodePage { get; } = OperatingSystem.IsWindows() && (int)GetACP() is var page && page != 65001 ? page : 1252;

    // Zero when the bytes identify their own encoding. The journal stores the page so that a record
    // still validates on a PC with a different system locale.
    internal static int LegacyCodePage(byte[]? input)
    {
        if (input is null or { Length: 0 } || input.AsSpan().StartsWith(Utf16.Preamble) || input.AsSpan().StartsWith(Utf8.Preamble)) return 0;
        try { Utf8.GetCharCount(input); return 0; }
        catch (DecoderFallbackException) { return SystemCodePage; }
    }

    private static string DecodeLegacy(byte[] input, int codePage)
    {
        try
        {
            var text = CodePagesEncodingProvider.Instance.GetEncoding(codePage == 0 ? SystemCodePage : codePage,
                EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)?.GetString(input);
            if (text != null && !text.Contains('\0')) return text;
        }
        catch (Exception e) when (e is DecoderFallbackException or ArgumentException or NotSupportedException) { }
        throw new InvalidDataException("Unsupported desktop.ini encoding");
    }

    private static string Decode(byte[]? input, int codePage = 0)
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
            if (!input.AsSpan().StartsWith(Utf16.Preamble) && !input.AsSpan().StartsWith(Utf8.Preamble)) return DecodeLegacy(input, codePage);
            throw new InvalidDataException("Unsupported desktop.ini encoding", e);
        }
    }

    // Only CR and LF end a line for Windows. .NET also splits at these, which would cut somebody else's value in two.
    // Checked before a change and not when rewriting, so that the records of earlier versions stay valid.
    internal static void CheckLines(byte[]? input, int codePage)
    {
        if (Decode(input, codePage).AsSpan().IndexOfAny("\f\u0085\u2028\u2029") >= 0)
            throw new InvalidDataException("Unsupported desktop.ini encoding");
    }

    private static readonly byte[] SimplePrefix = [0xFF, 0xFE, .. Utf16.GetBytes("[.ShellClassInfo]\r\nIconResource=") ];
    private static readonly byte[] SimpleSuffix = Utf16.GetBytes(",0\r\n");

    public static bool HasIcon(byte[]? input, int codePage = 0) => IconValue(input, codePage) != null;

    // A Cromaleta icon stored next to the file, or null for anything else.
    internal static string? ManagedIcon(byte[]? input, int codePage = 0)
    {
        var name = IconValue(input, codePage)?.Split(',')[0].Trim();
        return name != null && OwnIcon().IsMatch(name) ? name : null;
    }

    private static string? IconValue(byte[]? input, int codePage = 0)
    {
        if (input is null or { Length: 0 }) return null;
        bool shell = false;
        foreach (var line in Decode(input, codePage).AsSpan().EnumerateLines())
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
                    return clean[(eq + 1)..].Trim().ToString();
            }
        }
        return null;
    }

    internal static bool MatchesWithIcon(byte[]? original, string fileName, byte[] after, int codePage = 0)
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
        // 1.2.0 only accepts the form with a blank line at the end. See Engine.Apply for when each one is written.
        return WithIcon(original, fileName, codePage).AsSpan().SequenceEqual(after) ||
            Encode(Rewrite(original, fileName, codePage, true)).AsSpan().SequenceEqual(after);
    }

    /// <summary>Removes only the icon keys. An empty result means the file has no settings left.</summary>
    internal static byte[] WithoutIcon(byte[] original, int codePage = 0)
    {
        var text = Rewrite(original, null, codePage);
        bool content = false;
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            var clean = line.Trim();
            if (clean.Length > 0 && clean is not ['[', ..]) { content = true; break; }
        }
        return content ? Encode(text) : [];
    }

    public static byte[] WithIcon(byte[]? original, string fileName, int codePage = 0, bool extraLine = false)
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
        return Encode(Rewrite(original, fileName, codePage, extraLine));
    }

    private static string Rewrite(byte[] original, string? fileName, int codePage, bool extraLine = false)
    {
        var output = new StringBuilder(original.Length + 64);
        bool shell = false, found = false;
        var source = Decode(original, codePage).AsSpan();
        if (!extraLine && source.EndsWith("\n")) source = source[..^(source.EndsWith("\r\n") ? 2 : 1)];
        foreach (var line in source.EnumerateLines())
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
                    output.Append("[.ShellClassInfo]\r\n");
                    if (fileName != null) output.Append("IconResource=").Append(fileName).Append(",0\r\n");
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
        if (!found && fileName != null) output.Append("[.ShellClassInfo]\r\nIconResource=").Append(fileName).Append(",0\r\n");
        return output.ToString();
    }

    private static byte[] Encode(string finalText)
    {
        int byteCount = Utf16.GetByteCount(finalText);
        if (byteCount + 2 > Limit) throw new InvalidDataException("INI too large");
        var result = new byte[byteCount + 2];
        result[0] = 0xFF; result[1] = 0xFE;
        Utf16.GetBytes(finalText, result.AsSpan(2));
        return result;
    }
}

