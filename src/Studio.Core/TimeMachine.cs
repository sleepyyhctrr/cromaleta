namespace Studio.Core;

/// <summary>A stop of the time machine: one batch of changes on folders.</summary>
public sealed record Era(Guid Batch, DateTimeOffset Time, DateTimeOffset Ended, string Title, int Folders, bool Undone);

/// <summary>How a folder looked. Without a record it was as Cromaleta found it.</summary>
public sealed record FolderLook(string Identity, string Folder, Entry? Entry);

public enum FolderMove { Undo, Repaint, IconLost, NotFound, Changed }
/// <summary>What a folder needs to look as it did: taking back its later changes, or having an old design again.</summary>
/// <param name="Revision">What the folder held when it was planned. It must still hold it to be painted.</param>
public sealed record FolderStep(string Folder, FolderMove Move, Entry? Look, IReadOnlyList<Guid> Undo, string? Revision = null)
{
    /// <summary>The folder it is about, as in <see cref="FolderLook"/>. Two folders can have had the same path.</summary>
    public string Identity { get; init; } = "";
    public bool Possible => Move is FolderMove.Undo or FolderMove.Repaint;
}

/// <summary>A trip, before it is made. Nothing has been written.</summary>
public sealed record Trip(DateTimeOffset To, IReadOnlyList<FolderStep> Folders)
{
    public bool Empty => Folders.Count == 0;
}
public sealed record Arrival(IReadOnlyList<Outcome> Folders);

/// <summary>The look of folders through time. It reads the history of folders, shows how
/// everything was at any instant, and goes there with the guarantees of the engine.</summary>
public sealed class TimeMachine(Engine folders)
{
    /// <summary>Before anything Cromaleta did.</summary>
    public static readonly DateTimeOffset Origin = DateTimeOffset.MinValue;
    public static readonly DateTimeOffset Now = DateTimeOffset.MaxValue;

    public IReadOnlyList<Era> Eras()
    {
        var batches = folders.History.List().Where(e => e.State != Phase.Pending && !Failed(e)).ToLookup(e => e.Batch);
        return [.. batches.Select(b =>
        {
            var entries = b.ToArray();
            var times = entries.Select(e => e.Time).ToArray();
            string title = string.Join(" · ", entries.Select(e => e.Style).Where(s => s.Length > 0).Distinct().Take(3));
            return new Era(b.Key, times.Min(), times.Max(), title, entries.Select(Key).Distinct().Count(),
                entries.All(e => e.State == Phase.Restored));
        }).OrderBy(e => e.Ended)];
    }

    /// <summary>What tells a folder from another. Records of the first versions knew it by a shorter identity, which two folders could share.</summary>
    public static string Key(Entry e) => e.Identity.Length < 20 ? e.Identity + "|" + e.Folder.ToUpperInvariant() : e.Identity;
    // Taken back at once because it could not be finished. It was never there.
    // The records of the first versions keep no dates at all, which is another matter.
    private static bool Failed(Entry e) => e is { State: Phase.Restored, ModifiedBefore: not 0, ModifiedAfter: 0 };

    /// <summary>Every folder Cromaleta has ever changed, as it was at an instant.</summary>
    public IReadOnlyList<FolderLook> FoldersAt(DateTimeOffset time) => FoldersAt(folders.History.List(), time);
    private static List<FolderLook> FoldersAt(IReadOnlyList<Entry> history, DateTimeOffset time)
    {
        // Older versions did not note when something was taken back. It is taken to have lasted until the next batch: it is seen in its own moment.
        DateTimeOffset Until(Entry e) => e.Undone ?? history.Where(o => o.Batch != e.Batch && o.Time > e.Time).Select(o => o.Time).DefaultIfEmpty(DateTimeOffset.MaxValue).Min();
        return [.. history.GroupBy(Key).Select(g => new FolderLook(g.Key, g.First().Folder, g.FirstOrDefault(e => e.Time <= time && !Failed(e) && (e.State != Phase.Restored || Until(e) > time))))];
    }

