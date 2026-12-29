using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace Studio.Core.Unix;

public enum SlotKind { File, Metadata, FinderFlag }

/// <summary>One place that a design changes. Small previous contents are kept here; a previous icon waits in the
/// history's icon archive. The new contents are known by their hash, which is all that Undo needs.</summary>
public sealed record UnixSlot(SlotKind Kind, string Name, byte[]? Before, string? BeforeHash, string? AfterHash, int Mode = 0, UnixFileMetadata? FileMetadata = null);

public sealed record UnixChange(UnixSlot[] Slots)
{
    // A backup can be damaged or made on a different platform. Before any restore, check that the slots
    // are the ones this operation could have written, in the order it would have written them.
    internal bool IsValid(Entry entry)
    {
        if (!Enum.IsDefined(entry.State) || (entry.State == Phase.Restored) != (entry.Undone != null) ||
            entry.Id == Guid.Empty || !UnixFolder.ValidIdentity(entry.Folder, entry.Identity) ||
            (entry.Cleared ? entry.IconHash != "" : !IsHash(entry.IconHash)) ||
            Slots is not { Length: > 0 and <= 5 } || !Slots.All(Valid) ||
            Slots.Select(s => s.Name).Distinct(StringComparer.Ordinal).Count() != Slots.Length)
            return false;

        var prior = Slots.SingleOrDefault(s => s.Name == entry.PriorIcon);
        if (entry.PriorIcon != null && prior is not { Kind: SlotKind.File, Before: null, BeforeHash: not null } ||
            prior?.BeforeHash != entry.PriorHash) return false;

        if (OperatingSystem.IsMacOS())
        {
            var order = entry.Cleared ? new[] { FinderIcon.InfoAttribute, FinderIcon.Name } : [FinderIcon.Name, FinderIcon.InfoAttribute];
            return InOrder(order) && (prior != null) == Slots.Any(s => s.Name == FinderIcon.Name && s.BeforeHash != null) &&
                Slots.All(s => (s.AfterHash == null) == entry.Cleared && (s.Kind != SlotKind.FinderFlag ||
                    (s.AfterHash == null || s.AfterHash == Journal.Hash([1])) && (s.Before == null || s.Before.AsSpan().SequenceEqual(new byte[] { 1 }))));
        }

        string icon = UnixEngine.IconName(entry.Id);
        var settings = Slots.SingleOrDefault(s => s.Name == DirectoryEntry.Name);
        var ownIcon = Slots.SingleOrDefault(s => s.Name == icon);
        try
        {
            string? oldIcon = UnixEngine.Managed(settings?.Before);
            if (prior != null && (prior.Name != oldIcon || prior.Name == icon || prior.AfterHash != null)) return false;
            if (entry.Cleared)
            {
                if (ownIcon != null || !InOrder(DirectoryEntry.Name, GvfsMetadata.Icon, UnixEngine.ThunarIcon, oldIcon)) return false;
                if (settings != null && (settings.Before == null || settings.AfterHash != UnixFolder.Hash(DirectoryEntry.WithoutIcon(settings.Before))))
                    return false;
            }
            else
            {
                if (!InOrder(icon, GvfsMetadata.Icon, UnixEngine.ThunarIcon, DirectoryEntry.Name, oldIcon) ||
                    ownIcon is not { BeforeHash: null, AfterHash: not null } || settings == null ||
                    settings.AfterHash != Journal.Hash(DirectoryEntry.RecordedIcon(settings.Before, "./" + icon))) return false;
            }
        }
        catch (InvalidDataException) { return false; }

        foreach (var slot in Slots.Where(s => s.Kind == SlotKind.Metadata))
        {
            if (entry.Cleared && slot.AfterHash != null || !entry.Cleared && slot.AfterHash == null) return false;
            if (entry.Cleared) continue;
            if (slot.Name == GvfsMetadata.Icon && slot.AfterHash != Journal.Hash(Encoding.UTF8.GetBytes(icon))) return false;
            // Earlier versions stored the new path here once Undo started, but kept the old absolute value's hash.
            if (slot.Name == UnixEngine.ThunarIcon && entry.State is Phase.Pending or Phase.Applied &&
                slot.AfterHash != Journal.Hash(Encoding.UTF8.GetBytes(Path.Combine(entry.Folder, icon)))) return false;
        }

        return Slots.All(s => s.Kind != SlotKind.File || s.Name == DirectoryEntry.Name || s == ownIcon || s == prior);
    }

