using Studio.Updates;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Studio.Core.Tests;

public sealed class UpdateTests
{
    const string Repo = "https://github.com/sleepyyhctrr/cromaleta/releases";
    static string Release(byte[] bytes) => JsonSerializer.Serialize(new
    {
        tag_name = "v1.2.3", draft = false, prerelease = false, html_url = Repo + "/tag/v1.2.3",
        assets = new[] { new
        {
            name = "Cromaleta-1.2.3-win-x64-Portable.zip", size = bytes.Length, state = "uploaded",
            digest = "sha256:" + Convert.ToHexString(SHA256.HashData(bytes)),
            browser_download_url = Repo + "/download/v1.2.3/Cromaleta-1.2.3-win-x64-Portable.zip"
        }}
    });
    sealed class Fake(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(respond(request.RequestUri!));
        }
    }

    [Theory]
    [InlineData("v0.3.1", true)]
    [InlineData("v0.3.0", false)]
    [InlineData("v0.3.1-beta.1", false)]
    [InlineData("v0.99.0/../x", false)]
    [InlineData("v01.0.0", false)]
    [InlineData("v1.2.0", true)]
    public void StableOnly(string version, bool expected) =>
        Assert.Equal(expected, UpdateChecker.IsNewerVersion("0.3.0", version));

    [Theory]
    [InlineData("github.com/", "github.com.example.invalid/")]
    [InlineData("https://", "http://")]
    [InlineData("sleepyyhctrr", "other")]
    [InlineData("sha256:", "sha1:")]
    [InlineData("download/v1.2.3", "download/v0.1.0")]
    [InlineData("\"prerelease\":false", "\"prerelease\":true")]
    [InlineData("\"draft\":false", "\"draft\":true")]
    public void BadReleaseIsRejected(string from, string to)
    {
        var json = Release([1, 2, 3]).Replace(from, to);
        Assert.Throws<InvalidDataException>(() => UpdateChecker.ParseRelease(json, "0.3.0"));
    }

    [Fact]
    public async Task MetadataAndDownloadAreBoundToOfficialAsset()
    {
        byte[] bytes = [1, 2, 3, 4, 5];
        var json = Release(bytes);
        using var client = new HttpClient(new Fake(url => url.Host switch
        {
            "api.github.com" => new(HttpStatusCode.OK) { Content = new StringContent(json) },
            "github.com" => new(HttpStatusCode.Found) { Headers = { Location = new("https://release-assets.githubusercontent.com/package") } },
            "release-assets.githubusercontent.com" => new(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) },
            _ => throw new InvalidOperationException()
        }));
        var checker = new UpdateChecker(client);
        var token = TestContext.Current.CancellationToken;
        var info = await checker.CheckAsync(token);
        using var output = new MemoryStream();
        await checker.Download(info, output, null, token);
        Assert.Equal(bytes, output.ToArray());
        bytes[0] = 9;
        await Assert.ThrowsAsync<InvalidDataException>(() => checker.Download(info, Stream.Null, null, token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checker.Download(info, Stream.Null, null, new CancellationToken(true)));
    }

    [Theory]
    [InlineData("http://release-assets.githubusercontent.com/download")]
    [InlineData("https://evil.example/")]
    [InlineData("https://objects.githubusercontent.com.evil.example/file")]
    [InlineData("https://someone@objects.githubusercontent.com/file")]
    [InlineData("https://objects.githubusercontent.com:8080/path")]
    public void RejectsUntrustedRedirects(string url) => Assert.False(UpdateChecker.TrustedRedirect(new(url)));

    [Theory]
    [InlineData("../outside.dll")]
    [InlineData("/absolute")]
    [InlineData("es/../file")]
    [InlineData("es\\file")]
    [InlineData("C:/name")]
    [InlineData("test.txt:stream")]
    [InlineData("con.txt")]
    [InlineData("COM1.exe")]
    [InlineData("Uninstall.exe")]
    [InlineData("portable.flag")]
    [InlineData("data/library.json")]
    [InlineData("foo.")]
    public void ZipRejectsUnownedTargets(string name) =>
        Assert.Throws<InvalidDataException>(() => VersionStore.Relative(name));

    [Fact]
    public void NoOverwriteOfCaseAliasesOrExistingFiles()
    {
        var root = Directory.CreateTempSubdirectory("Cromaleta-update-test-");
        try
        {
            using var zip = new MemoryStream();
            using (var z = new ZipArchive(zip, ZipArchiveMode.Create, true))
                foreach (string key in new[] { "app.dll", "APP.DLL" })
                {
                    using var s = z.CreateEntry(key).Open();
                    s.Write(Encoding.UTF8.GetBytes(key));
                }
            zip.Position = 0;
            Assert.Throws<InvalidDataException>(() => VersionStore.Extract(zip, root.FullName, new(), TestContext.Current.CancellationToken));
            Assert.Equal("app.dll", File.ReadAllText(Path.Combine(root.FullName, "app.dll")));
            zip.Position = 0;
            Assert.Throws<IOException>(() => VersionStore.Extract(zip, root.FullName, new(), TestContext.Current.CancellationToken));
        }
        finally
        {
            File.Delete(Path.Combine(root.FullName, "app.dll"));
            root.Delete();
        }
    }
}
