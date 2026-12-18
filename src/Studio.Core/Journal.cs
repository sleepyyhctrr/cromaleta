using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Text.Json;
using System.Security.Cryptography;

namespace Studio.Core;

public enum Phase { Pending, Applied, Restoring, Restored }
public sealed record Entry(Guid Id, Guid Batch, DateTimeOffset Time, string Folder, string Identity,
    FileAttributes Attributes, FileAttributes IniAttributes, byte[]? Before, byte[] After,
    string IconHash, string Style, Phase State = Phase.Pending, string? Symbol = null)
{
    public string IconName => $"cm-{Id:N}.ico";
}

public sealed class Journal
{
    public const string PortableMarker = "portable.flag";
    public static bool IsPortableDirectory(string baseDir)
    {
        if (string.IsNullOrWhiteSpace(baseDir)) return false;
        string marker = Path.Combine(baseDir, PortableMarker);
        return File.Exists(marker) && !File.GetAttributes(marker).HasFlag(FileAttributes.ReparsePoint);
    }
    public static string ResolveDefaultRoot(string baseDir, string localAppData) =>
        IsPortableDirectory(baseDir) ? Path.Combine(baseDir, "data") : Path.Combine(localAppData, "Cromaleta");
    public static bool IsPortable => IsPortableDirectory(Installation.Root);
    public static string DefaultRoot => ResolveDefaultRoot(Installation.Root, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    public string Root { get; }
    private readonly ConcurrentDictionary<Guid, (long WriteTicks, long Length, Entry Entry)> cache = new();
    public Journal(string? root = null)
    {
        Root = Path.GetFullPath(root ?? DefaultRoot);
        var missing = new Stack<string>();
        for (var d = new DirectoryInfo(Root); d != null; d = d.Parent)
        {
            if (d.Exists && d.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
            if (!d.Exists) missing.Push(d.FullName);
        }
        while (missing.TryPop(out var dir)) Directory.CreateDirectory(dir);
        for (var d = new DirectoryInfo(Root); d != null; d = d.Parent)
            if (d.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
    }

    public void Log(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Root, "errors.log"), $"{DateTimeOffset.UtcNow:O} {e.GetType().Name} {e.HResult:X8}\n"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal FileStream Lock() => new(Path.Combine(Root, ".writer"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    private string Name(Guid id) => Path.Combine(Root, $"{id:N}.json");
    internal static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    internal static void WriteNew(string path, byte[] data)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(data);
        stream.Flush(true);
    }

    public static void Atomic(string path, byte[] data, bool overwrite)
    {
        string tmp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".cm-{Guid.NewGuid():N}.tmp");
        WriteNew(tmp, data);
        try { File.Move(tmp, path, overwrite); }
        finally { File.Delete(tmp); }
    }

    internal void Save(Entry e)
    {
        cache.TryRemove(e.Id, out _);
        Atomic(Name(e.Id), JsonSerializer.SerializeToUtf8Bytes(e), true);
    }

    internal Entry Load(Guid id) => LoadFile(Name(id), id);

    private static Entry LoadFile(string file, Guid id)
    {
        var entry = FolderLease.ReadPooled(file, 4 * 1024 * 1024, static span => JsonSerializer.Deserialize<Entry>(span) ?? throw new InvalidDataException())
            ?? throw new FileNotFoundException();
        if (entry.Id != id || !DesktopIni.MatchesWithIcon(entry.Before, entry.IconName, entry.After))
            throw new InvalidDataException("Invalid history record");
        return entry;
    }

    public IReadOnlyList<Entry> List() => List(CancellationToken.None);

    internal IReadOnlyList<Entry> List(CancellationToken token)
    {
        var estimate = cache.Count;
        var records = new List<Entry>(estimate);
        var seen = new HashSet<Guid>(estimate);
        // A cache hit needs only directory metadata. Do not materialize a full path for it.
        var files = new FileSystemEnumerable<(Guid Id, string? Path, long WriteTicks, long Length, Entry? Hit)>(
            Root,
            (ref FileSystemEntry entry) =>
            {
                token.ThrowIfCancellationRequested();
                var stem = Path.GetFileNameWithoutExtension(entry.FileName);
                if (!Guid.TryParseExact(stem, "N", out var id) || id == Guid.Empty) return default;
                var ticks = entry.LastWriteTimeUtc.Ticks;
                long length = entry.Length;
                if ((entry.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.Encrypted)) == 0 &&
                    cache.TryGetValue(id, out var cached) && cached.WriteTicks == ticks && cached.Length == length)
                    return (id, null, ticks, length, cached.Entry);
                return (id, entry.ToFullPath(), ticks, length, null);
            })
        {
            ShouldIncludePredicate = static (ref FileSystemEntry entry) =>
                !entry.IsDirectory && entry.FileName.Length == 37 && entry.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
        };
        foreach (var (id, path, ticks, length, hit) in files)
        {
            if (id == Guid.Empty) continue;
            seen.Add(id);
            if (hit != null)
            {
                records.Add(hit);
                continue;
            }
            try
            {
                var loaded = LoadFile(path!, id);
                cache[id] = (ticks, length, loaded);
                records.Add(loaded);
            }
            catch (Exception ex)
            {
                cache.TryRemove(id, out _);
                Log(ex);
            }
        }
        if (cache.Count > seen.Count)
            foreach (var key in cache.Keys)
                if (!seen.Contains(key)) cache.TryRemove(key, out _);
        records.Sort(static (a, b) => b.Time.CompareTo(a.Time));
        return records;
    }
}
