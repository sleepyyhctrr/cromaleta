using System.Diagnostics;
using System.Text.Json;
using Studio.Core;

namespace Studio.Updates;

/// <summary>Updates an AppImage in place. The new file is verified and started once before it takes the name,
/// and the old one stays beside it for the return. Packages from a distribution are left to their manager.</summary>
internal sealed class AppImageStore(string image, string statePath, UpdateChecker checker)
{
    internal sealed record Saved(string Version, string Digest);
    string Previous => image + ".previous";

    internal static AppImageStore? Local
    {
        get
        {
            if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("APPIMAGE") is not { Length: > 0 } path || !Path.IsPathFullyQualified(path)) return null;
            var file = new FileInfo(path);
            // A link may belong to an AppImage manager. Replacing its target would confuse it.
            if (!file.Exists || file.LinkTarget != null) return null;
            return new(path, Path.Combine(Journal.DefaultRoot, "appimage.state"), new UpdateChecker());
        }
    }

    static string Digest(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s)); }
    Saved? Read()
    {
        try { return File.Exists(statePath) && File.Exists(Previous) ? JsonSerializer.Deserialize<Saved>(File.ReadAllBytes(statePath)) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
    public string? PreviousVersion() => Read()?.Version;

    static Process Start(string path, params string[] arguments)
    {
        var start = new ProcessStartInfo(path) { UseShellExecute = false };
        // The new process must not inherit the mount of the running one.
        foreach (var name in new[] { "APPIMAGE", "APPDIR", "ARGV0", "OWD" }) start.Environment.Remove(name);
        foreach (var a in arguments) start.ArgumentList.Add(a);
        return Process.Start(start) ?? throw new IOException("Start");
    }
    internal Func<string, CancellationToken, Task<int>> Probe { get; init; } = async (path, token) =>
    {
        using var smoke = Start(path, "--smoke-test");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(45));
        try { await smoke.WaitForExitAsync(limit.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) { if (!smoke.HasExited) smoke.Kill(true); throw; }
        return smoke.ExitCode;
    };
    internal Action<string> Restart { get; init; } = path => Start(path, "--updated").Dispose();

    // Two updates at once would mix their copies.
    FileStream Gate() => new(statePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    // The program keeps its name at every moment: the old one is copied first, and one rename puts the new one in place.
    void Keep()
    {
        string copy = $"{image}.{Guid.NewGuid():N}.copy";
        try { File.Copy(image, copy); File.Move(copy, Previous, true); }
        finally { File.Delete(copy); }
    }

    public async Task Install(ReleaseInfo release, IProgress<double>? progress, CancellationToken token)
    {
        if (!release.IsNewer) throw new InvalidOperationException("Stale release");
        using var gate = Gate();
        string incoming = $"{image}.{Guid.NewGuid():N}.new";
        try
        {
            await using (var file = new FileStream(incoming, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.Asynchronous))
            {
                await checker.Download(release, file, progress, token).ConfigureAwait(false);
                file.Flush(true);
            }
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(incoming, File.GetUnixFileMode(image) | UnixFileMode.UserExecute);
            progress?.Report(.9);
            if (await Probe(incoming, token).ConfigureAwait(false) != 0) throw new InvalidDataException("Startup test");
            token.ThrowIfCancellationRequested();
            var saved = new Saved(UpdateChecker.CurrentVersion, Digest(image));
            Keep();
            Journal.Atomic(statePath, JsonSerializer.SerializeToUtf8Bytes(saved), true);
            File.Move(incoming, image, true);
            progress?.Report(1);
        }
        finally { File.Delete(incoming); }
        Restart(image);
    }

    public async Task Rollback(CancellationToken token)
    {
        using var gate = Gate();
        var saved = Read() ?? throw new InvalidOperationException();
        if (Digest(Previous) != saved.Digest) throw new InvalidDataException("Previous version changed");
        if (await Probe(Previous, token).ConfigureAwait(false) != 0) throw new InvalidDataException("Startup test");
        var next = new Saved(UpdateChecker.CurrentVersion, Digest(image));
        string back = $"{image}.{Guid.NewGuid():N}.back";
        try
        {
            File.Copy(Previous, back);
            Keep();
            Journal.Atomic(statePath, JsonSerializer.SerializeToUtf8Bytes(next), true);
            File.Move(back, image, true);
        }
        finally { File.Delete(back); }
        Restart(image);
    }
}
