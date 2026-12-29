using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Studio.Updates;

public sealed record ReleaseAsset(string Url, long Size, string Digest);
public sealed record ReleaseInfo(string Tag, string Notes, bool IsNewer, ReleaseAsset? Asset);

public sealed partial class UpdateChecker
{
    const string Repository = "sleepyyhctrr/cromaleta";
    const string Web = "https://github.com/" + Repository + "/releases";
    const string Latest = "https://api.github.com/repos/" + Repository + "/releases/latest";
    const long MaxDownload = 180L * 1024 * 1024;
    public static string CurrentVersion => typeof(UpdateChecker).Assembly.GetName().Version!.ToString(3);
    static readonly HttpClient Shared = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false
    }) { Timeout = Timeout.InfiniteTimeSpan };
    readonly HttpClient http;
    public UpdateChecker() : this(Shared) { }
    internal UpdateChecker(HttpClient client) => http = client;
    // Release authenticity key. Empty keeps the unsigned behavior of current releases;
    // tests inject an ephemeral key to exercise the signed path.
    internal string SigningKey { get; init; } = ReleaseSigning.PublicKeyPem;

    [GeneratedRegex(@"^v?(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Stable();
    internal static Version VersionOf(string s) => Stable().IsMatch(s) && Version.TryParse(s.TrimStart('v'), out var v)
        ? v : throw new InvalidDataException("Release version");
    public static bool IsNewerVersion(string current, string candidate)
        => Stable().IsMatch(candidate) && Stable().IsMatch(current) && VersionOf(candidate) > VersionOf(current);

    internal static string Name(string tag) => $"Cromaleta-{VersionOf(tag)}-" + Package;
    static string Arch => System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";
    static string Package { get; } = OperatingSystem.IsLinux() ? $"linux-{Arch}.AppImage" : OperatingSystem.IsMacOS() ? $"macos-{Arch}.zip" : "win-x64-Portable.zip";
    static string AssetUrl(string tag) => $"{Web}/download/{tag}/{Name(tag)}";
    static void CheckAsset(string tag, ReleaseAsset asset)
    {
        if (tag != "v" + VersionOf(tag) || asset.Url != AssetUrl(tag) || asset.Size is < 1 or > MaxDownload ||
            asset.Digest.Length != 64 || !asset.Digest.All(char.IsAsciiHexDigit))
            throw new InvalidDataException("Release asset");
    }

    public static ReleaseInfo ParseRelease(string json, string currentVersion)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string tag = root.GetProperty("tag_name").GetString() ?? "";
        if (tag != "v" + VersionOf(tag) || root.GetProperty("html_url").GetString() != $"{Web}/tag/{tag}" ||
            root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean())
            throw new InvalidDataException("Unexpected release");
        string notes = root.TryGetProperty("body", out var b) ? b.GetString()?.Trim() ?? "" : "";
        if (notes.Length > 1800) notes = notes[..1800] + "…";
        ReleaseAsset? asset = null;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
        {
            if (a.GetProperty("name").GetString() != Name(tag)) continue;
            if (asset != null || a.GetProperty("state").GetString() != "uploaded") throw new InvalidDataException("Ambiguous asset");
            string digest = a.GetProperty("digest").GetString() ?? "";
            if (!digest.StartsWith("sha256:", StringComparison.Ordinal)) throw new InvalidDataException("SHA-256");
            asset = new(a.GetProperty("browser_download_url").GetString() ?? "", a.GetProperty("size").GetInt64(), digest[7..]);
            CheckAsset(tag, asset);
        }
        return new(tag, notes, IsNewerVersion(currentVersion, tag), asset);
    }

    async Task<HttpResponseMessage> Get(Uri url, bool asset, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("Cromaleta");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(asset ? "application/octet-stream" : "application/vnd.github+json"));
        return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
    }

    public async Task<ReleaseInfo> CheckAsync(CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using var response = await Get(new(Latest), false, timeout.Token).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK) throw new HttpRequestException("Release metadata");
        await response.Content.LoadIntoBufferAsync(256 * 1024, timeout.Token).ConfigureAwait(false);
        var json = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false));
        return ParseRelease(json, CurrentVersion);
    }

    internal static bool TrustedRedirect(Uri uri) => uri.IsAbsoluteUri && uri.Scheme == "https" && uri.IsDefaultPort &&
        uri.UserInfo == "" && uri.Fragment == "" && uri.IdnHost is ("release-assets.githubusercontent.com" or "objects.githubusercontent.com");

    internal async Task Download(ReleaseInfo release, Stream output, IProgress<double>? progress, CancellationToken token)
    {
        var asset = release.Asset ?? throw new InvalidDataException("Missing package");
        CheckAsset(release.Tag, asset);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(8));
        token = timeout.Token;
        using var response = await Asset(new(asset.Url), token).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength is long length && length != asset.Size)
            throw new InvalidDataException("Release length");
        await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[81920];
        long total = 0;
        int n, percent = 0;
        while ((n = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            total += n;
            if (total > asset.Size) throw new InvalidDataException("Package size");
            hash.AppendData(buffer, 0, n);
            await output.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
            if (total * 100 / asset.Size > percent)
            {
                percent = (int)(total * 100 / asset.Size);
                progress?.Report(percent * .008);
            }
        }
        byte[] digest = hash.GetHashAndReset();
        if (total != asset.Size || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(asset.Digest), digest))
            throw new InvalidDataException("SHA-256");
        // A filled key makes the signed checksums manifest mandatory, independently of
        // the transport: the signature must verify and cover this exact package.
        if (SigningKey.Length > 0) await VerifyManifest(release, asset, Convert.ToHexString(digest), token).ConfigureAwait(false);
    }

    // One optional redirect to the trusted release-asset hosts, like the real downloads.
    // The returned response belongs to the caller; the first hop is only kept on redirects.
    async Task<HttpResponseMessage> Asset(Uri url, CancellationToken token)
    {
        var first = await Get(url, true, token).ConfigureAwait(false);
        if (first.StatusCode is not (HttpStatusCode.Found or HttpStatusCode.MovedPermanently or HttpStatusCode.TemporaryRedirect)) return first;
        using (first)
        {
            var redirect = first.Headers.Location;
            if (redirect == null || !TrustedRedirect(redirect)) throw new InvalidDataException("Release redirect");
            return await Get(redirect, true, token).ConfigureAwait(false);
        }
    }

    async Task VerifyManifest(ReleaseInfo release, ReleaseAsset asset, string digestHex, CancellationToken token)
    {
        string folder = $"{Web}/download/{release.Tag}/";
        byte[] sums = await ReleaseFile(new Uri(folder + "SHA256SUMS.txt"), 256 * 1024, token).ConfigureAwait(false);
        byte[] signature;
        try { signature = await ReleaseFile(new Uri(folder + "SHA256SUMS.txt.sig"), 1024, token).ConfigureAwait(false); }
        catch (HttpRequestException) { throw new InvalidDataException("Unsigned release"); }
        if (!ReleaseSigning.Verify(sums, signature, SigningKey) ||
            !ReleaseSigning.SumsCover(sums, Name(release.Tag), digestHex))
            throw new InvalidDataException("Release signature");
    }

    async Task<byte[]> ReleaseFile(Uri url, int max, CancellationToken token)
    {
        using var response = await Asset(url, token).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException("Release signature");
        await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var bounded = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            if (bounded.Length + n > max) throw new InvalidDataException("Release signature");
            await bounded.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
        }
        return bounded.ToArray();
    }
}
