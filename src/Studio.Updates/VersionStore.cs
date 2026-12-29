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
    // Confirmed marks a slot that has proven it starts. FirstRun is granted once per
    // activation. Legacy state files (fields missing) default to both true and are never
    // auto-reverted; only a fresh install writes them as false.
    internal sealed record State(Slot? Active, Slot? Previous, bool Confirmed = true, bool FirstRun = true, DateTimeOffset? Started = null);
    public const int UnreadableLibrary = 3;
    const string Marker = "Cromaleta.distribution";
    const string Protocol = "cromaleta-win-x64-v1";
    readonly string root, versions, statePath;
    readonly UpdateChecker checker;
    public static VersionStore Local { get; } = new(Installation.Root, new UpdateChecker());

    // Tests point the entry-point checks at a temporary installation folder.
    internal static Func<string>? ExecutingFolder;

    internal VersionStore(string origin, UpdateChecker checker)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(origin));
        versions = Path.Combine(root, Installation.Versions);
        statePath = Path.Combine(versions, "active.json");
        this.checker = checker;
    }
    public bool Packaged => Image != null || OperatingSystem.IsWindows() && File.Exists(Path.Combine(root, Marker));
    // Outside Windows only an AppImage replaces itself. Slots of executables are a Windows arrangement.
    static AppImageStore? Image { get; } = AppImageStore.Local;
    string DirectoryOf(Slot? slot) => slot == null ? root : Path.Combine(versions, slot.Id.ToString("N"));
    string BaseFolder => ExecutingFolder?.Invoke() ?? AppContext.BaseDirectory;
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
    void Commit(State state) => Journal.Atomic(statePath, JsonSerializer.SerializeToUtf8Bytes(state), true);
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
        if (Image != null) return Image.PreviousVersion();
        if (!OperatingSystem.IsWindows()) return null;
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
        if (!OperatingSystem.IsWindows() || !Packaged || !File.Exists(statePath) ||
            !string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(BaseFolder)), root, StringComparison.OrdinalIgnoreCase))
            return null;
        State state;
        try { state = Read(); }
        catch (Exception ex) when (ex is InvalidDataException or JsonException)
        {
            QuarantineState();   // damaged active.json: set it aside and start the base
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }   // busy: try again next time
        var slot = state.Active;
        if (slot == null) return null;
        // The base binaries caught up with the slot: retire the slot and start the base.
        if (BaseCoversSlot(slot))
        {
            RetireCovered(slot);
            return null;
        }
        if (!cli && !state.Confirmed) slot = ChooseStart(state);
        if (slot == null) return null;
        string folder;
        try { folder = Validate(slot, false); }
        catch (Exception ex) when (ex is InvalidDataException or BadImageFormatException or FileNotFoundException or DirectoryNotFoundException)
        {
            QuarantineSlot(slot);   // damaged slot: set it aside and start the base
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        using var process = Run(folder, cli ? "cromactl.exe" : "Cromaleta.exe", args);
        if (!cli && args is not ["--smoke-test"]) return 0;
        process.WaitForExit();
        return process.ExitCode;
    }

    bool BaseCoversSlot(Slot slot)
    {
        try
        {
            var slotVersion = Version.Parse(slot.Version);
            return Version.Parse(ReadVersion(root)) >= slotVersion;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException or FormatException or FileNotFoundException) { return false; }
    }

    // Retire a slot the base no longer needs, on a best-effort basis.
    void RetireCovered(Slot slot)
    {
        try
        {
            using (Gate())
            {
                var state = Read();
                if (state.Active?.Id != slot.Id) return;
                if (state.Previous != null) Commit(new(null, state.Previous));
                else File.Delete(statePath);
                Sweep(state);
                Retire(slot);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { }
    }

    // Set a damaged active.json aside without deleting it.
    void QuarantineState()
    {
        try
        {
            if (!File.Exists(statePath)) return;
            string bad = statePath + ".bad";
            for (int i = 2; File.Exists(bad); i++) bad = statePath + ".bad" + i;
            File.Move(statePath, bad);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // A slot that fails validation is renamed to <id>.bad. The next update or uninstall removes it.
    void QuarantineSlot(Slot slot)
    {
        try
        {
            using (Gate())
            {
                var state = Read();
                if (state.Active?.Id != slot.Id) return;
                if (state.Previous != null) Commit(new(null, state.Previous, Confirmed: true, FirstRun: true));
                else File.Delete(statePath);
                string folder = DirectoryOf(slot);
                if (Directory.Exists(folder))
                {
                    string bad = folder + ".bad";
                    for (int i = 2; Directory.Exists(bad); i++) bad = folder + ".bad" + i;
                    Directory.Move(folder, bad);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { }
    }

    // Free the space of copies that nothing refers to any more: leftovers of an interrupted
    // update, or damaged slots set aside earlier. A folder in use cannot be renamed and waits.
    internal void Sweep(State state)
    {
        try
        {
            if (!Directory.Exists(versions)) return;
            foreach (var dir in Directory.EnumerateDirectories(versions))
            {
                string name = Path.GetFileName(dir);
                bool aside = name.Length > 32 && name.AsSpan(32).StartsWith(".bad", StringComparison.Ordinal);
                if (!Guid.TryParseExact(aside ? name[..32] : name, "N", out var id) || !aside && (id == state.Active?.Id || id == state.Previous?.Id)) continue;
                try
                {
                    CheckPath(dir);
                    if (!aside && !File.Exists(Path.Combine(dir, Marker))) continue;   // only proven update slots
                    string bad = dir;
                    if (!aside)
                    {
                        bad = dir + ".bad";
                        for (int i = 2; Directory.Exists(bad); i++) bad = dir + ".bad" + i;
                        Directory.Move(dir, bad);
                    }
                    RemovePackageFiles(bad);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // Only the places and file types a package can contain. Anything else stays, and so does its folder.
    static void RemovePackageFiles(string folder)
    {
        foreach (var sub in new[] { "es", "licenses", "" })
        {
            string dir = Path.Combine(folder, sub);
            if (!Directory.Exists(dir)) continue;
            CheckPath(dir);
            foreach (var file in new DirectoryInfo(dir).EnumerateFiles())
            {
                bool known = file.Extension.ToLowerInvariant() is ".dll" or ".exe" or ".json" or ".md" or ".txt" or ".distribution" || file.Name == "LICENSE";
                if (known && !file.Attributes.HasFlag(FileAttributes.ReparsePoint)) file.Delete();
            }
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
    }

    // The slot that just started reports itself healthy. A no-op outside the active slot.
    // LocalOverride lets the tests aim the confirmation at an isolated installation.
    internal static Func<VersionStore>? LocalOverride;

    public static void ConfirmStartup()
    {
        if (!OperatingSystem.IsWindows()) return;
        if (Confirm()) return;
        // An update or another launch may hold the lock for a moment. Losing the confirmation would undo a good update.
        new Thread(() => { for (int i = 0; i < 40 && !Confirm(); i++) Thread.Sleep(500); }) { IsBackground = true }.Start();
    }

    static bool Confirm()
    {
        try
        {
            var store = LocalOverride?.Invoke() ?? Local;
            string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ExecutingFolder?.Invoke() ?? AppContext.BaseDirectory));
            if (Path.GetFileName(Path.GetDirectoryName(folder)) != Installation.Versions ||
                !Guid.TryParseExact(Path.GetFileName(folder), "N", out var id)) return true;
            using (store.Gate())
            {
                var state = store.Read();
                if (state.Active is { } active && active.Id == id && !state.Confirmed)
                    store.Commit(state with { Confirmed = true });
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { return false; }
    }

    // An unconfirmed activation gets exactly one start. Later starts fall back to the
    // previous version; a missing previous means the base itself is the fallback.
    internal Slot? ChooseStart(State state)
    {
        try
        {
            using var gate = Gate();
            var fresh = Read();
            if (fresh.Active == null || fresh.Confirmed) return fresh.Active;
            if (!fresh.FirstRun)
            {
                Commit(fresh with { FirstRun = true, Started = DateTimeOffset.UtcNow });
                return fresh.Active;
            }
            // The first window may still be opening. A second click is not a failed start.
            if (fresh.Started is { } started && DateTimeOffset.UtcNow - started is { TotalSeconds: >= 0 and < 60 }) return fresh.Active;
            // The activation never confirmed its first run: the previous slot already
            // proved itself before, so it starts confirmed and no ping-pong can occur.
            if (fresh.Previous != null)
            {
                Commit(new(fresh.Previous, fresh.Active, Confirmed: true, FirstRun: true));
                Sweep(fresh);
                return fresh.Previous;
            }
            if (File.Exists(statePath)) File.Delete(statePath);
            return null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return state.Active;   // best effort: give the slot its start
        }
    }

    // Versions before 1.3.0 do not know the library argument and would open the real one.
    internal static bool KnowsLibraryTest(string version) => Version.TryParse(version, out var v) && v >= new Version(1, 3, 0);

    async Task Probe(string folder, string version, CancellationToken token)
    {
        if (await Smoke(folder, null, token).ConfigureAwait(false) != 0) throw new InvalidDataException("Startup test");
        if (!KnowsLibraryTest(version)) return;
        // The new version must also start against a copy of the real library, the exact
        // data the user will open after activation.
        string? copy = CopyLibrary();
        if (copy == null) return;
        try
        {
            int result = await Smoke(folder, copy, token).ConfigureAwait(false);
            // A library that this version cannot read either must not block the update that may fix it.
            if (result == UnreadableLibrary && KnowsLibraryTest(ReadVersion(AppContext.BaseDirectory)))
                result = await Smoke(AppContext.BaseDirectory, copy, token).ConfigureAwait(false) == UnreadableLibrary ? 0 : result;
            if (result != 0) throw new InvalidDataException("Startup test");
        }
        finally
        {
            try { Directory.Delete(copy, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    static async Task<int> Smoke(string folder, string? journal, CancellationToken token)
    {
        var args = journal == null ? (string[])["--smoke-test"] : ["--smoke-test", journal];
        using var smoke = Run(folder, "Cromaleta.exe", args);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        try { await smoke.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            if (!smoke.HasExited) { smoke.Kill(); await smoke.WaitForExitAsync().ConfigureAwait(false); }
            throw;
        }
        return smoke.ExitCode;
    }

    // Copy the real journal (library plus history) into a temporary folder. Bounded and
    // best effort: a locked or unreadable library keeps the empty-journal startup test.
    internal static string? CopyLibrary(string? from = null)
    {
        DirectoryInfo? target = null;
        try
        {
            string source = from ?? Journal.DefaultRoot;
            if (!Directory.Exists(source)) return null;
            target = Directory.CreateTempSubdirectory("Cromaleta-library-");
            int count = 0;
            long total = 0;
            // The library decides whether the new version starts. The history only adds a sample.
            foreach (string file in Directory.EnumerateFiles(source, "*.json").OrderBy(f => Path.GetFileName(f) != "library.json"))
            {
                if (count >= 256 || total >= 96L * 1024 * 1024) break;
                try
                {
                    var info = new FileInfo(file);
                    bool library = info.Name.Equals("library.json", StringComparison.OrdinalIgnoreCase);
                    if (info.Length > (library ? Journal.LibraryLimit : 4 * 1024 * 1024) ||
                        (info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) continue;
                    File.Copy(file, Path.Combine(target.FullName, info.Name));
                    count++;
                    // The budget is for the sample of history: the library always goes in.
                    if (!library) total += info.Length;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            if (count == 0) { target.Delete(); return null; }
            return target.FullName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            try { target?.Delete(); } catch (IOException) { }
            return null;
        }
    }

    public Task InstallAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken token)
        => Task.Run(() => Image != null ? Image.Install(release, progress, token) : Install(release, progress, token, true), token);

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
        Sweep(before);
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
            await Probe(folder, slot.Version, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            progress?.Report(.98);
            var after = new State(slot, before.Active, Confirmed: false, FirstRun: false);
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

    public Task RollbackAsync(CancellationToken token) => Task.Run(() => Image != null ? Image.Rollback(token) : Rollback(token, true), token);
    internal async Task Rollback(CancellationToken token, bool restart)
    {
        using var gate = Gate();
        var state = Read();
        if (state.Active == null) throw new InvalidOperationException();
        string target = state.Previous != null ? Validate(state.Previous, true) : root;
        // A probe of the root must bypass its redirect while the old pointer is still live.
        if (state.Previous != null) await Probe(target, state.Previous.Version, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        // The probe validated the restored version, so it starts confirmed.
        Commit(new(state.Previous, state.Active, Confirmed: true));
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
        if (!Directory.Exists(versions)) return;
        using (Gate())
        {
            try
            {
                var state = Read();
                if (state.Active != null) Retire(state.Active);
                if (state.Previous != null) Retire(state.Previous);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
            {
                QuarantineState();   // damaged state: set it aside, keep removing the slots
            }
            Sweep(new(null, null));
            foreach (var file in Directory.EnumerateFiles(versions, "active.json*")) File.Delete(file);
        }
        if (File.Exists(Path.Combine(versions, ".lock"))) File.Delete(Path.Combine(versions, ".lock"));
        if (Directory.Exists(versions) && !Directory.EnumerateFileSystemEntries(versions).Any()) Directory.Delete(versions);
    }
}
