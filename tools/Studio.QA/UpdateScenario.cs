using Studio.Updates;
using Studio.Core;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

internal static class UpdateScenario
{
    internal sealed class Feed(string tag, byte[] bytes, string notes = "", ECDsa? signer = null) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string web = "https://github.com/sleepyyhctrr/cromaleta/releases";
            var name = UpdateChecker.Name(tag);
            var info = new
            {
                tag_name = tag, draft = false, prerelease = false, html_url = web + "/tag/" + tag, body = notes,
                assets = new[] { new
                {
                    name, size = bytes.Length, state = "uploaded",
                    digest = "sha256:" + Convert.ToHexString(SHA256.HashData(bytes)),
                    browser_download_url = web + "/download/" + tag + "/" + name
                }}
            };
            HttpContent payload = request.RequestUri!.Host == "api.github.com"
                ? new StringContent(JsonSerializer.Serialize(info)) : new ByteArrayContent(File(request.RequestUri.AbsolutePath, name));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = payload });
        }

        // The same three files a signed release has: the package, its manifest and the signature.
        byte[] File(string path, string name)
        {
            if (signer == null || !path.Contains("/SHA256SUMS.txt")) return bytes;
            var sums = System.Text.Encoding.ASCII.GetBytes(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() + "  " + name + "\n");
            return path.EndsWith(".sig") ? signer.SignData(sums, HashAlgorithmName.SHA256) : sums;
        }
    }

    internal static async Task Test(string folder, string archive, string tag)
    {
        // Test-Update.ps1 owns the isolated install and archive. Refuse non-laboratory paths.
        string parent = Path.GetDirectoryName(Path.GetFullPath(folder))!;
        if (!parent.StartsWith(Path.Combine(Path.GetTempPath(), "Cromaleta-update-lab-"), StringComparison.OrdinalIgnoreCase)
            || Path.GetDirectoryName(Path.GetFullPath(archive)) != parent ||
            !File.Exists(Path.Combine(parent, "lab.marker"))) throw new IOException("Lab required");
        string data = Directory.CreateDirectory(Path.Combine(folder, "data")).FullName;
        File.WriteAllText(Path.Combine(folder, "portable.flag"), "");
        File.WriteAllText(Path.Combine(data, "example.txt"), "keep");
        var bytes = await File.ReadAllBytesAsync(archive);
        // A laboratory key, never the owner's: the shipped one must reject this same release.
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var client = new HttpClient(new Feed(tag, bytes, "", signer));
        var checker = new UpdateChecker(client) { SigningKey = signer.ExportSubjectPublicKeyInfoPem() };
        var store = new VersionStore(folder, checker);
        var token = new CancellationTokenSource(TimeSpan.FromMinutes(2)).Token;
        var release = await checker.CheckAsync(token);
        async Task<string> Run(string exe, string arg)
        {
            using var p = Process.Start(new ProcessStartInfo(Path.Combine(folder, exe), arg)
                { WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
            await p.WaitForExitAsync(token);
            if (p.ExitCode != 0) throw new Exception(exe + " failed");
            return (await p.StandardOutput.ReadToEndAsync(token)).Trim();
        }
        var original = await Run("cromactl.exe", "--version");
        if (original != UpdateChecker.CurrentVersion) throw new Exception("Unexpected base " + original);
        try { await new VersionStore(folder, new UpdateChecker(client)).Install(release, null, token, false); throw new Exception("Foreign signature"); }
        catch (InvalidDataException) { }
        bytes[0] ^= 1;
        try { await store.Install(release, null, token, false); throw new Exception("Tampered package"); }
        catch (InvalidDataException) { }
        bytes[0] ^= 1;
        if (await Run("cromactl.exe", "--version") != original) throw new Exception("Changed after failure");
        await store.Install(release, null, token, false);
        if ("v" + await Run("cromactl.exe", "--version") != tag || store.PreviousVersion() != original)
            throw new Exception("Switch did not reach the new release");
        await Run("Cromaleta.exe", "--smoke-test");
        var slot = Directory.EnumerateDirectories(Path.Combine(folder, Installation.Versions)).Single();
        if (Installation.FindRoot(slot) != folder || Journal.ResolveDefaultRoot(Installation.FindRoot(slot), "") != data)
            throw new Exception("Portable data location");
        await store.Rollback(token, false);
        if (await Run("cromactl.exe", "--version") != original) throw new Exception("Rollback failed");
        await store.Install(release, null, token, false);
        if ("v" + await Run("cromactl.exe", "--version") != tag || File.ReadAllText(Path.Combine(data, "example.txt")) != "keep")
            throw new Exception("Reinstall");
        Console.WriteLine($"OK · rejected tampered download, {original} → {tag} → {original} → {tag}, GUI, CLI and portable data");
    }
}
