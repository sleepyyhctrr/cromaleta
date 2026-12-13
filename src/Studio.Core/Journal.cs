using System.Text.Json;
using System.Security.Cryptography;

namespace Studio.Core;

public enum Phase { Pending, Applied, Restoring, Restored }
public sealed record Entry(Guid Id, Guid Batch, DateTimeOffset Time, string Folder, string Identity,
    FileAttributes Attributes, FileAttributes IniAttributes, byte[]? Before, byte[] After,
    string IconHash, string Style, Phase State = Phase.Pending)
{
    public string IconName => $"cm-{Id:N}.ico";
}
public sealed class Journal
{
    public static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cromaleta");
    public string Root { get; }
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
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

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

    internal void Save(Entry e) => Atomic(Name(e.Id), JsonSerializer.SerializeToUtf8Bytes(e), true);

    internal Entry Load(Guid id)
    {
        var entry = JsonSerializer.Deserialize<Entry>(FolderLease.Read(Name(id), 4 * 1024 * 1024) ?? throw new FileNotFoundException())
            ?? throw new InvalidDataException();
        if (entry.Id != id || !DesktopIni.WithIcon(entry.Before, entry.IconName).SequenceEqual(entry.After))
            throw new InvalidDataException("Invalid history record");
        return entry;
    }

    public IReadOnlyList<Entry> List()
    {
        var records = new List<Entry>();
        foreach (string file in Directory.EnumerateFiles(Root, "*.json"))
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out var id)) continue;
            try { records.Add(Load(id)); }
            catch (Exception ex) { Log(ex); }
        }
        return records.OrderByDescending(e => e.Time).ToArray();
    }
}
