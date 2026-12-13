using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Studio.App;

public sealed record ReleaseInfo(string Tag, string Name, string Url, string Notes, bool IsNewer);

public static partial class UpdateChecker
{
    public const string DefaultRepository = "sleepyyhctrr/cromaleta";
    private const int MaxResponseBytes = 256 * 1024;

    private static readonly HttpClient Http = CreateClient();

    public static string CurrentVersion { get; } = ReadCurrentVersion();

    private static string ReadCurrentVersion()
    {
        var raw = typeof(UpdateChecker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(UpdateChecker).Assembly.GetName().Version?.ToString(3)
            ?? "0.2.0";
        int plus = raw.IndexOf('+');
        return plus > 0 ? raw[..plus] : raw;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"Cromaleta/{ReadCurrentVersion()}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    [GeneratedRegex(@"\A[a-zA-Z0-9_-]+/[a-zA-Z0-9_.-]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex RepoPattern();

    public static bool IsValidRepo(string? repo) => !string.IsNullOrWhiteSpace(repo) && RepoPattern().IsMatch(repo);

    public static bool TryParseSemVer(string raw, out int major, out int minor, out int patch, out bool preRelease)
    {
        major = minor = patch = 0;
        preRelease = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var text = raw.Trim();
        if (text.StartsWith('v') || text.StartsWith('V')) text = text[1..];
        int plus = text.IndexOf('+');
        if (plus >= 0) text = text[..plus];
        int dash = text.IndexOf('-');
        if (dash >= 0)
        {
            preRelease = true;
            text = text[..dash];
        }
        var parts = text.Split('.');
        if (parts.Length is < 2 or > 3) return false;
        if (!int.TryParse(parts[0], out major) || major < 0) return false;
        if (!int.TryParse(parts[1], out minor) || minor < 0) return false;
        if (parts.Length == 3 && (!int.TryParse(parts[2], out patch) || patch < 0)) return false;
        return true;
    }

    public static bool IsNewerVersion(string current, string candidate)
    {
        if (!TryParseSemVer(current, out int cMaj, out int cMin, out int cPat, out bool cPre) ||
            !TryParseSemVer(candidate, out int lMaj, out int lMin, out int lPat, out bool lPre))
            return false;
        if (lMaj != cMaj) return lMaj > cMaj;
        if (lMin != cMin) return lMin > cMin;
        if (lPat != cPat) return lPat > cPat;
        return cPre && !lPre;
    }

    public static ReleaseInfo ParseRelease(string json, string repo, string currentVersion)
    {
        if (!IsValidRepo(repo)) throw new FormatException("owner/repo");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        string name = root.TryGetProperty("name", out var n) && !string.IsNullOrWhiteSpace(n.GetString()) ? n.GetString()! : tag;
        string url = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? "" : "";
        string body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
        if (string.IsNullOrWhiteSpace(tag)) throw new InvalidDataException("Missing tag_name");
        string expectedPrefix = $"https://github.com/{repo}/releases/";
        if (!url.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unexpected release URL");
        string notes = body.Trim();
        if (notes.Length > 800) notes = notes[..800].TrimEnd() + "…";
        return new ReleaseInfo(tag, name, url, notes, IsNewerVersion(currentVersion, tag));
    }

    public static async Task<ReleaseInfo> CheckAsync(string repo, CancellationToken token = default)
    {
        if (!IsValidRepo(repo)) throw new FormatException("owner/repo");
        using var response = await Http.GetAsync($"https://api.github.com/repos/{repo}/releases/latest", HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaxResponseBytes)
            throw new InvalidDataException("Response too large");
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        using var ms = new MemoryStream();
        byte[] buf = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(buf, token)) > 0)
        {
            if (ms.Length + read > MaxResponseBytes) throw new InvalidDataException("Response too large");
            ms.Write(buf, 0, read);
        }
        string json = System.Text.Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
        return ParseRelease(json, repo, CurrentVersion);
    }
}
