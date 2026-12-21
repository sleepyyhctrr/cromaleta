using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Text.Json;
using System.Security.Cryptography;

namespace Studio.Core;

public enum Phase { Pending, Applied, Restoring, Restored }
public sealed record Entry(Guid Id, Guid Batch, DateTimeOffset Time, string Folder, string Identity,
    FileAttributes Attributes, FileAttributes IniAttributes, byte[]? Before, byte[] After,
    string IconHash, string Style, Phase State = Phase.Pending, string? Symbol = null,
    byte[]? Zone = null, int CodePage = 0, string? PriorIcon = null, string? PriorHash = null, bool Cleared = false,
    long ModifiedBefore = 0, long ModifiedAfter = 0)
{
    // What desktop.ini must contain once the operation is complete. Null means that there is no file.
    internal byte[]? Expected => Cleared && After.Length == 0 ? null : After;
    // Settings from an untrusted file are never carried into the file that Windows will trust.
    internal bool IsValid => After != null && Folder != null && Identity != null && IconHash != null && Style != null &&
        (PriorIcon == null) == (PriorHash == null) &&
        (Cleared
            ? Before != null && DesktopIni.WithoutIcon(Before, CodePage).AsSpan().SequenceEqual(After)
            : DesktopIni.MatchesWithIcon(Zone == null ? Before : null, IconName, After, CodePage)) &&
        (PriorIcon == null || PriorIcon.Equals(DesktopIni.ManagedIcon(Before), StringComparison.OrdinalIgnoreCase));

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
    private static string LocalRoot => ResolveDefaultRoot(Installation.Root, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    // Windows deletes a Store app's private AppData when it is uninstalled. The history must outlive the app,
    // because the styled folders do.
    public static string DefaultRoot => Installation.IsPackaged ? PackagedRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) : LocalRoot;
    internal static string PackagedRoot(string profile) => Path.Combine(profile, ".cromaleta");

    /// <summary>Copies an earlier state folder once. Existing files win and the source is left in place.</summary>
    internal static void Adopt(string source, string target)
    {
        string done = Path.Combine(target, ".adopted");
        if (File.Exists(done)) return;
        foreach (var relative in new[] { "", IconFolder })
        {
            var from = new DirectoryInfo(Path.Combine(source, relative));
            if (!from.Exists || from.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            Directory.CreateDirectory(Path.Combine(target, relative));
            foreach (var file in from.EnumerateFiles(relative.Length == 0 ? "*.json" : "*.ico"))
            {
                var copy = Path.Combine(target, relative, file.Name);
                if (!file.Attributes.HasFlag(FileAttributes.ReparsePoint) && !File.Exists(copy)) Atomic(copy, File.ReadAllBytes(file.FullName), false);
            }
        }
        File.WriteAllBytes(done, []);
    }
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
        if (root != null || !Installation.IsPackaged) return;
        try { Adopt(LocalRoot, Root); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log(ex); }
    }

    private const string IconFolder = "icons";
    private static bool IsHash(string? hash) => hash is { Length: 64 } && hash.All(char.IsAsciiHexDigit);
    private string IconFile(string hash) => IsHash(hash) ? Path.Combine(Root, IconFolder, hash + ".ico") : throw new InvalidDataException("Invalid history record");

    // Icons replaced by a newer design wait here, so a folder never collects hidden files.
    internal string Archive(byte[] icon)
    {
        var hash = Hash(icon);
        var file = IconFile(hash);
        if (ReadArchived(hash) != null) return hash;
        var dir = Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
        Atomic(file, icon, true);
        return hash;
    }
    internal byte[]? ReadArchived(string hash)
    {
        var file = IconFile(hash);
        if (!File.Exists(file)) return null;
        var bytes = FolderLease.Read(file, 2_000_000);
        return bytes != null && Hash(bytes) == hash ? bytes : null;
    }
    internal void Prune(string hash)
    {
        try { if (!List().Any(e => e.State != Phase.Restored && e.PriorHash == hash)) File.Delete(IconFile(hash)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log(ex); }
    }

    /// <summary>Writes the records, the library and the replaced icons to one ZIP.</summary>
    public void Export(Stream output)
    {
        using var gate = Lock(LockWait);
        using var zip = new System.IO.Compression.ZipArchive(output, System.IO.Compression.ZipArchiveMode.Create, true);
        void Add(string name, string path)
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked history path");
            using var entry = zip.CreateEntry(name).Open();
            using var input = File.OpenRead(path);
            input.CopyTo(entry);
        }
        foreach (var path in Directory.EnumerateFiles(Root, "*.json")) Add(Path.GetFileName(path), path);
        var icons = Path.Combine(Root, IconFolder);
        if (Directory.Exists(icons))
            foreach (var path in Directory.EnumerateFiles(icons, "*.ico")) Add(IconFolder + "/" + Path.GetFileName(path), path);
    }

    /// <summary>Adds the records missing from this history. It never replaces one, and never touches a folder.
    /// The library is returned for a separate decision.</summary>
    public (int Added, int Skipped, byte[]? Library) Import(Stream input)
    {
        using var zip = new System.IO.Compression.ZipArchive(input, System.IO.Compression.ZipArchiveMode.Read, true);
        if (zip.Entries.Count > 200_000) throw new InvalidDataException("Invalid backup");
        static byte[] ReadEntry(System.IO.Compression.ZipArchiveEntry item, int limit)
        {
            // Count what is really decompressed. The size in the header cannot be trusted.
            using var source = item.Open();
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            for (int n; (n = source.Read(chunk)) > 0;)
            {
                if (buffer.Length + n > limit) throw new InvalidDataException("Invalid backup");
                buffer.Write(chunk, 0, n);
            }
            return buffer.ToArray();
        }
        int added = 0, skipped = 0;
        byte[]? library = null;
        using var gate = Lock(LockWait);
        // Icons first: a record must never arrive before the icon that its Undo needs.
        foreach (var item in zip.Entries.OrderBy(e => e.FullName.StartsWith(IconFolder + "/", StringComparison.Ordinal) ? 0 : 1))
        {
            if (item.FullName == "library.json") { library = ReadEntry(item, 32 * 1024 * 1024); continue; }
            var stem = Path.GetFileNameWithoutExtension(item.Name);
            if (item.FullName == $"{IconFolder}/{stem}.ico" && IsHash(stem))
            {
                var icon = ReadEntry(item, 2_000_000);
                if (Hash(icon) == stem.ToUpperInvariant()) Archive(icon); else skipped++;
                continue;
            }
            if (item.FullName != stem + ".json" || !Guid.TryParseExact(stem, "N", out var id)) { skipped++; continue; }
            if (File.Exists(Name(id))) continue;
            try
            {
                var data = ReadEntry(item, 4 * 1024 * 1024);
                if (JsonSerializer.Deserialize<Entry>(data) is not { } record || record.Id != id || !record.IsValid) { skipped++; continue; }
                Atomic(Name(id), data, false);
                added++;
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException) { skipped++; }
        }
        return (added, skipped, library);
    }

    public void Log(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Root, "errors.log"), $"{DateTimeOffset.UtcNow:O} {e.GetType().Name} {e.HResult:X8}\n"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal const int LockWait = 15_000;
    // Another window or a script may be writing. Wait for it instead of failing the whole operation.
    internal FileStream Lock(int wait = 0)
    {
        for (long end = Environment.TickCount64 + wait; ; Thread.Sleep(15))
        {
            try { return new(Path.Combine(Root, ".writer"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException ex) when (ex.HResult == unchecked((int)0x80070020) && Environment.TickCount64 < end) { }
        }
    }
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
        if (entry.Id != id || !entry.IsValid)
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
