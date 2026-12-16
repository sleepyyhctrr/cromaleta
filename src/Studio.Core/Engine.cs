using System.Runtime.InteropServices;
using System.Buffers.Binary;

namespace Studio.Core;

public record Target(string Folder, bool HasIni, string? Error = null, string? Revision = null, bool HasIcon = false, Guid? ManagedId = null, string? Symbol = null);
public record Job(string Folder, string Style, byte[] Icon, string? Revision = null, Guid? ManagedId = null, string? Symbol = null);
public record Outcome(string Folder, Entry? Record, string? Error);
public record ProgressInfo(int Done, int Count, string Folder);

public sealed class Engine(Journal journal)
{
    public Journal History => journal;
    private const FileAttributes Mark = FileAttributes.Hidden | FileAttributes.System;
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int what, uint flags, string path, nint other);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateDirectoryW(string path, nint security);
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
            if (!CreateDirectoryW(@"\\?\" + childPath, 0))
            {
                int err = Marshal.GetLastWin32Error();
                if (err == 183) throw new IOException("A folder or file with that name already exists.");
                throw new System.ComponentModel.Win32Exception(err);
            }
        }
        try
        {
            var entry = Apply(new Job(childPath, style, icon, Symbol: symbol));
            SHChangeNotify(0x00000008, PathFlush, childPath, 0); // SHCNE_MKDIR
            return entry;
        }
        catch
        {
            try { if (Directory.Exists(childPath) && !Directory.EnumerateFileSystemEntries(childPath).Any()) Directory.Delete(childPath, false); } catch { }
            throw;
        }
    }
    private const uint PathFlush = 0x0005 | 0x1000; // SHCNF_PATHW | SHCNF_FLUSH
    private static void Notify(string folder)
    {
        // Explorer must re-read the folder's desktop.ini and icon resource before returning.
        SHChangeNotify(0x00001000, PathFlush, folder, 0); // SHCNE_UPDATEDIR
        SHChangeNotify(0x00002000, PathFlush, folder, 0); // SHCNE_UPDATEITEM
        if (Path.GetDirectoryName(folder) is { Length: > 0 } parent)
            SHChangeNotify(0x00001000, PathFlush, parent, 0); // SHCNE_UPDATEDIR parent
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
                        Enqueue(sub);
                    }
                }
                result.Add(new(lease.Folder, data != null, Revision: Revision(lease, data), HasIcon: DesktopIni.HasIcon(data)));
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
        var icon = FolderLease.Read(Path.Combine(lease.Folder, entry.IconName), 2_000_000);
        if (icon == null || Journal.Hash(icon) != entry.IconHash) throw Conflict();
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
                targets.Add(new Target(lease.Folder, true, null, Revision(lease, ini), true, e.Id, entry.Symbol));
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
        Notify(result.Folder);
        return result;
    }

    public void Undo(Guid id)
    {
        Entry e;
        using (var gate = journal.Lock())
        {
            e = journal.Load(id);
            if (e.State == Phase.Restored) throw new InvalidOperationException("Already restored");
            using var lease = FolderLease.Open(e.Folder, journal.Root);
            RestoreLocked(lease, e);
        }
        Notify(e.Folder);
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
    private static IOException Conflict() => new("External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original.");

    // Keep the displaced file until its contents have been compared again.
    // If a concurrent writer won, give its bytes back or retain the sidecar.
    private static void Replace(string path, byte[]? expected, byte[]? next)
    {
        if (!Same(FolderLease.Read(path, 2_000_000), expected)) throw Conflict();
        var temp = Path.Combine(Path.GetDirectoryName(path)!, $".cm-{Guid.NewGuid():N}.tmp");
        var backup = temp + ".bak";
        if (next != null) Journal.WriteNew(temp, next);
        try
        {
            if (expected == null) { File.Move(temp, path); return; }
            if (next == null) File.Move(path, backup);
            else File.Replace(temp, path, backup);
            if (!Same(FolderLease.Read(backup, 2_000_000), expected))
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
        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        int offset = 6 + count * 16;
        foreach (var (index, size) in sizes.Index())
        {
            var item = data.AsSpan(6 + index * 16);
            int length = BinaryPrimitives.ReadInt32LittleEndian(item[8..]);
            if (item[0] != (byte)size || item[1] != (byte)size || BinaryPrimitives.ReadInt32LittleEndian(item[12..]) != offset
                || length < 32 || length > data.Length - offset ||
                !data.AsSpan(offset, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
                BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 16)) != size ||
                BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 20)) != size)
                throw new InvalidDataException("ICO frame");
            offset += length;
        }
        if (offset != data.Length) throw new InvalidDataException("ICO size");
    }
}