    /// <summary>The icon a record put on its folder, from the history or from the folder itself.</summary>
    public byte[]? IconOf(Entry entry)
    {
        try
        {
            if (entry.Cleared) return null;
            if (folders.History.ReadArchived(entry.IconHash) is { } kept) return kept;
            var bytes = FolderLease.Read(Path.Combine(folders.Locate(entry) ?? entry.Folder, entry.IconName), 2_000_000);
            return bytes != null && Journal.Hash(bytes) == entry.IconHash ? bytes : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { return null; }
    }

    /// <summary>What going to an instant would take.</summary>
    public Trip Plan(DateTimeOffset to)
    {
        var steps = new List<FolderStep>();
        var history = folders.History.List();
        var records = history.ToLookup(Key);
        foreach (var (key, folder, look) in FoldersAt(history, to))
        {
            var chain = records[key].Where(e => e.State != Phase.Restored).ToList(); // The latest first.
            // Having it again made another record of the same design. What counts is what the folder shows.
            int stop = look == null ? chain.Count : chain.FindIndex(e => e.Id == look.Id || e.Cleared == look.Cleared && e.IconHash == look.IconHash);
            if (stop == 0) continue;
            steps.Add(Step(records[key].First(), folder, look, chain, stop, records[key]) with { Identity = key });
        }
        return new(to, steps);
    }

    private FolderStep Step(Entry any, string folder, Entry? look, List<Entry> chain, int stop, IEnumerable<Entry> all)
    {
        // What it should hold now: its last change or, with none in place, what was there before the last one that was taken back.
        var last = chain.Count > 0 ? chain[0] : all.Where(e => e.State == Phase.Restored).MaxBy(e => e.Undone ?? e.Time);
        var (expected, icon, hash) = chain.Count > 0 ? (last!.Expected, last.Cleared ? null : last.IconName, last.IconHash) : (last?.Before, last?.PriorIcon, last?.PriorHash);
        string? revision;
        try
        {
            revision = folders.RevisionIf(chain.FirstOrDefault() ?? any, expected, icon, hash);
            // Cut short before it was written: the folder still holds what it had, and nobody else has touched it.
            if (revision == null && chain is [{ State: Phase.Pending or Phase.Restoring } half, ..]) revision = folders.RevisionIf(half, half.Before, half.PriorIcon, half.PriorHash);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception) { return new(folder, FolderMove.NotFound, look, []); }
        if (revision == null) return new(folder, FolderMove.Changed, look, []);
        if (stop >= 0) return new(folder, FolderMove.Undo, look, [.. chain.Take(stop).Select(e => e.Id)]);
        // It was taken back since then. Its icon was kept, unless an older version did it.
        return look!.Cleared || folders.History.ReadArchived(look.IconHash) != null ? new(folder, FolderMove.Repaint, look, [], revision) : new(folder, FolderMove.IconLost, look, []);
    }

    /// <summary>Why a folder stays as it is, in the words of the engine.</summary>
    private static string Why(FolderMove move) => move switch
    {
        FolderMove.NotFound => "The folder was moved or is unavailable. Restore it manually. / La carpeta se movió o no está disponible. Restáurala a mano.",
        FolderMove.Changed => "External changes detected. Original preserved. / Cambios externos detectados. Se conserva el original.",
        _ => "The previous icon is missing from the history. Nothing was changed."
    };

    /// <summary>Makes the trip. A folder that cannot go does not stop the others, and each one says why.</summary>
    public async Task<Arrival> Go(Trip trip, IProgress<ProgressInfo>? progress = null, CancellationToken token = default)
    {
        var batch = Guid.NewGuid();
        var done = new List<Outcome>();
        await Task.Run(() =>
        {
            foreach (var step in trip.Folders)
            {
                if (token.IsCancellationRequested) break;
                try
                {
                    if (!step.Possible) { done.Add(new(step.Folder, step.Look, Why(step.Move))); continue; }
                    if (step.Move == FolderMove.Undo) foreach (var id in step.Undo) folders.Undo(id);
                    else
                    {
                        string where = folders.Locate(step.Look!) ?? throw new DirectoryNotFoundException();
                        if (step.Look!.Cleared) folders.Reset(where, step.Revision, batch);
                        else folders.Apply(new(where, step.Look.Style, folders.History.ReadArchived(step.Look.IconHash) ?? throw new IOException(Why(FolderMove.IconLost)), step.Revision, Symbol: step.Look.Symbol), batch);
                    }
                    done.Add(new(step.Folder, step.Look, null));
                }
                catch (Exception ex) { folders.History.Log(ex); done.Add(new(step.Folder, step.Look, ex.Message)); }
                progress?.Report(new(done.Count, trip.Folders.Count, step.Folder));
            }
        }, CancellationToken.None);
        return new(done);
    }
}
