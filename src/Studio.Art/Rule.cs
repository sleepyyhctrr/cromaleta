using System.IO;
using System.IO.Enumeration;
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
        if (Kind == MatchKind.Pattern)
            // What cannot run in linear time (lookarounds, backreferences, huge repetitions) is a wrong value, not a failure of the program.
            try { _ = Pattern(); } catch (NotSupportedException ex) { throw new ArgumentException(ex.Message, ex); }
        if (Kind == MatchKind.Depth && (!int.TryParse(Value, out var n) || n < 0)) throw new FormatException("0 ... 255");
        Style.Validate();
        return this;
    }
    // Key by instance. A record copied with a different expression gets a new compiled pattern.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Rule, Regex> Patterns = new();
    // The first match also builds the automaton, which later folders reuse. A tenth of a second was not enough for some ordinary patterns.
    private Regex Pattern() => Patterns.GetValue(this, static rule => new Regex(rule.Value,
        RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)));

    public bool Matches(string folder, int depth)
    {
        var name = Path.GetFileName(folder);
        var ic = StringComparison.OrdinalIgnoreCase;
        return Kind switch
        {
            MatchKind.Name => name.Equals(Value, ic),
            MatchKind.Pattern => MatchesPattern(name),
            MatchKind.Location => Inside(folder, Value),
            MatchKind.Depth => depth == int.Parse(Value),
            MatchKind.Content => Extensions(folder).Contains("." + Value.TrimStart('.'), StringComparer.OrdinalIgnoreCase),
            MatchKind.Project => DetectProjects(folder).Contains(Value),
            MatchKind.Category => Category(folder).Equals(Value, ic),
            _ => false
        };
    }

    // An expression too slow to answer does not match: one rule must not stop the others.
    private bool MatchesPattern(string name)
    {
        try { return Pattern().IsMatch(name); }
        catch (RegexMatchTimeoutException) { return false; }
    }

    // A place that is not a whole path means nothing: it would depend on where the program was started.
    static bool Inside(string folder, string place) => Path.IsPathFullyQualified(place) && Path.IsPathFullyQualified(folder)
        && Whole(folder).StartsWith(Whole(place), Studio.Core.FolderPaths.Comparison);
    static string Whole(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)) is var clean && Path.EndsInDirectorySeparator(clean)
        ? clean : clean + Path.DirectorySeparatorChar;

    public static readonly string[] Projects =
        ["node", "rust", "python", "dotnet", "docker", "obsidian", "git", "go", "java", "php", "ruby", "flutter", "cmake", "unity"];
    static readonly EnumerationOptions LocalEntries = new()
    {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline, IgnoreInaccessible = false
    };

    public static HashSet<string> DetectProjects(string folder)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var markers = new FileSystemEnumerable<string?>(folder, static (ref FileSystemEntry entry) =>
        {
            string key = entry.FileName.ToString().ToLowerInvariant();
            return entry.IsDirectory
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
        }, LocalEntries);
        foreach (var type in markers.Take(10000))
            if (type != null) found.Add(type);
        return found;
    }

    public static Design? FirstStyle(IReadOnlyList<Rule> rules, string folder, int depth)
    {
        HashSet<string>? projects = null;
        HashSet<string>? extensions = null;
        string? category = null;
        foreach (var rule in rules)
        {
            bool match = rule.Kind switch
            {
                MatchKind.Project => (projects ??= DetectProjects(folder)).Contains(rule.Value),
                MatchKind.Content => HasExtension("." + rule.Value.TrimStart('.')),
                MatchKind.Category => (category ??= Category(folder)).Equals(rule.Value, StringComparison.OrdinalIgnoreCase),
                _ => rule.Matches(folder, depth)
            };
            if (match) return rule.Style;
        }
        return null;

        // A hit ends evaluation immediately. Only a miss needs a complete index for later
        // rules, scoped to this call so the next preview observes any file changes.
        bool HasExtension(string wanted)
        {
            if (extensions != null) return extensions.Contains(wanted);
            extensions = new(StringComparer.OrdinalIgnoreCase);
            foreach (var extension in Extensions(folder))
            {
                if (extension.Equals(wanted, StringComparison.OrdinalIgnoreCase)) return true;
                extensions.Add(extension);
            }
            return false;
        }
    }

    private static IEnumerable<string> Extensions(string folder) => new FileSystemEnumerable<string>(
        folder, static (ref FileSystemEntry entry) => Path.GetExtension(entry.FileName).ToString(), LocalEntries)
    {
        ShouldIncludePredicate = static (ref FileSystemEntry entry) => !entry.IsDirectory
    }.Take(2000);
    public static string Category(string folder)
    {
        if (Directory.EnumerateDirectories(folder, ".git", LocalEntries).Any()) return "git";
        var n = Path.GetFileName(folder).ToLowerInvariant();
        if (n.Contains("factur") || n.Contains("invoice")) return "finance";
        if (n is "docs" or "documents" or "documentos") return "docs";
        if (n is "photos" or "fotos" or "pictures" or "imágenes" or "imagenes" or "dcim") return "photos";
        if (n is "music" or "música" or "musica" or "audio") return "music";
        bool projectName = n is "projects" or "proyectos" or "repos" or "src";
        if (n is "downloads" or "descargas") return "downloads";
        if (n is "video" or "videos" or "vídeos" or "movies" or "películas") return "video";
        if (n is "backups" or "backup" or "copias de seguridad") return "backup";
        var kinds = Extensions(folder).Select(ext => ext.ToLowerInvariant() switch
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