    bool InOrder(params string?[] names) =>
        Slots.Select(s => s.Name).SequenceEqual(names.Where(n => n != null && Slots.Any(s => s.Name == n)));

    static bool IsHash(string h) => h.Length == 64 && h.All(char.IsAsciiHexDigitUpper);
    static bool Valid(UnixSlot? s) => s is { Name: { Length: > 0 } } && Enum.IsDefined(s.Kind) &&
        (s.FileMetadata == null || s.Kind == SlotKind.File && s.BeforeHash != null && s.Mode == s.FileMetadata.Mode && s.FileMetadata.IsValid) &&
        s.Mode is >= 0 and <= 0x1FF && (s.Kind == SlotKind.File || s.Mode == 0) &&
        (s.BeforeHash == null || IsHash(s.BeforeHash)) && (s.AfterHash == null || IsHash(s.AfterHash)) &&
        s.BeforeHash != s.AfterHash && (s.Before == null || Journal.Hash(s.Before) == s.BeforeHash) &&
        s.Kind switch
        {
            SlotKind.File when OperatingSystem.IsMacOS() => s.Name == FinderIcon.Name && s.Before == null,
            SlotKind.File when s.Name == DirectoryEntry.Name => s.Before is { Length: <= DirectoryEntry.Limit } || s.BeforeHash == null,
            SlotKind.File => UnixEngine.IsManaged(s.Name) && s.Before == null,
            SlotKind.Metadata => OperatingSystem.IsLinux() && s.Name is GvfsMetadata.Icon or UnixEngine.ThunarIcon &&
                (s.BeforeHash == null || s.Before is { Length: <= 8192 } && !s.Before.AsSpan().Contains((byte)0)),
            _ => OperatingSystem.IsMacOS() && s.Name == FinderIcon.InfoAttribute &&
                (s.BeforeHash == null || s.Before is [1])
        };
}

/// <summary>The transaction engine for Linux and macOS. Same contract as on Windows: the record is saved before the
/// first write, nothing is replaced unless it still matches, and Undo gives back exactly what was there.</summary>
internal sealed partial class UnixEngine(Journal journal)
{
    internal const string ThunarIcon = "metadata::thunar-custom-icon-name";
    const int IconLimit = 4_000_000;
    [GeneratedRegex(@"^\.cm-[0-9a-f]{32}\.png\z", RegexOptions.CultureInvariant)] private static partial Regex ManagedName();
    internal static bool IsManaged(string name) => ManagedName().IsMatch(name);
    internal static string IconName(Guid id) => $".cm-{id:N}.png";
    internal static IOException Conflict() => new("External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original.");
    static readonly bool Mac = OperatingSystem.IsMacOS();
    // Tests use it to stop between two writes.
    internal Action<UnixSlot>? BeforeWrite { get; set; }
    internal Func<string, bool> MetadataSupported { get; init; } = GvfsMetadata.Supported;
    internal Func<string, string, string?> ReadMetadata { get; init; } = GvfsMetadata.Get;
    internal Action<string, string?, string> SetMetadata { get; init; } = GvfsMetadata.Set;

    static bool IsPathProblem(Exception ex) => ex is IOException or UnauthorizedAccessException or ArgumentException;
    static byte[]? Bytes(string? text) => text == null ? null : Encoding.UTF8.GetBytes(text);

    static int RecoveryLimit(string name) => name == DirectoryEntry.Name ? DirectoryEntry.RecoveryLimit : IconLimit;

    byte[]? Current(UnixFolder folder, SlotKind kind, string name) => kind switch
    {
        SlotKind.File => folder.ReadFile(name, RecoveryLimit(name))?.Data,
        SlotKind.Metadata => Bytes(ReadMetadata(folder.Folder, name)),
        _ => folder.FinderFlag ? [1] : null
    };

    static bool FileMatches(UnixFolder folder, UnixSlot slot, string? hash) =>
        UnixFile.Matches(folder.ReadFile(slot.Name, RecoveryLimit(slot.Name)), hash, slot.FileMetadata, slot.Mode);

