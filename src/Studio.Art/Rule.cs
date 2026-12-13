using System.IO;
using System.Text.RegularExpressions;

namespace Studio.Art;

public enum MatchKind { Name, Pattern, Location, Depth, Content, Category }
public record Rule(MatchKind Kind, string Value, Design Style)
{
    public Rule Validate()
    {
        if (string.IsNullOrWhiteSpace(Value) || Value.Length > 256 || !Enum.IsDefined(Kind)) throw new InvalidDataException("Rule / Regla");
        if (Kind == MatchKind.Pattern) _ = Pattern();
        if (Kind == MatchKind.Depth && (!int.TryParse(Value, out var n) || n < 0)) throw new FormatException("0 ... 255");
        Style.Validate();
        return this;
    }
    private Regex Pattern() => new(Value, RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public bool Matches(string folder, int depth)
    {
        var name = Path.GetFileName(folder);
        var ic = StringComparison.OrdinalIgnoreCase;
        return Kind switch
        {
            MatchKind.Name => name.Equals(Value, ic),
            MatchKind.Pattern => Pattern().IsMatch(name),
            MatchKind.Location => (folder + "\\").StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Value)) + "\\", ic),
            MatchKind.Depth => depth == int.Parse(Value),
            MatchKind.Content => Files(folder).Any(file => Path.GetExtension(file).Equals("." + Value.TrimStart('.'), ic)),
            MatchKind.Category => Category(folder).Equals(Value, ic),
            _ => false
        };
    }

    private static IEnumerable<string> Files(string folder) => Directory.EnumerateFiles(folder, "*", new EnumerationOptions
    {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline,
        IgnoreInaccessible = false
    }).Take(2000);
    public static string Category(string folder)
    {
        if (Directory.Exists(Path.Combine(folder, ".git"))) return "git";
        var n = Path.GetFileName(folder).ToLowerInvariant();
        if (n.Contains("factur") || n.Contains("invoice")) return "finance";
        if (n is "docs" or "documents" or "documentos") return "docs";
        if (n is "photos" or "fotos") return "photos";
        var kinds = Files(folder).Select(p => Path.GetExtension(p).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" or ".png" or ".heic" or ".raw" => "photos",
            ".md" or ".pdf" or ".txt" or ".docx" => "docs",
            ".mp3" or ".flac" or ".wav" => "music",
            ".xlsx" or ".ods" => "finance",
            ".cs" or ".py" or ".js" or ".cpp" => "code",
            _ => ""
        });
        return kinds.Where(s => s != "").GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "other";
    }
}
