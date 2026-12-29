using System.Text;

namespace Studio.Core.Unix;

/// <summary>The .directory file of the freedesktop world. KDE reads the folder's icon from it.</summary>
internal static class DirectoryEntry
{
    internal const string Name = ".directory", Group = "[Desktop Entry]";
    internal const int Limit = 65536;
    // A previous version could append a CRLF, a new group and the managed icon line to a full file.
    internal const int RecoveryLimit = Limit + 2 + 17 + 49;

    static readonly UTF8Encoding Utf8 = new(false, true);

    static List<string> Lines(byte[]? input)
    {
        if (input == null) return [];
        string text;
        try { text = Utf8.GetString(input); }
        catch (DecoderFallbackException e) { throw new InvalidDataException("Unsupported desktop.ini encoding", e); }
        if (text.Contains('\0')) throw new InvalidDataException("NUL in desktop.ini");
        // Every line keeps its own ending, so untouched ones stay byte for byte.
        var lines = new List<string>();
        for (int at = 0; at < text.Length;)
        {
            int end = text.IndexOf('\n', at);
            end = end < 0 ? text.Length : end + 1;
            lines.Add(text[at..end]); at = end;
        }
        if (lines.Count(l => l.Trim() == Group) > 1) throw new InvalidDataException("Duplicate .ShellClassInfo");
        return lines;
    }
    static string? Key(string line)
    {
        int equals = line.IndexOf('=');
        return equals <= 0 || line.TrimStart().StartsWith('#') ? null : line[..equals].Trim();
    }
    // A translated or an empty-folder icon would win over the one written here.
    static bool IsIcon(string line) => Key(line) is { } key && (key is "Icon" or "EmptyIcon" || key.StartsWith("Icon[", StringComparison.Ordinal));
    static (int Start, int End) Section(List<string> lines)
    {
        int start = lines.FindIndex(l => l.Trim() == Group);
        if (start < 0) return (-1, -1);
        int end = lines.FindIndex(start + 1, l => l.TrimStart().StartsWith('['));
        return (start, end < 0 ? lines.Count : end);
    }

    internal static string? Icon(byte[]? input)
    {
        var lines = Lines(input);
        var (start, end) = Section(lines);
        for (int i = start + 1; i < end; i++) if (Key(lines[i]) == "Icon") return lines[i][(lines[i].IndexOf('=') + 1)..].Trim() is { Length: > 0 } value ? value : null;
        return null;
    }
    internal static byte[] WithIcon(byte[]? input, string icon)
    {
        var result = RecordedIcon(input, icon);
        if (result.Length > Limit) throw new InvalidDataException("The .directory file would exceed 64 KiB.");
        return result;
    }

    // Also describes what older versions could have written, before they checked the result size.
    internal static byte[] RecordedIcon(byte[]? input, string icon)
    {
        var lines = Lines(input);
        string newline = lines.Count > 0 && lines[0].EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var (start, end) = Section(lines);
        if (start < 0)
        {
            if (lines.Count > 0 && !lines[^1].EndsWith('\n')) lines[^1] += newline;
            lines.Add(Group + newline); start = lines.Count - 1; end = lines.Count;
        }
        else if (!lines[start].EndsWith('\n')) lines[start] += newline;
        lines.RemoveAll2(start + 1, end, IsIcon);
        lines.Insert(start + 1, $"Icon={icon}{newline}");
        return Utf8.GetBytes(string.Concat(lines));
    }
    /// <summary>Null when nothing but the icon was in the file.</summary>
    internal static byte[]? WithoutIcon(byte[] input)
    {
        var lines = Lines(input);
        var (start, end) = Section(lines);
        if (start >= 0) lines.RemoveAll2(start + 1, end, IsIcon);
        return lines.All(l => l.Trim() is "" or Group) ? null : Utf8.GetBytes(string.Concat(lines));
    }
    static void RemoveAll2(this List<string> lines, int from, int to, Func<string, bool> match)
    {
        for (int i = to - 1; i >= from; i--) if (match(lines[i])) lines.RemoveAt(i);
    }
}
