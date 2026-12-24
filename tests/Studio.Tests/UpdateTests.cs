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
        // The shipped key is mandatory: this unsigned release must not get through.
        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            var shipped = new UpdateChecker(client);
            await shipped.Download(await shipped.CheckAsync(TestContext.Current.CancellationToken), Stream.Null, null, TestContext.Current.CancellationToken);
        });
        // Without a key, only the transport and the digest are under test here.
        var checker = new UpdateChecker(client) { SigningKey = "" };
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

    [Fact]
    public void ShippedKeyIsAValidP256KeyAndSignaturesAreMandatory()
    {
        Assert.True(ReleaseSigning.Required);
        using var key = ECDsa.Create();
        key.ImportFromPem(ReleaseSigning.PublicKeyPem);
        Assert.Equal("1.2.840.10045.3.1.7", key.ExportParameters(false).Curve.Oid.Value);
        Assert.Null(key.ExportParameters(false).D);
        // A manifest signed with any other key must be rejected by the shipped one.
        string pem = EphemeralKey(out var other);
        using (other)
        {
            byte[] sums = Sums(new string('a', 64), "Cromaleta-1.2.3-win-x64-Portable.zip");
            byte[] signature = other.SignData(sums, HashAlgorithmName.SHA256);
            Assert.True(ReleaseSigning.Verify(sums, signature, pem));
            Assert.False(ReleaseSigning.Verify(sums, signature, ReleaseSigning.PublicKeyPem));
        }
    }

    static string EphemeralKey(out ECDsa signer)
    {
        signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return "-----BEGIN PUBLIC KEY-----\n" +
            Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo(), Base64FormattingOptions.InsertLineBreaks) +
            "\n-----END PUBLIC KEY-----";
    }

    static byte[] Sums(string digest, string name) =>
        Encoding.ASCII.GetBytes($"{digest.ToLowerInvariant()}  {name}\n");

    [Fact]
    public void EphemeralSignatureVerifiesAndTamperingDoesNot()
    {
        string pem = EphemeralKey(out var signer);
        using (signer)
        {
            byte[] sums = Sums(new string('a', 64), "Cromaleta-1.2.3-win-x64-Portable.zip");
            byte[] signature = signer.SignData(sums, HashAlgorithmName.SHA256);
            Assert.True(ReleaseSigning.Verify(sums, signature, pem));
            Assert.True(ReleaseSigning.SumsCover(sums, "Cromaleta-1.2.3-win-x64-Portable.zip", new string('A', 64)));
            // The signature file is r||s. Accepting DER as well would be a silent format change.
            Assert.Equal(64, signature.Length);
            Assert.False(ReleaseSigning.Verify(sums, signer.SignData(sums, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence), pem));
            byte[] broken = (byte[])signature.Clone();
            broken[0] ^= 1;
            Assert.False(ReleaseSigning.Verify(sums, broken, pem));
            string otherPem = EphemeralKey(out var other);
            using (other) Assert.False(ReleaseSigning.Verify(sums, signature, otherPem));
        }
    }

    [Fact]
    public async Task SignedDownloadAcceptsAManifestThatCoversThePackage()
    {
        byte[] bytes = [1, 2, 3, 4, 5];
        string json = Release(bytes);
        string digest = Convert.ToHexString(SHA256.HashData(bytes));
        byte[] sums = Sums(digest, "Cromaleta-1.2.3-win-x64-Portable.zip");
        string pem = EphemeralKey(out var signer);
        using (signer)
        {
            byte[] signature = signer.SignData(sums, HashAlgorithmName.SHA256);
            using var client = new HttpClient(new SignedFeed(json, bytes, sums, signature));
            var checker = new UpdateChecker(client) { SigningKey = pem };
            var token = TestContext.Current.CancellationToken;
            var info = await checker.CheckAsync(token);
            using var output = new MemoryStream();
            await checker.Download(info, output, null, token);
            Assert.Equal(bytes, output.ToArray());
        }
    }

    [Theory]
    [InlineData(true, false, true)]    // no signature at all
    [InlineData(false, true, true)]    // signature over different bytes
    [InlineData(true, true, false)]    // manifest covers another digest
    public async Task UnsignedOrMismatchedReleasesAreRejected(bool serveSig, bool validSig, bool coverDigest)
    {
        byte[] bytes = [1, 2, 3, 4, 5];
        string json = Release(bytes);
        string digest = Convert.ToHexString(SHA256.HashData(bytes));
        byte[] sums = Sums(coverDigest ? digest : new string('b', 64), "Cromaleta-1.2.3-win-x64-Portable.zip");
        string pem = EphemeralKey(out var signer);
        byte[] signature;
        using (signer)
            signature = signer.SignData(validSig ? sums : Sums(new string('c', 64), "other.zip"), HashAlgorithmName.SHA256);
        using var client = new HttpClient(new SignedFeed(json, bytes, sums, serveSig ? signature : null));
        var checker = new UpdateChecker(client) { SigningKey = pem };
        var info = await checker.CheckAsync(TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(
            () => checker.Download(info, Stream.Null, null, TestContext.Current.CancellationToken));
    }

    // Serves the release metadata, the package, and the signed manifest like the real
    // release download, with one optional redirect per asset.
    sealed class SignedFeed(string json, byte[] bytes, byte[] sums, byte[]? signature) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string path = request.RequestUri!.AbsolutePath;
            HttpResponseMessage response = path switch
            {
                "/repos/sleepyyhctrr/cromaleta/releases/latest" =>
                    new(HttpStatusCode.OK) { Content = new StringContent(json) },
                not null when path.EndsWith("/SHA256SUMS.txt", StringComparison.Ordinal) =>
                    new(HttpStatusCode.Found) { Headers = { Location = new("https://release-assets.githubusercontent.com/sums") } },
                not null when path.EndsWith("/SHA256SUMS.txt.sig", StringComparison.Ordinal) =>
                    new(HttpStatusCode.Found)
                    {
                        Headers = { Location = new(signature == null ? "https://release-assets.githubusercontent.com/missing" : "https://release-assets.githubusercontent.com/sig") }
                    },
                "/sleepyyhctrr/cromaleta/releases/download/v1.2.3/Cromaleta-1.2.3-win-x64-Portable.zip" =>
                    new(HttpStatusCode.Found) { Headers = { Location = new("https://release-assets.githubusercontent.com/package") } },
                "/sums" => new(HttpStatusCode.OK) { Content = new ByteArrayContent(sums) },
                "/sig" => new(HttpStatusCode.OK) { Content = new ByteArrayContent(signature!) },
                "/package" => new(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) },
                _ => new(HttpStatusCode.NotFound)
            };
            return Task.FromResult(response);
        }
    }
}
