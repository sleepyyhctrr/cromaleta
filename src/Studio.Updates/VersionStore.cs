using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Studio.Core;

namespace Studio.Updates;

// A release is immutable. A single atomic file selects which validated release starts next.
// The original executables remain as the entry point and the recovery version.
public sealed class VersionStore
{
    internal sealed record Slot(Guid Id, string Version, Dictionary<string, string> Files);
    internal sealed record State(Slot? Active, Slot? Previous);
    const string Marker = "Cromaleta.distribution";
    const string Protocol = "cromaleta-win-x64-v1";
    readonly string root, versions, statePath;
    readonly UpdateChecker checker;
    public static VersionStore Local { get; } = new(Installation.Root, new UpdateChecker());

    internal VersionStore(string origin, UpdateChecker checker)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(origin));
        versions = Path.Combine(root, Installation.Versions);
        statePath = Path.Combine(versions, "active.json");
        this.checker = checker;
    }
    public bool Packaged => File.Exists(Path.Combine(root, Marker));
    string DirectoryOf(Slot? slot) => slot == null ? root : Path.Combine(versions, slot.Id.ToString("N"));
    static void CheckPath(string path)
    {
        for (string? p = path; p != null; p = Path.GetDirectoryName(p))
            if ((File.GetAttributes(p) & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                throw new IOException("Linked or offline installation");
    }
    static string ReadLimited(string path, int max)
    {
        CheckPath(path);
        using var s = File.OpenRead(path);
        if (s.Length > max) throw new InvalidDataException("Size");
        using var reader = new StreamReader(s);
        return reader.ReadToEnd();
    }
    State Read()
    {
        if (!File.Exists(statePath)) return new(null, null);
        var state = JsonSerializer.Deserialize<State>(ReadLimited(statePath, 512 * 1024)) ?? throw new InvalidDataException("State");
        if (state.Active == null && state.Previous == null) throw new InvalidDataException("Empty state");
        return state;
    }
    void Commit(State state)
    {
        if (File.Exists(statePath)) CheckPath(statePath);
        Journal.Atomic(statePath, JsonSerializer.SerializeToUtf8Bytes(state), true);
    }
    FileStream Gate()
    {
        CheckPath(root);
        if (ReadLimited(Path.Combine(root, Marker), 64).Trim() != Protocol) throw new InvalidDataException("Distribution");
        Directory.CreateDirectory(versions);
        CheckPath(versions);
        string gate = Path.Combine(versions, ".lock");
        if (File.Exists(gate)) CheckPath(gate);
        return new FileStream(gate, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    static string Hash(string path)
    {
        CheckPath(path);
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input));
    }
    internal static string Relative(string name)
    {
        string[] parts = name.Split('/');
        if (name.Length > 210 || parts.Length > 2 || parts.Length == 2 && parts[0] is not ("es" or "licenses") ||
            parts.Any(s => s.Length == 0 || s[0] == '.' || s[^1] == '.' ||
                s.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '_'))))
            throw new InvalidDataException("ZIP path");
        string stem = parts[^1].Split('.')[0].ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" or "UNINSTALL" or "PORTABLE" or "DATA" ||
            stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            char.IsAsciiDigit(stem[3])) throw new InvalidDataException("ZIP device");
        return Path.Combine(parts);
    }

    internal static void Extract(Stream zip, string folder, Dictionary<string, string> files, CancellationToken token)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read, true);
        if (archive.Entries.Count is 0 or > 1024) throw new InvalidDataException("ZIP count");
        long total = 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var buffer = new byte[81920];
        foreach (var e in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            string relative = Relative(e.FullName);
            if (!seen.Add(relative) || e.Length is < 0 or > 96 * 1024 * 1024 ||
                (total += e.Length) > 400L * 1024 * 1024 || ((e.ExternalAttributes >> 16) & 0xF000) == 0xA000 ||
                (e.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("ZIP limits");
            var path = Path.Combine(folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            CheckPath(Path.GetDirectoryName(path)!);
            using var input = e.Open();
            using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long count = 0;
            int n;
            while ((n = input.Read(buffer)) > 0)
            {
                token.ThrowIfCancellationRequested();
                if ((count += n) > e.Length) throw new InvalidDataException("ZIP length");
                output.Write(buffer, 0, n);
                sha.AppendData(buffer, 0, n);
            }
            if (count != e.Length) throw new InvalidDataException("ZIP length");
            output.Flush(true);
            files.Add(e.FullName, Convert.ToHexString(sha.GetHashAndReset()));
        }
    }

    static readonly string[] Required = [Marker, "Cromaleta.exe", "Cromaleta.dll", "cromactl.exe", "cromactl.dll",
        "Studio.Updates.dll", "Studio.Core.dll", "Studio.Art.dll", "Cromaleta.runtimeconfig.json", "cromactl.runtimeconfig.json"];
    string Validate(Slot slot, bool complete)
    {
        var path = DirectoryOf(slot);
        if (slot.Id == Guid.Empty || slot.Files is not { Count: > 0 and <= 1024 } || !Required.All(slot.Files.ContainsKey))
            throw new InvalidDataException("Incomplete package");
        foreach (var name in complete ? slot.Files.Keys.AsEnumerable() : Required)
            if (Hash(Path.Combine(path, Relative(name))) != slot.Files[name]) throw new InvalidDataException("Changed update");
        if (ReadLimited(Path.Combine(path, Marker), 64).Trim() != Protocol ||
            ReadVersion(path) != slot.Version) throw new InvalidDataException("Wrong release");
        return path;
    }
    static string ReadVersion(string path) => AssemblyName.GetAssemblyName(Path.Combine(path, "Cromaleta.dll")).Version!.ToString(3);

    public string? PreviousVersion()
    {
        if (!Packaged || !File.Exists(statePath)) return null;
        var state = Read();
        return state.Active != null ? state.Previous?.Version ?? ReadVersion(root) : null;
    }

    static Process Run(string directory, string exe, IEnumerable<string> args)
    {
        string file = Path.Combine(directory, exe);
        CheckPath(file);
        var start = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            WorkingDirectory = exe == "cromactl.exe" ? Environment.CurrentDirectory : directory
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return Process.Start(start) ?? throw new IOException("Start");
    }

    // Only the stable entry point forwards. A versioned process cannot forward to itself.
    public int? Forward(string[] args, bool cli)
    {
        if (!Packaged || !File.Exists(statePath) ||
            !string.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), root, StringComparison.OrdinalIgnoreCase))
            return null;
        var slot = Read().Active;
        if (slot == null) return null;
        string folder = Validate(slot, false);
        using var process = Run(folder, cli ? "cromactl.exe" : "Cromaleta.exe", args);
        if (!cli && args is not ["--smoke-test"]) return 0;
        process.WaitForExit();
        return process.ExitCode;
    }

    async Task Probe(string folder, CancellationToken token)
    {
        using var smoke = Run(folder, "Cromaleta.exe", ["--smoke-test"]);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        try { await smoke.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            if (!smoke.HasExited) { smoke.Kill(); await smoke.WaitForExitAsync().ConfigureAwait(false); }
            throw;
        }
        if (smoke.ExitCode != 0) throw new InvalidDataException("Startup test");
    }

    public Task InstallAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken token)
        => Task.Run(() => Install(release, progress, token, true), token);

    internal async Task Install(ReleaseInfo release, IProgress<double>? progress, CancellationToken token, bool restart)
    {
        using var gate = Gate();
        var before = Read();
        string current = before.Active?.Version ?? ReadVersion(root);
        if (!UpdateChecker.IsNewerVersion(current, release.Tag) || !release.IsNewer)
            throw new InvalidOperationException("Stale release");
        var slot = new Slot(Guid.NewGuid(), UpdateChecker.VersionOf(release.Tag).ToString(3), new());
        string folder = DirectoryOf(slot);
        if (Directory.Exists(folder)) throw new IOException("Update collision");
        Directory.CreateDirectory(folder);
        bool activated = false;
        try
        {
            using (var zip = new FileStream(folder + ".zip", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920,
                       FileOptions.Asynchronous | FileOptions.DeleteOnClose))
            {
                await checker.Download(release, zip, progress, token).ConfigureAwait(false);
                zip.Position = 0;
                progress?.Report(.82);
                Extract(zip, folder, slot.Files, token);
            }
            token.ThrowIfCancellationRequested();
            progress?.Report(.9);
            Validate(slot, true);
            await Probe(folder, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            progress?.Report(.98);
            var after = new State(slot, before.Active);
            Commit(after);
            try
            {
                if (restart) Run(folder, "Cromaleta.exe", ["--updated"]).Dispose();
                activated = true;
            }
            catch
            {
                if (before is { Active: null, Previous: null }) File.Delete(statePath);
                else Commit(before);
                throw;
            }
            if (before.Previous != null && before.Previous.Id != before.Active?.Id) Retire(before.Previous);
            progress?.Report(1);
        }
        finally { if (!activated) Retire(slot); }
    }

    public Task RollbackAsync(CancellationToken token) => Task.Run(() => Rollback(token, true), token);
    internal async Task Rollback(CancellationToken token, bool restart)
    {
        using var gate = Gate();
        var state = Read();
        if (state.Active == null) throw new InvalidOperationException();
        string target = state.Previous != null ? Validate(state.Previous, true) : root;
        // A probe of the root must bypass its redirect while the old pointer is still live.
        if (state.Previous != null) await Probe(target, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        Commit(new(state.Previous, state.Active));
        try { if (restart) Run(target, "Cromaleta.exe", ["--updated"]).Dispose(); }
        catch { Commit(state); throw; }
    }

    // Never delete a directory recursively. Preserve additions and modified files, including on uninstall.
    void Retire(Slot slot)
    {
        if (slot.Id == Guid.Empty || slot.Files is not { Count: <= 1024 }) return;
        string folder = DirectoryOf(slot);
        foreach (var file in slot.Files)
        {
            try
            {
                var path = Path.Combine(folder, Relative(file.Key));
                if (File.Exists(path) && Hash(path) == file.Value) File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { }
        }
        foreach (var sub in new[] { "es", "licenses", "" })
        {
            try
            {
                string dir = Path.Combine(folder, sub);
                if (Directory.Exists(dir)) { CheckPath(dir); Directory.Delete(dir); }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    public void RemoveUpdates()
    {
        if (!File.Exists(statePath)) return;
        using (Gate())
        {
            var state = Read();
            if (state.Active != null) Retire(state.Active);
            if (state.Previous != null) Retire(state.Previous);
            File.Delete(statePath);
        }
        File.Delete(Path.Combine(versions, ".lock"));
        if (!Directory.EnumerateFileSystemEntries(versions).Any()) Directory.Delete(versions);
    }
}
