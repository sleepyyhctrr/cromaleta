using System.Buffers.Binary;
using Studio.Core.Platform;

namespace Studio.Core;

public record Target(string Folder, bool HasIni, string? Error = null, string? Revision = null, bool HasIcon = false, Guid? ManagedId = null, string? Symbol = null, bool InGitRepository = false);
public record Job(string Folder, string Style, byte[] Icon, string? Revision = null, Guid? ManagedId = null, string? Symbol = null);
public record Outcome(string Folder, Entry? Record, string? Error);
public record ProgressInfo(int Done, int Count, string Folder);

public sealed class Engine(Journal journal)
{
    public Journal History => journal;
    private const FileAttributes Mark = FileAttributes.Hidden | FileAttributes.System;
    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };
    private static readonly char[] InvalidNameChars = Path.GetInvalidFileNameChars();

    public static string ValidateNewFolderName(string rawName)
    {
        var name = rawName?.Trim() ?? "";
        if (name.Length == 0 || name.Length > 120)
            throw new ArgumentException("Folder name must be 1–120 characters.");
        if (name is "." or ".." || name[^1] is '.' or ' ' || name[0] == '.')
            throw new ArgumentException("Invalid folder name.");
        if (name.IndexOfAny(InvalidNameChars) >= 0 || name.Contains('\\') || name.Contains('/'))
            throw new ArgumentException("Folder name contains invalid characters.");
        var stem = name.Contains('.') ? name[..name.IndexOf('.')] : name;
        if (ReservedDeviceNames.Contains(stem))
            throw new ArgumentException("Reserved Windows device name.");
        if (name.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("SYSTEM VOLUME INFORMATION", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("RECOVERY", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("WINDOWSAPPS", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("BOOT", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("EFI", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Protected folder name.");
        return name;
    }

    public Entry CreateStyledFolder(string parentDir, string folderName, string style, byte[] icon, string symbol = "")
    {
        var cleanName = ValidateNewFolderName(folderName);
        string childPath;
        using (var parent = FolderLease.Open(parentDir, journal.Root))
        {
            childPath = Path.Combine(parent.Folder, cleanName);
            WindowsShell.CreateDirectory(childPath);
        }
        try
        {
            var entry = Apply(new Job(childPath, style, icon, Symbol: symbol));
            WindowsShell.NotifyCreated(childPath);
            return entry;
        }
        catch
        {
            try { if (Directory.Exists(childPath) && !Directory.EnumerateFileSystemEntries(childPath).Any()) Directory.Delete(childPath, false); } catch { }
            throw;
        }
    }
    private static string Revision(FolderLease lease, byte[]? ini)
        => lease.Identity + "/" + (ini == null ? "-" : Journal.Hash(ini));

    public IReadOnlyList<Target> Plan(IEnumerable<string> roots, bool recursive, CancellationToken token = default)
    {
        var queued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>();
        void Enqueue(string folder)
        {
            if (!queued.Add(folder)) return;
            if (queued.Count > 10_000) throw new InvalidOperationException("10,000 folder limit");
            queue.Enqueue(folder);
        }
        foreach (var root in roots) { token.ThrowIfCancellationRequested(); Enqueue(root); }
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<Target>();
        while (queue.TryDequeue(out var path))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var lease = FolderLease.Open(path, journal.Root);
                if (!visited.Add(lease.Folder)) continue;
                var data = FolderLease.Read(lease.Ini);
                if (data != null)
                {
                    if (File.GetAttributes(lease.Ini).HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
                    DesktopIni.WithIcon(data, "cm-00000000000000000000000000000000.ico");
                }
                if (recursive)
                {
                    foreach (var sub in Directory.EnumerateDirectories(lease.Folder))
                    {
                        token.ThrowIfCancellationRequested();
                        if (Path.GetFileName(sub).Equals(".git", StringComparison.OrdinalIgnoreCase)) continue;
                        Enqueue(sub);
                    }
                }
                result.Add(new(lease.Folder, data != null, Revision: Revision(lease, data), HasIcon: DesktopIni.HasIcon(data), InGitRepository: GitExclude.InRepository(lease.Folder)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not InvalidOperationException)
            {
                result.Add(new(path, false, ex.Message));
            }
        }
        return result;
    }

    // Never infer ownership from a filename. Re-open the journal and compare both files.
    private Entry CheckManaged(FolderLease lease, byte[]? current, Guid id)
    {
        var entry = journal.Load(id);
        if (entry.State != Phase.Applied || entry.Identity != lease.Identity ||
            !entry.Folder.Equals(lease.Folder, StringComparison.OrdinalIgnoreCase) || !Same(current, entry.After))
            throw Conflict();
        var hash = FolderLease.ReadPooled(Path.Combine(lease.Folder, entry.IconName), 2_000_000, Journal.Hash);
        if (hash == null || hash != entry.IconHash) throw Conflict();
        return entry;
    }

    public IReadOnlyList<Target> PlanManaged(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var targets = new List<Target>();
        foreach (var e in journal.List(token).Where(e => e.State != Phase.Restored)
                     .DistinctBy(e => e.Folder, StringComparer.OrdinalIgnoreCase))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var lease = FolderLease.Open(e.Folder, journal.Root);
                var ini = FolderLease.Read(lease.Ini);
                var entry = CheckManaged(lease, ini, e.Id);
                if (File.GetAttributes(lease.Ini).HasFlag(FileAttributes.ReadOnly)) throw Conflict();
                targets.Add(new Target(lease.Folder, true, null, Revision(lease, ini), true, e.Id, entry.Symbol, GitExclude.InRepository(lease.Folder)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                targets.Add(new(e.Folder, false, ex.Message));
            }
        }
        return targets;
    }

    public T Inspect<T>(Target target, Func<string, T> inspect)
    {
        using var lease = FolderLease.Open(target.Folder, journal.Root);
        if (target.Revision != Revision(lease, FolderLease.Read(lease.Ini))) throw Conflict();
        return inspect(lease.Folder);
    }

    public Task<List<Outcome>> ApplyAsync(IReadOnlyList<Job> jobs, IProgress<ProgressInfo>? progress, CancellationToken token)
        => Task.Run(() =>
        {
            var batch = Guid.NewGuid();
            var results = new List<Outcome>();
            foreach (var job in jobs)
            {
                if (token.IsCancellationRequested) break;
                try { results.Add(new(job.Folder, Apply(job, batch), null)); }
                catch (Exception e) { journal.Log(e); results.Add(new(job.Folder, null, e.Message)); }
                progress?.Report(new(results.Count, jobs.Count, job.Folder));
            }
            return results;
        });

    public Entry Apply(Job job, Guid? batch = null)
    {
        CheckIcon(job.Icon);
        Entry result;
        using (var gate = journal.Lock())
        {
            using var lease = FolderLease.Open(job.Folder, journal.Root);
            var before = FolderLease.Read(lease.Ini);
            if (job.Revision != null && Revision(lease, before) != job.Revision) throw Conflict();
            if (job.ManagedId is Guid expected) CheckManaged(lease, before, expected);
            var attr = before == null ? 0 : File.GetAttributes(lease.Ini);
            if (attr.HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
            Guid id = Guid.NewGuid();
            var e = new Entry(id, batch ?? Guid.NewGuid(), DateTimeOffset.UtcNow, lease.Folder,
                lease.Identity, File.GetAttributes(lease.Folder), attr, before,
                DesktopIni.WithIcon(before, $"cm-{id:N}.ico"), Journal.Hash(job.Icon), job.Style, Symbol: job.Symbol);
            var icon = Path.Combine(e.Folder, e.IconName);
            if (File.Exists(icon) || Directory.Exists(icon)) throw new IOException("Icon collision");
            journal.Save(e);
            try
            {
                Journal.WriteNew(icon, job.Icon);
                FolderLease.SetFileFlags(icon, Mark, job.Icon);
                Replace(lease.Ini, e.Before, e.After);
                FolderLease.SetFileFlags(lease.Ini, attr | Mark, e.After);
                File.SetAttributes(lease.Folder, File.GetAttributes(lease.Folder) | FileAttributes.ReadOnly);
                if (!Same(FolderLease.Read(lease.Ini), e.After)) throw Conflict();
                result = e with { State = Phase.Applied };
                journal.Save(result);
                GitExclude.TryAdd(lease.Folder, journal.Root);
            }
            catch
            {
                try { RestoreLocked(lease, e with { State = Phase.Pending }); }
                catch (Exception failure)
                {
                    journal.Log(failure);
                    throw new IOException($"Manual review required / Revisar en Historial · {e.Id} · {failure.Message}", failure);
                }
                throw;
            }
        }
        SyncExplorerIcon(result);
        WindowsShell.NotifyChanged(result.Folder);
        return result;
    }

    // Explorer can keep drawing a folder's old content preview in Medium/Large icons after desktop.ini
    // changes (issue #6). Its own custom-settings call makes it re-read the folder at once. That call
    // may rewrite desktop.ini or folder attributes, so the exact applied bytes and attributes are
    // verified and put back; the apply itself has already succeeded and never fails because of this.
    private void SyncExplorerIcon(Entry e)
    {
        string ini = Path.Combine(e.Folder, "desktop.ini");
        FileAttributes? folderAttributes = null, iniAttributes = null;
        try
        {
            folderAttributes = File.GetAttributes(e.Folder);
            iniAttributes = File.GetAttributes(ini);
            if (!WindowsShell.ShowCustomIcon(e.Folder, e.IconName)) return;
            var current = FolderLease.Read(ini);
            if (!Same(current, e.After))
            {
                File.SetAttributes(ini, FileAttributes.Normal);
                Journal.Atomic(ini, e.After, overwrite: true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            journal.Log(ex);
        }
        finally
        {
            try { if (iniAttributes is { } was && File.GetAttributes(ini) != was) File.SetAttributes(ini, was); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journal.Log(ex); }
            try { if (folderAttributes is { } was && File.GetAttributes(e.Folder) != was) File.SetAttributes(e.Folder, was); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journal.Log(ex); }
        }
    }

    public void Undo(Guid id)
    {
        Entry e;
        using (var gate = journal.Lock())
        {
            e = journal.Load(id);
            if (e.State == Phase.Restored) throw new InvalidOperationException("Already restored");
            FolderLease lease;
            try { lease = FolderLease.Open(e.Folder, journal.Root); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception)
            {
                throw new IOException("The folder was moved or is unavailable. Restore it manually. / La carpeta se movió o no está disponible. Restáurala a mano.", ex);
            }
            using (lease) RestoreLocked(lease, e);
        }
        WindowsShell.NotifyChanged(e.Folder);
    }

    /// <summary>True when the original folder still exists at its recorded path with the same
    /// volume/file identity. A moved folder, an unplugged volume or a different folder created
    /// at the old path returns false so the UI can offer manual restoration instead of Undo.</summary>
    public bool CanRestoreAtOriginalLocation(Entry entry)
    {
        try
        {
            using var lease = FolderLease.Open(entry.Folder, journal.Root);
            return lease.Identity == entry.Identity;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private void RestoreLocked(FolderLease lease, Entry e)
    {
        if (lease.Identity != e.Identity) throw Conflict();
        var icon = Path.Combine(lease.Folder, e.IconName);
        var current = FolderLease.Read(lease.Ini);
        var bytes = FolderLease.Read(icon, 2_000_000);
        if (bytes != null && Journal.Hash(bytes) != e.IconHash) throw Conflict();
        bool written = Same(current, e.After);
        if (!written && (e.State == Phase.Applied || !Same(current, e.Before))) throw Conflict();
        journal.Save(e with { State = Phase.Restoring });
        if (written) Replace(lease.Ini, e.After, e.Before);
        if (e.Before != null) FolderLease.SetFileFlags(lease.Ini, e.IniAttributes, e.Before);
        var attr = File.GetAttributes(lease.Folder);
        File.SetAttributes(lease.Folder, (attr & ~FileAttributes.ReadOnly) | (e.Attributes & FileAttributes.ReadOnly));
        if (bytes != null) Replace(icon, bytes, null);
        journal.Save(e with { State = Phase.Restored });
    }

    private static bool Same(byte[]? a, byte[]? b) => a == null ? b == null : b != null && a.AsSpan().SequenceEqual(b);
    // Keep the original snapshot, but compare both independent re-reads in leased buffers.
    private static bool MatchesFile(string path, byte[]? expected) => expected == null
        ? FolderLease.Read(path, 2_000_000) == null
        : FolderLease.ReadPooled(path, 2_000_000, contents => contents.SequenceEqual(expected));
    private static IOException Conflict() => new("External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original.");

    // Keep the displaced file until its contents have been compared again.
    // If a concurrent writer won, give its bytes back or retain the sidecar.
    private static void Replace(string path, byte[]? expected, byte[]? next)
    {
        if (!MatchesFile(path, expected)) throw Conflict();
        var temp = Path.Combine(Path.GetDirectoryName(path)!, $".cm-{Guid.NewGuid():N}.tmp");
        var backup = temp + ".bak";
        if (next != null) Journal.WriteNew(temp, next);
        try
        {
            if (expected == null) { File.Move(temp, path); return; }
            if (next == null) File.Move(path, backup);
            else File.Replace(temp, path, backup);
            if (!MatchesFile(backup, expected))
            {
                if (next == null) File.Move(backup, path);
                else if (Same(FolderLease.Read(path), next)) File.Replace(backup, path, null);
                throw Conflict();
            }
            File.Delete(backup);
        }
        finally { if (next != null) File.Delete(temp); }
    }

    private static void CheckIcon(byte[] data)
    {
        if (data.Length is < 22 or > 2_000_000 || BinaryPrimitives.ReadUInt32LittleEndian(data) != 65536)
            throw new InvalidDataException("ICO");
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4));
        if (count != 7 || data.Length < 6 + count * 16) throw new InvalidDataException("ICO table");
        ReadOnlySpan<int> sizes = [16, 24, 32, 48, 64, 128, 256];
        ReadOnlySpan<byte> png = [137, 80, 78, 71, 13, 10, 26, 10];
        int offset = 6 + count * 16;
        for (int index = 0; index < sizes.Length; index++)
        {
            int size = sizes[index];
            var item = data.AsSpan(6 + index * 16);
            int length = BinaryPrimitives.ReadInt32LittleEndian(item[8..]);
            if (item[0] != (byte)size || item[1] != (byte)size || BinaryPrimitives.ReadInt32LittleEndian(item[12..]) != offset
                || length < 32 || length > data.Length - offset ||
                !data.AsSpan(offset, 8).SequenceEqual(png) ||
                BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 16)) != size ||
                BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 20)) != size)
                throw new InvalidDataException("ICO frame");
            offset += length;
        }
        if (offset != data.Length) throw new InvalidDataException("ICO size");
    }
}