    void Write(UnixFolder folder, UnixSlot slot, string? expected, byte[]? next, int mode)
    {
        BeforeWrite?.Invoke(slot);
        if (slot.Kind == SlotKind.File)
        {
            folder.Replace(slot.Name, expected, next, mode, RecoveryLimit(slot.Name), slot.FileMetadata, slot.FileMetadata, slot.Mode);
            return;
        }
        if (UnixFolder.Hash(Current(folder, slot.Kind, slot.Name)) != expected) throw Conflict();
        if (slot.Kind == SlotKind.Metadata)
        {
            if (!folder.StillAtPath()) throw Conflict();
            SetMetadata(folder.Folder, next == null ? null : Encoding.UTF8.GetString(next), slot.Name);
        }
        else folder.FinderFlag = next != null;
    }

    sealed record State(UnixFile? Settings, byte[]? Metadata, UnixFile? Finder, bool Flag, bool Desktop, UnixFile? Icon = null)
    {
        internal byte[]? Entry => Settings?.Data;
        internal bool HasIcon => Flag || Metadata != null || DirectoryEntry.Icon(Entry) != null;
        internal bool HasFile => Entry != null || Finder != null;
        internal string Revision(UnixFolder f)
        {
            static string FileRevision(UnixFile? file) => file == null ? "-" : file.Hash + ":" + file.Metadata.Revision;
            return $"{f.Identity}/{FileRevision(Settings)}/{UnixFolder.Hash(Metadata) ?? "-"}/{FileRevision(Finder)}/{Flag}/{FileRevision(Icon)}";
        }
    }
    // An earlier change may have been cut off with a file set aside. Its record knows the contents and metadata.
    void Recover(UnixFolder folder)
    {
        string name = Mac ? FinderIcon.Name : DirectoryEntry.Name;
        var known = journal.List().Where(e => e.State != Phase.Restored && e.Unix != null && e.Identity == folder.Identity)
            .SelectMany(e => e.Unix!.Slots).Where(s => s.Kind == SlotKind.File && s.Name == name)
            .SelectMany(s => new[] { (s.BeforeHash, s.FileMetadata), (s.AfterHash, s.FileMetadata) });
        folder.RecoverFile(name, RecoveryLimit(name), known);
    }
    State Look(UnixFolder folder, int directoryLimit = DirectoryEntry.Limit)
    {
        if (Mac) return new(null, null, folder.ReadFile(FinderIcon.Name, IconLimit), folder.FinderFlag, false);
        bool desktop = MetadataSupported(folder.Folder);
        var settings = folder.ReadFile(DirectoryEntry.Name, directoryLimit);
        string? managed;
        try { managed = Managed(settings?.Data); } catch (InvalidDataException) { managed = null; }
        var icon = managed == null ? null : folder.ReadFile(managed, IconLimit);
        return new(settings, desktop ? Current(folder, SlotKind.Metadata, GvfsMetadata.Icon) : null, null, false, desktop, icon);
    }

    // The managed icon that the folder shows now, if any.
    internal static string? Managed(byte[]? entry) => DirectoryEntry.Icon(entry) is { } value && value.StartsWith("./", StringComparison.Ordinal) && IsManaged(value[2..]) ? value[2..] : null;

    Entry CheckManaged(UnixFolder folder, Guid id)
    {
        var entry = journal.Load(id);
        if (entry.State != Phase.Applied || entry.Cleared || entry.Identity != folder.Identity || entry.Unix == null || !entry.Unix.Slots.All(s => Matches(folder, entry, s, applied: true))) throw Conflict();
        return entry;
    }
    // Outside a desktop session the metadata cannot be read. The files in the folder still can. Metadata is stored by
    // path, so a rename from a terminal loses it: missing is not the same as changed.
    bool Matches(UnixFolder folder, Entry entry, UnixSlot slot, bool applied)
    {
        string? hash = applied ? slot.AfterHash : slot.BeforeHash;
        if (slot.Kind == SlotKind.File) return FileMatches(folder, slot, hash);
        if (slot.Kind == SlotKind.Metadata && !MetadataSupported(folder.Folder)) return true;
        var now = UnixFolder.Hash(Current(folder, slot.Kind, slot.Name));
        return now == hash || slot.Kind == SlotKind.Metadata && (now == null || applied && MatchesAfter(folder, entry, slot, now));
    }

