using System.IO;
using System.Text.RegularExpressions;

namespace Studio.Art;

public enum MatchKind { Name, Pattern, Location, Depth, Content, Category, Project }
public record Rule(MatchKind Kind, string Value, Design Style)
{
    public Rule Validate()
    {
        if (string.IsNullOrWhiteSpace(Value) || Value.Length > 256 || !Enum.IsDefined(Kind)) throw new InvalidDataException("Rule / Regla");
        if (Kind == MatchKind.Project && !Projects.Contains(Value, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Project / Proyecto · " + string.Join(", ", Projects));
        if (Kind == MatchKind.Pattern) _ = Pattern();
        if (Kind == MatchKind.Depth && (!int.TryParse(Value, out var n) || n < 0)) throw new FormatException("0 ... 255");
        Style.Validate();
        return this;
    }
    // Key by instance. A record copied with a different expression gets a new compiled pattern.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Rule, Regex> Patterns = new();
    private Regex Pattern() => Patterns.GetValue(this, static rule => new Regex(rule.Value,
        RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)));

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
            MatchKind.Project => DetectProjects(folder).Contains(Value),
            MatchKind.Category => Category(folder).Equals(Value, ic),
            _ => false
        };
    }

    public static readonly string[] Projects =
        ["node", "rust", "python", "dotnet", "docker", "obsidian", "git", "go", "java", "php", "ruby", "flutter", "cmake", "unity"];
    public static HashSet<string> DetectProjects(string folder)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions
        {
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline, IgnoreInaccessible = false
        };
        foreach (var info in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options).Take(10000))
        {
            string key = info.Name.ToLowerInvariant();
            string? type = info is DirectoryInfo
                ? key switch { ".obsidian" => "obsidian", ".git" => "git", "projectsettings" => "unity", _ => null }
                : key switch
                {
                    "package.json" => "node", "cargo.toml" => "rust",
                    "pyproject.toml" or "requirements.txt" or "setup.py" or "pipfile" => "python",
                    "dockerfile" or "compose.yaml" or "compose.yml" or "docker-compose.yml" or "docker-compose.yaml" => "docker",
                    "go.mod" => "go", ".git" => "git", "composer.json" => "php", "gemfile" => "ruby",
                    "pubspec.yaml" => "flutter", "pom.xml" or "build.gradle" or "build.gradle.kts" => "java",
                    "cmakelists.txt" => "cmake",
                    _ => Path.GetExtension(key) is ".sln" or ".slnx" or ".csproj" or ".fsproj" or ".vbproj" ? "dotnet" : null
                };
            if (type != null) found.Add(type);
        }
        return found;
    }

    public static Design? FirstStyle(IReadOnlyList<Rule> rules, string folder, int depth)
    {
        HashSet<string>? projects = null;
        string? category = null;
        foreach (var rule in rules)
        {
            bool match = rule.Kind switch
            {
                MatchKind.Project => (projects ??= DetectProjects(folder)).Contains(rule.Value),
                MatchKind.Category => (category ??= Category(folder)).Equals(rule.Value, StringComparison.OrdinalIgnoreCase),
                _ => rule.Matches(folder, depth)
            };
            if (match) return rule.Style;
        }
        return null;
    }

    private static IEnumerable<string> Files(string folder) => Directory.EnumerateFiles(folder, "*", new EnumerationOptions
    {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline,
        IgnoreInaccessible = false
    }).Take(2000);
    public static string Category(string folder)
    {
        if (Directory.EnumerateDirectories(folder, ".git", new EnumerationOptions
            { AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline, IgnoreInaccessible = false }).Any()) return "git";
        var n = Path.GetFileName(folder).ToLowerInvariant();
        if (n.Contains("factur") || n.Contains("invoice")) return "finance";
        if (n is "docs" or "documents" or "documentos") return "docs";
        if (n is "photos" or "fotos" or "pictures" or "imágenes" or "imagenes" or "dcim") return "photos";
        if (n is "music" or "música" or "musica" or "audio") return "music";
        bool projectName = n is "projects" or "proyectos" or "repos" or "src";
        if (n is "downloads" or "descargas") return "downloads";
        if (n is "video" or "videos" or "vídeos" or "movies" or "películas") return "video";
        if (n is "backups" or "backup" or "copias de seguridad") return "backup";
        var kinds = Files(folder).Select(p => Path.GetExtension(p).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" or ".png" or ".heic" or ".raw" => "photos",
            ".md" or ".pdf" or ".txt" or ".docx" => "docs",
            ".mp4" or ".avi" or ".mkv" or ".mov" => "video",
            ".mp3" or ".flac" or ".wav" => "music",
            ".xlsx" or ".ods" => "finance",
            ".cs" or ".py" or ".js" or ".cpp" => "code",
            _ => ""
        });
        return kinds.Where(s => s != "").GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? (projectName ? "code" : "other");
    }
}
