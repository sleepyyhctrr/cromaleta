using System.Buffers.Binary;
using Studio.Core.Platform;

namespace Studio.Core;

public record Target(string Folder, bool HasIni, string? Error = null, string? Revision = null, bool HasIcon = false, Guid? ManagedId = null, string? Symbol = null, bool InGitRepository = false, bool FromInternet = false);
public record Job(string Folder, string Style, byte[] Icon, string? Revision = null, Guid? ManagedId = null, string? Symbol = null, bool ReplaceUntrusted = false);
public record Outcome(string Folder, Entry? Record, string? Error);
public record ProgressInfo(int Done, int Count, string Folder);

public sealed class Engine(Journal journal)
{
    public Journal History => journal;
    internal Func<string, string, bool> RefreshIcon { get; init; } = WindowsShell.ShowCustomIcon;
    // Every file written inside a folder goes through here, so that a full disk can be tested.
    internal Action<string, byte[]> WriteFile { get; init; } = Journal.WriteNew;
    private const FileAttributes Mark = FileAttributes.Hidden | FileAttributes.System;
    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };
    // The Windows set everywhere, so a folder made on Linux or a Mac can travel to any other computer.
    private static readonly char[] InvalidNameChars = [.. Enumerable.Range(0, 32).Select(c => (char)c), '"', '<', '>', '|', ':', '*', '?', '\\', '/'];
    // Null on Windows. Everywhere else it does the work of the public methods below.
    private Unix.UnixEngine? unix;
    internal Unix.UnixEngine? Portable => OperatingSystem.IsWindows() ? null : unix ??= new(journal);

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
        if (Portable != null) { CheckIcon(icon); return Portable.CreateStyledFolder(parentDir, cleanName, style, icon, symbol); }
        string childPath;
        using (var parent = FolderLease.OpenParent(parentDir, journal.Root))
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
    {
        // With an icon of ours, what it looks like is part of what was seen.
        byte[]? icon = null;
        string? managed;
        try { managed = DesktopIni.ManagedIcon(ini); } catch (InvalidDataException) { managed = null; }
        if (managed is { } name)
            try { icon = FolderLease.Read(Path.Combine(lease.Folder, name), 2_000_000); }
            catch (Exception ex) when (ex is InvalidDataException || IsPathProblem(ex)) { return lease.Identity + "/" + Journal.Hash(ini!) + "/?"; }
        return lease.Identity + "/" + (ini == null ? "-" : Journal.Hash(ini)) + (icon == null ? "" : "/" + Journal.Hash(icon));
    }

    // Tool output is rebuilt all the time and nobody browses it. A folder chosen by hand is never skipped.
    private static readonly HashSet<string> GeneratedNames = new(StringComparer.OrdinalIgnoreCase) { "node_modules", "bower_components", "__pycache__" };
    /// <summary>What is not looked at inside a folder unless it is chosen by hand: what is hidden and what tools make.</summary>
    public static bool SkipInside(string sub)
    {
        var name = Path.GetFileName(sub);
        if (name.StartsWith('.') || GeneratedNames.Contains(name)) return true;
        try { if ((File.GetAttributes(sub) & (FileAttributes.Hidden | FileAttributes.System)) != 0) return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        return File.Exists(Path.Combine(sub, "pyvenv.cfg"));
    }

    public IReadOnlyList<Target> Plan(IEnumerable<string> roots, bool recursive, CancellationToken token = default)
    {
        if (Portable != null) return Portable.Plan(roots, recursive, token);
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
                bool untrusted = data != null && lease.ReadInternetMark() != null;
                if (data != null)
                {
                    if (!untrusted) DesktopIni.CheckLines(data, DesktopIni.LegacyCodePage(data));
                    if (File.GetAttributes(lease.Ini).HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
                    DesktopIni.WithIcon(data, "cm-00000000000000000000000000000000.ico");
                }
                if (recursive)
                {
                    foreach (var sub in Directory.EnumerateDirectories(lease.Folder))
                    {
                        token.ThrowIfCancellationRequested();
                        if (SkipInside(sub)) continue;
                        Enqueue(sub);
                    }
                }
                result.Add(new(lease.Folder, data != null, Revision: Revision(lease, data), HasIcon: DesktopIni.HasIcon(data), InGitRepository: GitExclude.InRepository(lease.Folder),
                    FromInternet: untrusted));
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
        if (entry.State != Phase.Applied || entry.Cleared || entry.Identity != lease.Identity || !Same(current, entry.Expected))
            throw Conflict();
        var hash = FolderLease.ReadPooled(Path.Combine(lease.Folder, entry.IconName), 2_000_000, Journal.Hash);
        if (hash == null || hash != entry.IconHash) throw Conflict();
        return entry;
    }

    /// <summary>The latest change still in place for each folder. A renamed folder keeps its identity, so
    /// changes made before and after the rename belong together.</summary>
    public IReadOnlyList<Entry> Current(CancellationToken token = default) =>
        [.. journal.List(token).Where(e => e.State != Phase.Restored).DistinctBy(e => (e.Identity, e.Identity.Length < 20 ? e.Folder : ""))];

    /// <summary>Repairs what a desktop forgets when a folder moves. Windows forgets nothing.</summary>
    public void RefreshDesktop() => Portable?.RefreshMetadata();

    /// <summary>The changes still in place for one folder, latest first.</summary>
    public IReadOnlyList<Entry> Changes(string folder)
    {
        try
        {
            string identity;
            if (Portable != null)
            {
                var own = Portable.Identity(folder);
                return own == null ? [] : [.. journal.List().Where(e => e.State != Phase.Restored && e.Identity == own)];
            }
            using (var lease = FolderLease.Open(folder, journal.Root)) identity = lease.Identity;
            return [.. journal.List().Where(e => e.State != Phase.Restored && e.Identity == identity)];
        }
        catch (Exception ex) when (IsPathProblem(ex)) { return []; }
    }

    /// <summary>What a batch left unfinished: written in part, and neither completed nor taken back.</summary>
    public IReadOnlyList<Entry> Unfinished(Guid batch) =>
        [.. journal.List().Where(e => e.Batch == batch && e.State is (Phase.Pending or Phase.Restoring))];

    /// <summary>Where the folder of a record is now, or null if it cannot be found on a connected local drive.</summary>
    public string? Locate(Entry entry)
    {
        if (Portable != null) return Portable.Locate(entry);
        try
        {
            using var lease = FolderLease.OpenByIdentity(entry.Folder, entry.Identity, journal.Root);
            return lease.Folder;
        }
        catch (Exception ex) when (IsPathProblem(ex)) { return null; }
    }
    private static bool IsPathProblem(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception;

    public IReadOnlyList<Target> PlanManaged(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (Portable != null) return Portable.PlanManaged(Current(token), token);
        var targets = new List<Target>();
        foreach (var e in Current(token).Where(e => !e.Cleared))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var lease = FolderLease.OpenByIdentity(e.Folder, e.Identity, journal.Root);
                var ini = FolderLease.Read(lease.Ini);
                var entry = CheckManaged(lease, ini, e.Id);
                if (File.GetAttributes(lease.Ini).HasFlag(FileAttributes.ReadOnly)) throw Conflict();
                targets.Add(new Target(lease.Folder, true, null, Revision(lease, ini), true, e.Id, entry.Symbol, GitExclude.InRepository(lease.Folder), lease.ReadInternetMark() != null));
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
        if (Portable != null) return Portable.Inspect(target, inspect);
        using var lease = FolderLease.Open(target.Folder, journal.Root);
        if (target.Revision != Revision(lease, FolderLease.Read(lease.Ini))) throw Conflict();
        return inspect(lease.Folder);
    }

    /// <param name="batch">Lets the caller recognise its own records in the history, whatever happens.</param>
    public Task<List<Outcome>> ApplyAsync(IReadOnlyList<Job> jobs, IProgress<ProgressInfo>? progress, CancellationToken token, Guid? batch = null)
        => Task.Run(() =>
        {
            batch ??= Guid.NewGuid();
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
        if (Portable != null) return Portable.Apply(job, batch);
        Entry result;
        using (var gate = journal.Lock(Journal.LockWait))
        {
            using var lease = FolderLease.Open(job.Folder, journal.Root);
            using var date = new FolderDate(lease, journal);
            var before = FolderLease.Read(lease.Ini);
            if (job.Revision != null && Revision(lease, before) != job.Revision) throw Conflict();
            if (job.ManagedId is Guid expected) CheckManaged(lease, before, expected);
            var attr = before == null ? 0 : File.GetAttributes(lease.Ini);
            if (attr.HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
            var zone = before == null ? null : lease.ReadInternetMark();
            if (zone != null && !job.ReplaceUntrusted)
                throw new IOException("This desktop.ini came from the Internet, so Windows ignores it. Review the change and confirm it first.");
            Guid id = Guid.NewGuid();
            var page = DesktopIni.LegacyCodePage(before);
            if (zone == null) DesktopIni.CheckLines(before, page);
            var (priorIcon, priorHash) = ArchivePrior(lease, before);
            // 1.2.0 can undo a first design after a downgrade, so keep the form it accepts. It does not know about
            // archived icons, though, and would leave a missing one behind: the other form makes it refuse.
            var after = DesktopIni.WithIcon(before, $"cm-{id:N}.ico", page, extraLine: priorIcon == null);
            var e = new Entry(id, batch ?? Guid.NewGuid(), journal.NextTime(), lease.Folder,
                lease.Identity, File.GetAttributes(lease.Folder), attr, before,
                zone == null ? after : DesktopIni.WithIcon(null, $"cm-{id:N}.ico"), Journal.Hash(job.Icon), job.Style, Symbol: job.Symbol,
                Zone: zone, CodePage: page, PriorIcon: priorIcon, PriorHash: priorHash, ModifiedBefore: date.Original.Ticks);
            var icon = Path.Combine(e.Folder, e.IconName);
            if (File.Exists(icon) || Directory.Exists(icon)) throw new IOException("Icon collision");
            journal.Save(e);
            try
            {
                Place(icon, job.Icon);
                FolderLease.SetFileFlags(icon, Mark, job.Icon);
                Replace(lease.Ini, e.Before, e.After);
                if (zone != null) lease.RemoveInternetMark();
                FolderLease.SetFileFlags(lease.Ini, attr | Mark, e.After);
                File.SetAttributes(lease.Folder, File.GetAttributes(lease.Folder) | FileAttributes.ReadOnly);
                date.Advance();
                SyncExplorerIcon(lease, e);
                result = e with { State = Phase.Applied, ModifiedAfter = date.Target.Ticks };
                journal.Save(result);
                RemovePrior(lease, result);
                GitExclude.TryAdd(lease.Folder, journal.Root);
            }
            catch
            {
                date.Target = date.Original;
                Recover(lease, e);
                throw;
            }
        }
        WindowsShell.NotifyChanged(result.Folder);
        return result;
    }

    private void Recover(FolderLease lease, Entry e)
    {
        try { RestoreLocked(lease, e with { State = Phase.Pending }); }
        catch (Exception failure)
        {
            journal.Log(failure);
            throw new IOException($"Manual review required / Revisar en Historial · {e.Id} · {failure.Message}", failure);
        }
    }

    /// <summary>Gives a folder the standard Windows icon, whoever changed it. Other desktop.ini settings stay,
    /// and the change can be undone like any other.</summary>
    public Entry Reset(string folder, string? revision = null, Guid? batch = null)
    {
        if (Portable != null) return Portable.Reset(folder, revision, batch);
        Entry result;
        using (var gate = journal.Lock(Journal.LockWait))
        {
            using var lease = FolderLease.Open(folder, journal.Root);
            using var date = new FolderDate(lease, journal);
            var before = FolderLease.Read(lease.Ini);
            if (revision != null && Revision(lease, before) != revision) throw Conflict();
            if (before == null || !DesktopIni.HasIcon(before)) throw new InvalidOperationException("This folder already has the standard icon.");
            var attr = File.GetAttributes(lease.Ini);
            if (attr.HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
            var zone = lease.ReadInternetMark();
            var page = DesktopIni.LegacyCodePage(before);
            DesktopIni.CheckLines(before, page);
            var (priorIcon, priorHash) = ArchivePrior(lease, before);
            var e = new Entry(Guid.NewGuid(), batch ?? Guid.NewGuid(), journal.NextTime(), lease.Folder,
                lease.Identity, File.GetAttributes(lease.Folder), attr, before, DesktopIni.WithoutIcon(before, page), "", "Windows",
                Zone: zone, CodePage: page, PriorIcon: priorIcon, PriorHash: priorHash, Cleared: true, ModifiedBefore: date.Original.Ticks);
            journal.Save(e);
            try
            {
                Replace(lease.Ini, e.Before, e.Expected, zone);
                if (e.Expected != null) FolderLease.SetFileFlags(lease.Ini, attr, e.Expected);
                else File.SetAttributes(lease.Folder, File.GetAttributes(lease.Folder) & ~FileAttributes.ReadOnly);
                if (StandardIconDate(e) is not { } original || !date.TrySet(original)) date.Advance();
                result = e with { State = Phase.Applied, ModifiedAfter = date.Target.Ticks };
                journal.Save(result);
                RemovePrior(lease, result);
            }
            catch
            {
                date.Target = date.Original;
                Recover(lease, e);
                throw;
            }
        }
        WindowsShell.NotifyChanged(result.Folder);
        return result;
    }

    // Like Undo, reuse the cache key for the standard preview when the icon and the directory
    // date still match the history. A new date makes Explorer try a fresh extraction, which
    // can keep returning the generic folder icon for several seconds (issue #25).
    private DateTime? StandardIconDate(Entry change)
    {
        // Every step reads a record from the disk. After this many designs, a new date is enough.
        for (int steps = 0; steps < 64 && change.Zone == null && change.PriorHash != null && change.PriorIcon is { Length: 39 } icon &&
            Guid.TryParseExact(icon.AsSpan(3, 32), "N", out var id); steps++)
        {
            Entry prior;
            try { prior = journal.Load(id); }
            // A copied folder has an icon that this history never made.
            catch (FileNotFoundException) { return null; }
            catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException || IsPathProblem(ex))
            {
                journal.Log(ex);
                return null;
            }
            if (prior.State != Phase.Applied || prior.Cleared || prior.Time >= change.Time ||
                prior.Identity != change.Identity || prior.Zone != null ||
                prior.IconHash != change.PriorHash || !Same(prior.Expected, change.Before) ||
                prior.ModifiedAfter != change.ModifiedBefore ||
                prior.ModifiedBefore <= DateTime.FromFileTimeUtc(0).Ticks || prior.ModifiedBefore > DateTime.MaxValue.Ticks ||
                // FAT keeps dates in steps of two seconds, where a real change could hide.
                prior.ModifiedAfter - prior.ModifiedBefore >= TimeSpan.TicksPerSecond)
                return null;
            if (!DesktopIni.HasIcon(prior.Before, prior.CodePage))
                return new DateTime(prior.ModifiedBefore, DateTimeKind.Utc);
            change = prior;
        }
        return null;
    }

    // The replaced icon moves to the history. The folder keeps one icon, however often it is restyled.
    private (string? Name, string? Hash) ArchivePrior(FolderLease lease, byte[]? before)
    {
        if (DesktopIni.ManagedIcon(before) is not { } name) return default;
        var bytes = FolderLease.Read(Path.Combine(lease.Folder, name), 2_000_000);
        return bytes == null ? default : (name, journal.Archive(bytes));
    }

    // The new design is already in place. A leftover hidden icon is harmless and must not undo it.
    private void RemovePrior(FolderLease lease, Entry e)
    {
        if (e.PriorIcon == null) return;
        try
        {
            var path = Path.Combine(lease.Folder, e.PriorIcon);
            var bytes = FolderLease.Read(path, 2_000_000);
            if (bytes != null && Journal.Hash(bytes) == e.PriorHash && journal.ReadArchived(e.PriorHash) != null) Replace(path, bytes, null);
        }
        catch (Exception ex) when (ex is InvalidDataException || IsPathProblem(ex)) { journal.Log(ex); }
    }

    // An icon is not a change to the user's files, so sorting by date must stay as it was. Explorer finds its
    // cached thumbnails by path and date, though: with the very same date it brings the old picture back.
    // Moving the date by a few milliseconds is invisible in Explorer and enough to discard that thumbnail.
    private sealed class FolderDate(FolderLease lease, Journal journal) : IDisposable
    {
        public DateTime Original { get; } = lease.Modified;
        public DateTime Target { get; set; } = lease.Modified;
        public void Advance()
        {
            // exFAT and FAT store coarser times than NTFS.
            foreach (var step in new[] { 10, 2000 })
            {
                Target = Original.AddMilliseconds(step);
                Set();
                try { Target = lease.Modified; }
                catch (Exception ex) when (IsPathProblem(ex)) { journal.Log(ex); }
                if (Target != Original) return;
            }
        }
        // False when the disk did not keep that very date.
        public bool TrySet(DateTime date)
        {
            Target = date;
            Set();
            try { if (lease.Modified == date) return true; }
            catch (Exception ex) when (IsPathProblem(ex)) { journal.Log(ex); }
            Target = Original;
            return false;
        }
        private void Set()
        {
            try { if (lease.Modified != Target) lease.Modified = Target; }
            catch (Exception ex) when (IsPathProblem(ex)) { journal.Log(ex); }
        }
        public void Dispose() => Set();
    }

    // Explorer can keep drawing a folder's old content preview in Medium/Large icons after desktop.ini
    // changes (issue #6). Keep the journal and directory leases until the Shell is finished.
    // A failed refresh is optional. A changed file is a conflict, even if the API reported success.
    private void SyncExplorerIcon(FolderLease lease, Entry e)
    {
        using var pin = lease.PinIni();
        if (!MatchesFile(lease.Ini, e.After)) throw Conflict();
        if (lease.Folder.Length >= WindowsShell.MaxPath) return;
        var folderAttributes = File.GetAttributes(lease.Folder);
        var iniAttributes = File.GetAttributes(pin);
        try
        {
            RefreshIcon(lease.Folder, e.IconName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            journal.Log(ex);
        }
        if (!MatchesFile(lease.Ini, e.After)) throw Conflict();
        if (File.GetAttributes(pin) != iniAttributes)
            FolderLease.SetFileFlags(lease.Ini, iniAttributes, e.After);
        var current = File.GetAttributes(lease.Folder);
        const FileAttributes shellFlags = FileAttributes.ReadOnly | FileAttributes.System;
        var restored = (current & ~shellFlags) | (folderAttributes & shellFlags);
        if (current != restored) File.SetAttributes(lease.Folder, restored);
    }

    public void Undo(Guid id)
    {
        if (Portable != null) { Portable.Undo(id); return; }
        Entry e;
        using (var gate = journal.Lock(Journal.LockWait))
        {
            e = journal.Load(id);
            if (e.State == Phase.Restored) throw new InvalidOperationException("Already restored");
            using var lease = FolderLease.OpenByIdentity(e.Folder, e.Identity, journal.Root);
            using var date = new FolderDate(lease, journal);
            e = e with { Folder = lease.Folder };
            RestoreLocked(lease, e);
            // Give the exact date back, unless the contents have changed since then.
            if (e.ModifiedBefore != 0 && (e.State != Phase.Applied || date.Original.Ticks == e.ModifiedAfter)) date.Target = new DateTime(e.ModifiedBefore, DateTimeKind.Utc);
            else date.Advance();
        }
        WindowsShell.NotifyChanged(e.Folder);
    }

    /// <summary>The state of a folder, if it is exactly what the history says it should be. Null when somebody else has changed it.</summary>
    internal string? RevisionIf(Entry record, bool applied)
    {
        if (Portable != null) return Portable.RevisionIf(record, applied);
        var (expected, icon, iconHash) = applied
            ? (record.Expected, record.Cleared ? null : record.IconName, record.IconHash)
            : (record.Before, record.PriorIcon, record.PriorHash);
        using var lease = FolderLease.OpenByIdentity(record.Folder, record.Identity, journal.Root);
        var now = FolderLease.Read(lease.Ini);
        if (!Same(now, expected)) return null;
        // The settings may be ours and the picture they show somebody else's.
        if (icon != null && FolderLease.Read(Path.Combine(lease.Folder, icon), 2_000_000) is { } shown && Journal.Hash(shown) != iconHash) return null;
        return Revision(lease, now);
    }

    /// <summary>Undoes every change still in place on the folder of this record, latest first.</summary>
    public int UndoAll(Guid id)
    {
        var identity = journal.Load(id).Identity;
        int done = 0;
        foreach (var e in journal.List().Where(e => e.State != Phase.Restored && e.Identity == identity))
        {
            Undo(e.Id);
            done++;
        }
        return done;
    }

    /// <summary>True when the original folder still exists at its recorded path with the same
    /// volume/file identity. A moved folder, an unplugged volume or a different folder created
    /// at the old path returns false so the UI can offer manual restoration instead of Undo.</summary>
    public bool CanRestoreAtOriginalLocation(Entry entry)
    {
        if (Portable != null) return Portable.Identity(entry.Folder) == entry.Identity;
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
        var bytes = e.Cleared ? null : FolderLease.Read(icon, 2_000_000);
        if (bytes != null && Journal.Hash(bytes) != e.IconHash) throw Conflict();
        bool written = Same(current, e.Expected);
        if (!written && (e.State == Phase.Applied || !Same(current, e.Before))) throw Conflict();
        var priorPath = e.PriorIcon == null ? null : Path.Combine(lease.Folder, e.PriorIcon);
        int priorLength = 0;
        using var priorFile = priorPath == null ? null : FolderLease.PinRead(priorPath, 2_000_000, out priorLength);
        if (priorFile != null && FolderLease.ReadPooled(priorFile, priorLength, Journal.Hash) != e.PriorHash) throw Conflict();
        var prior = priorPath == null || priorFile != null ? null
            : journal.ReadArchived(e.PriorHash!) ?? throw new IOException("The previous icon is missing from the history. Nothing was changed.");
        // Somebody protected the settings. As when applying, that is respected, and before anything is written.
        if (written && File.Exists(lease.Ini) && File.GetAttributes(lease.Ini).HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException("Read-only desktop.ini");
        journal.Save(e with { State = Phase.Restoring });
        // Kept so that the time machine can come forward again. Without it, going back still works.
        if (bytes != null) try { journal.Archive(bytes); } catch (Exception ex) when (IsPathProblem(ex)) { journal.Log(ex); }
        // desktop.ini must never point to an icon that is not there yet.
        if (prior != null)
        {
            Place(priorPath!, prior);
            FolderLease.SetFileFlags(priorPath!, Mark, prior);
        }
        // Keep the archived icon in place too, until desktop.ini points at it.
        using var restoredPrior = prior == null ? null : FolderLease.PinRead(priorPath!, 2_000_000, out priorLength);
        if (prior != null && (restoredPrior == null || FolderLease.ReadPooled(restoredPrior, priorLength, Journal.Hash) != e.PriorHash)) throw Conflict();
        // The original settings never appear on disk without their Internet mark.
        if (written) Replace(lease.Ini, e.Expected, e.Before, e.Zone);
        if (e.Zone != null && lease.ReadInternetMark() == null) FolderLease.WriteInternetMark(lease.Ini, e.Zone);
        if (e.Before != null) FolderLease.SetFileFlags(lease.Ini, e.IniAttributes, e.Before);
        var attr = File.GetAttributes(lease.Folder);
        File.SetAttributes(lease.Folder, (attr & ~FileAttributes.ReadOnly) | (e.Attributes & FileAttributes.ReadOnly));
        if (bytes != null) Replace(icon, bytes, null);
        journal.Save(e with { State = Phase.Restored, Undone = journal.NextTime() });
    }

    private static bool Same(byte[]? a, byte[]? b) => a == null ? b == null : b != null && a.AsSpan().SequenceEqual(b);
    // Keep the original snapshot, but compare both independent re-reads in leased buffers.
    private static bool MatchesFile(string path, byte[]? expected) => expected == null
        ? FolderLease.Read(path, 2_000_000) == null
        : FolderLease.ReadPooled(path, 2_000_000, contents => contents.SequenceEqual(expected));
    private static IOException Conflict() => new("External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original.");

    // The final name only ever holds the whole file. Half an icon would look like somebody else's
    // and block its own recovery. It never replaces a file that is already there.
    private void Place(string path, byte[] data, byte[]? mark = null)
    {
        var temp = Path.Combine(Path.GetDirectoryName(path)!, $".cm-{Guid.NewGuid():N}.tmp");
        try
        {
            WriteFile(temp, data);
            if (mark != null) FolderLease.WriteInternetMark(temp, mark);
            File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }

    // Keep the displaced file until its contents have been compared again.
    // If a concurrent writer won, give its bytes back or retain the sidecar.
    private void Replace(string path, byte[]? expected, byte[]? next, byte[]? mark = null)
    {
        if (!MatchesFile(path, expected)) throw Conflict();
        if (expected == null) { if (next != null) Place(path, next, mark); return; }
        var temp = Path.Combine(Path.GetDirectoryName(path)!, $".cm-{Guid.NewGuid():N}.tmp");
        var backup = temp + ".bak";
        try
        {
            if (next != null) WriteFile(temp, next);
            if (next != null && mark != null) FolderLease.WriteInternetMark(temp, mark);
            if (next == null) File.Move(path, backup);
            else
                try { File.Replace(temp, path, backup); }
                catch (IOException) when (!File.Exists(path) && File.Exists(backup))
                {
                    // Windows can fail after moving the original away and before putting the new file there.
                    File.Move(backup, path);
                    throw;
                }
            if (!MatchesFile(backup, expected))
            {
                if (next == null) File.Move(backup, path);
                else if (Same(FolderLease.Read(path), next)) File.Replace(backup, path, null);
                throw Conflict();
            }
            // Its contents are ours and the history has them. A copy program may have marked it read-only, and it would stay there forever.
            var marks = File.GetAttributes(backup);
            if (marks.HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(backup, marks & ~FileAttributes.ReadOnly);
            File.Delete(backup);
        }
        finally { if (next != null) File.Delete(temp); }
    }

    private static void CheckIcon(byte[] data)
    {
        if (data.Length is < 22 or > 2_000_000 || BinaryPrimitives.ReadUInt32LittleEndian(data) != 65536)
            throw new InvalidDataException("ICO");
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4));
        // Explorer asks for 16, 48 and 96 px multiplied by the display scale. Every common result has its own drawing.
        // Until 1.2 there were seven, and the time machine has to be able to put those icons back.
        ReadOnlySpan<int> sizes = count == 7 ? [16, 24, 32, 48, 64, 128, 256] : [16, 20, 24, 28, 32, 40, 48, 60, 64, 72, 96, 128, 256];
        if (count != sizes.Length || data.Length < 6 + count * 16) throw new InvalidDataException("ICO table");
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