    static bool MatchesAfter(UnixFolder folder, Entry entry, UnixSlot slot, string? now) => now == slot.AfterHash ||
        slot.Kind == SlotKind.Metadata && slot.Name == ThunarIcon && now != null && !entry.Cleared && slot.AfterHash != null &&
        now == UnixFolder.Hash(Bytes(Path.Combine(folder.Folder, IconName(entry.Id))));

    internal IReadOnlyList<Target> Plan(IEnumerable<string> roots, bool recursive, CancellationToken token)
    {
        var queued = new HashSet<string>(FolderPaths.Comparer);
        var queue = new Queue<string>();
        void Enqueue(string folder)
        {
            if (!queued.Add(folder)) return;
            if (queued.Count > 10_000) throw new InvalidOperationException("10,000 folder limit");
            queue.Enqueue(folder);
        }
        foreach (var root in roots) { token.ThrowIfCancellationRequested(); Enqueue(root); }
        var visited = new HashSet<string>(FolderPaths.Comparer);
        var result = new List<Target>();
        while (queue.TryDequeue(out var path))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var folder = UnixFolder.Open(path, journal.Root);
                if (!visited.Add(folder.Folder)) continue;
                var state = Look(folder);
                // Reject now what could not be edited later.
                DirectoryEntry.WithIcon(state.Entry, "./.cm-00000000000000000000000000000000.png");
                if (recursive)
                    foreach (var sub in Directory.EnumerateDirectories(folder.Folder))
                    {
                        token.ThrowIfCancellationRequested();
                        if (Engine.SkipInside(sub) || Native.InspectPath(sub) is not { IsDirectory: true } || Mac && IsPackage(sub)) continue;
                        Enqueue(sub);
                    }
                result.Add(new(folder.Folder, state.HasFile, Revision: state.Revision(folder), HasIcon: state.HasIcon, InGitRepository: GitExclude.InRepository(folder.Folder)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not InvalidOperationException) { result.Add(new(path, false, ex.Message)); }
        }
        return result;
    }
    // Finder shows these folders as one document.
    static bool IsPackage(string path) => Path.GetExtension(path).ToLowerInvariant() is ".app" or ".bundle" or ".framework" or ".photoslibrary" or ".musiclibrary" or ".rtfd" or ".xcodeproj";

    internal IReadOnlyList<Target> PlanManaged(IReadOnlyList<Entry> current, CancellationToken token)
    {
        var targets = new List<Target>();
        foreach (var e in current.Where(e => !e.Cleared))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var folder = UnixFolder.OpenByIdentity(e.Folder, e.Identity, journal.Root);
                var entry = CheckManaged(folder, e.Id);
                targets.Add(new(folder.Folder, true, null, Look(folder).Revision(folder), true, e.Id, entry.Symbol, GitExclude.InRepository(folder.Folder)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { targets.Add(new(e.Folder, false, ex.Message)); }
        }
        return targets;
    }

    internal T Inspect<T>(Target target, Func<string, T> inspect)
    {
        using var folder = UnixFolder.Open(target.Folder, journal.Root);
        if (target.Revision != Look(folder).Revision(folder)) throw Conflict();
        return inspect(folder.Folder);
    }
    internal string? Identity(string path)
    {
        try { using var folder = UnixFolder.Open(path, journal.Root); return folder.Identity; }
        catch (Exception ex) when (IsPathProblem(ex)) { return null; }
    }
    internal string? Locate(Entry entry)
    {
        try { using var folder = UnixFolder.OpenByIdentity(entry.Folder, entry.Identity, journal.Root); return folder.Folder; }
        catch (Exception ex) when (IsPathProblem(ex)) { return null; }
    }

    /// <summary>The state of a folder, if it is exactly what the history says it should be. Null when somebody else has changed it.</summary>
    internal string? RevisionIf(Entry record, bool applied)
    {
        if (record.Unix == null) return null;
        using var folder = UnixFolder.OpenByIdentity(record.Folder, record.Identity, journal.Root);
        try
        {
            foreach (var slot in record.Unix.Slots)
                if (!Matches(folder, record, slot, applied)) return null;
            return Look(folder, DirectoryEntry.RecoveryLimit).Revision(folder);
        }
        catch (InvalidDataException) { return null; }
    }

    internal static Dictionary<int, byte[]> Pictures(byte[] ico)
    {
        var pictures = new Dictionary<int, byte[]>();
        int count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        for (int i = 0; i < count; i++)
        {
            var item = ico.AsSpan(6 + i * 16);
            pictures[item[0] == 0 ? 256 : item[0]] = ico.AsSpan(BinaryPrimitives.ReadInt32LittleEndian(item[12..]), BinaryPrimitives.ReadInt32LittleEndian(item[8..])).ToArray();
        }
        return pictures;
    }

    // Builds a slot from what is there now. Icons go to the archive, because a record should stay small.
    UnixSlot Slot(UnixFolder folder, SlotKind kind, string name, byte[]? after, UnixFile? file)
    {
        var before = kind == SlotKind.File ? file?.Data : Current(folder, kind, name);
        bool icon = kind == SlotKind.File && name != DirectoryEntry.Name;
        if (icon && before != null) journal.Archive(before);
        return new(kind, name, icon ? null : before, UnixFolder.Hash(before), UnixFolder.Hash(after), file?.Metadata.Mode ?? (kind == SlotKind.File && after != null ? 0x1A4 : 0), file?.Metadata);
    }

    internal Entry Apply(Job job, Guid? batch)
    {
        using var gate = journal.Lock(Journal.LockWait);
        using var folder = UnixFolder.Open(job.Folder, journal.Root);
        Recover(folder);
        var state = Look(folder);
        if (job.Revision != null && state.Revision(folder) != job.Revision) throw Conflict();
        if (job.ManagedId is Guid expected) CheckManaged(folder, expected);
        var id = Guid.NewGuid();
        var pictures = Pictures(job.Icon);
        var plan = new List<(UnixSlot Slot, byte[]? After)>();
        void Add(SlotKind kind, string name, byte[]? after, UnixFile? file = null)
        {
            var slot = Slot(folder, kind, name, after, file);
            if (slot.BeforeHash != slot.AfterHash) plan.Add((slot, after));
        }
        if (Mac)
        {
            Add(SlotKind.File, FinderIcon.Name, FinderIcon.Pack(FinderIcon.FileInfo(), FinderIcon.Fork(FinderIcon.Icns(pictures))), state.Finder);
            Add(SlotKind.FinderFlag, FinderIcon.InfoAttribute, [1]);
        }
        else
        {
            string name = IconName(id);
            var settings = DirectoryEntry.WithIcon(state.Entry, "./" + name);
            Add(SlotKind.File, name, pictures[256]);
            // Metadata before .directory, for the same reason as in Reset.
            if (state.Desktop)
            {
                Add(SlotKind.Metadata, GvfsMetadata.Icon, Bytes(name));
                Add(SlotKind.Metadata, ThunarIcon, Bytes(Path.Combine(folder.Folder, name)));
            }
            Add(SlotKind.File, DirectoryEntry.Name, settings, state.Settings);
            // The folder keeps one icon, however often it is restyled.
            if (Managed(state.Entry) is { } prior && state.Icon != null) Add(SlotKind.File, prior, null, state.Icon);
        }
        return Commit(folder, plan, new(id, batch ?? Guid.NewGuid(), journal.NextTime(), folder.Folder, folder.Identity, 0, 0, null, [], Journal.Hash(job.Icon), job.Style, Symbol: job.Symbol), job.Icon);
    }

    internal Entry Reset(string path, string? revision, Guid? batch)
    {
        using var gate = journal.Lock(Journal.LockWait);
        using var folder = UnixFolder.Open(path, journal.Root);
        Recover(folder);
        var state = Look(folder);
        if (revision != null && state.Revision(folder) != revision) throw Conflict();
        if (!state.HasIcon) throw new InvalidOperationException("This folder already has the standard icon.");
        var plan = new List<(UnixSlot Slot, byte[]? After)>();
        void Add(SlotKind kind, string name, byte[]? after, UnixFile? file = null)
        {
            var slot = Slot(folder, kind, name, after, file);
            if (slot.BeforeHash != slot.AfterHash) plan.Add((slot, after));
        }
        if (Mac)
        {
            Add(SlotKind.FinderFlag, FinderIcon.InfoAttribute, null);
            Add(SlotKind.File, FinderIcon.Name, null, state.Finder);
        }
        else
        {
            // The file first: while it names an icon, the file manager extension would write the metadata again.
            if (state.Entry != null) Add(SlotKind.File, DirectoryEntry.Name, DirectoryEntry.WithoutIcon(state.Entry), state.Settings);
            if (state.Desktop) { Add(SlotKind.Metadata, GvfsMetadata.Icon, null); Add(SlotKind.Metadata, ThunarIcon, null); }
            if (Managed(state.Entry) is { } prior && state.Icon != null) Add(SlotKind.File, prior, null, state.Icon);
        }
        return Commit(folder, plan, new(Guid.NewGuid(), batch ?? Guid.NewGuid(), journal.NextTime(), folder.Folder, folder.Identity, 0, 0, null, [], "", "Windows", Cleared: true));
    }

    static int Mode(UnixSlot slot) => slot.FileMetadata?.Mode ?? (slot.Mode == 0 ? 0x1A4 : slot.Mode);

    Entry Commit(UnixFolder folder, List<(UnixSlot Slot, byte[]? After)> plan, Entry draft, byte[]? sourceIcon = null)
    {
        long original = folder.Modified;
        var archived = plan.FirstOrDefault(p => p.Slot is { Before: null, BeforeHash: not null }).Slot;
        var entry = draft with { Unix = new([.. plan.Select(p => p.Slot)]), PriorIcon = archived?.Name, PriorHash = archived?.BeforeHash, ModifiedBefore = original };
        if (!entry.IsValid) throw new InvalidDataException("Invalid history record");
        journal.Save(entry);
        int written = 0;
        try
        {
            foreach (var (slot, after) in plan) { Write(folder, slot, slot.BeforeHash, after, Mode(slot)); written++; }
            folder.Sync();
            // An icon is not a change to the user's files: the date moves only enough for file managers to look again.
            Thumbnails.Forget(folder.Folder);
            long target = Advance(folder, original);
            var result = entry with { State = Phase.Applied, ModifiedAfter = target };
            journal.Save(result);
            // Kept so that the time machine can repaint this design again on Unix, where the folder only stores a single frame.
            if (sourceIcon != null) try { journal.Archive(sourceIcon); } catch (Exception ex) when (IsPathProblem(ex)) { journal.Log(ex); }
            if (!entry.Cleared) GitExclude.TryAdd(folder.Folder, journal.Root);
            return result;
        }
        catch
        {
            try
            {
                // A place that was never written may hold somebody's new edit. It is not part of the repair.
                if (written < plan.Count && Matches(folder, entry, plan[written].Slot, applied: true)) written++;
                Restore(folder, entry, written);
                folder.Modified = original;
            }
            catch (Exception failure)
            {
                journal.Log(failure);
                throw new IOException($"Manual review required / Revisar en Historial · {entry.Id} · {failure.Message}", failure);
            }
            throw;
        }
    }
    static long Advance(UnixFolder folder, long original)
    {
        // Dolphin compares modification times in whole seconds. FAT and exFAT can store even coarser times.
        long minimumStep = Mac ? 10_000_000L : 1_000_000_000L;
        foreach (long step in new[] { minimumStep, 2_000_000_000L })
        {
            folder.Modified = original + step;
            if (folder.Modified is var now && now != original) return now;
        }
        return original;
    }

    internal void Undo(Guid id)
    {
        using var gate = journal.Lock(Journal.LockWait);
        var e = journal.Load(id);
        if (e.State == Phase.Restored) throw new InvalidOperationException("Already restored");
        if (e.Unix == null) throw new IOException("This record belongs to Windows. Undo it there. / Este cambio se hizo en Windows. Deshazlo allí.");
        using var folder = UnixFolder.OpenByIdentity(e.Folder, e.Identity, journal.Root);
        long now = folder.Modified;
        Restore(folder, e);
        Thumbnails.Forget(folder.Folder);
        // Give the exact date back, unless the contents have changed since then.
        if (e.State != Phase.Applied || now == e.ModifiedAfter) folder.Modified = e.ModifiedBefore; else Advance(folder, now);
    }

    void Restore(UnixFolder folder, Entry e, int count = int.MaxValue)
    {
        var steps = new List<(UnixSlot Slot, string? Now, byte[]? Before)>();
        // Look at every place before touching the first one.
        foreach (var slot in e.Unix!.Slots.Take(count).Reverse())
        {
            if (slot.Kind == SlotKind.Metadata && !MetadataSupported(folder.Folder))
            {
                // Without GLib nothing here reads metadata. With it, a session is missing: undoing half would lose the user's own icon.
                if (!GvfsMetadata.Installed) continue;
                throw new IOException("Desktop metadata is unavailable.");
            }
            string? now;
            if (slot.Kind == SlotKind.File)
            {
                folder.RecoverFile(slot.Name, RecoveryLimit(slot.Name), [(slot.BeforeHash, slot.FileMetadata), (slot.AfterHash, slot.FileMetadata)]);
                var file = folder.ReadFile(slot.Name, RecoveryLimit(slot.Name));
                if (file != null && (!file.Metadata.Matches(slot.FileMetadata) || slot.Mode != 0 && file.Metadata.Mode != slot.Mode)) throw Conflict();
                now = file?.Hash;
            }
            else now = UnixFolder.Hash(Current(folder, slot.Kind, slot.Name));
            if (now == slot.BeforeHash && e.State != Phase.Applied) continue;
            bool lost = now == null && slot.Kind == SlotKind.Metadata;
            if (!MatchesAfter(folder, e, slot, now) && !lost) throw Conflict();
            if (lost && slot.BeforeHash == null) continue;
            var before = slot.Before ?? (slot.BeforeHash == null ? null
                : journal.ReadArchived(slot.BeforeHash) ?? throw new IOException("The previous icon is missing from the history. Nothing was changed."));
            steps.Add((slot, now, before));
        }
        journal.Save(e with { State = Phase.Restoring });
        foreach (var (slot, now, before) in steps) Write(folder, slot, now, before, Mode(slot));
        folder.Sync();
        journal.Save(e with { State = Phase.Restored, Undone = journal.NextTime() });
    }

    /// <summary>Writes the desktop metadata again for folders that lost it, for example after a "mv" in a terminal. The
    /// installed extension does it while browsing; this covers the AppImage. Nothing inside the folder changes.</summary>
    internal void RefreshMetadata()
    {
        using var gate = journal.Lock(Journal.LockWait);
        var current = journal.List().Where(e => e.State != Phase.Restored && e.Unix != null).DistinctBy(e => e.Identity);
        foreach (var e in current.Where(e => e is { Cleared: false, State: Phase.Applied }).Take(500))
        {
            var slots = e.Unix!.Slots.Where(s => s.Kind == SlotKind.Metadata && s.AfterHash != null).ToArray();
            if (slots.Length == 0) continue;
            try
            {
                using var folder = UnixFolder.OpenByIdentity(e.Folder, e.Identity, journal.Root);
                // Only for a folder that moved. In its old place, missing metadata means that the user removed the icon.
                if (FolderPaths.Comparer.Equals(folder.Folder, e.Folder) || !MetadataSupported(folder.Folder)) continue;
                CheckManaged(folder, e.Id);
                string icon = IconName(e.Id);
                foreach (var slot in slots)
                    if (Current(folder, slot.Kind, slot.Name) == null)
                        Write(folder, slot, null, Bytes(slot.Name == GvfsMetadata.Icon ? icon : Path.Combine(folder.Folder, icon)), 0);
            }
            catch (Exception ex) when (IsPathProblem(ex) || ex is InvalidDataException) { }
        }
    }

    internal Entry CreateStyledFolder(string parentPath, string name, string style, byte[] icon, string symbol)
    {
        using var parent = UnixFolder.Open(parentPath, journal.Root);
        parent.CreateChild(name);
        try { return Apply(new Job(Path.Combine(parent.Folder, name), style, icon, Symbol: symbol), null); }
        catch { parent.RemoveEmptyChild(name); throw; }
    }
}
