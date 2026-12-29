using Microsoft.Win32.SafeHandles;
using System.Security.Cryptography;
using System.Text;

namespace Studio.Core.Unix;

/// <summary>An open folder. Every file operation goes through its descriptor, so swapping the path for a link
/// half way through cannot send a write anywhere else.</summary>
internal sealed class UnixFolder : IDisposable
{
    static readonly string Home = Real(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    static readonly string Temp = Real(Path.GetTempPath());
    static readonly string[] Own = [Real(AppContext.BaseDirectory), Real(Installation.Root)];
    static readonly string[] System =
    [
        "/bin", "/boot", "/dev", "/etc", "/lib", "/lib32", "/lib64", "/libx32", "/proc", "/root", "/run", "/sbin", "/sys", "/usr", "/opt", "/snap", "/nix", "/gnu", "/var", "/efi", "/lost+found",
        "/System", "/Library", "/Applications", "/private", "/cores", "/Network"
    ];
    // Real places for a person's folders inside the trees above.
    static readonly string[] Open_ = ["/run/media", "/var/home", "/var/mnt", "/var/tmp", "/private/var/folders", "/private/tmp", "/private/var/tmp"];

    readonly SafeFileHandle handle;
    public string Folder { get; }
    public string Identity { get; }
    UnixFolder(SafeFileHandle handle, string folder, string identity) { this.handle = handle; Folder = folder; Identity = identity; }
    public void Dispose() => handle.Dispose();

    static string Real(string path)
    {
        if (path.Length == 0) return "";
        try { return Native.Canonical(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Path.TrimEndingDirectorySeparator(path); }
    }
    /// <summary>Resolves links in the part of a path that exists. Some systems keep /home or /tmp behind one.</summary>
    internal static string Resolve(string path)
    {
        var missing = new Stack<string>();
        var at = path;
        while (at.Length > 1 && Native.InspectPath(at) == null) { missing.Push(Path.GetFileName(at)); at = Path.GetDirectoryName(at)!; }
        at = Real(at);
        while (missing.TryPop(out var name)) at = Path.Combine(at, name);
        return at;
    }
    static bool Inside(string path, string parent) => parent.Length > 0 && path.StartsWith(parent, FolderPaths.Comparison) &&
        (path.Length == parent.Length || parent == "/" || path[parent.Length] == '/');
    static UnauthorizedAccessException Protected() => new("Protected directory");

    internal static UnixFolder Open(string folder, string history, bool git = false)
    {
        if (string.IsNullOrWhiteSpace(folder) || folder[0] != '/' || folder.Contains('\0')) throw new ArgumentException("Choose a local absolute directory");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (full == "/") throw new UnauthorizedAccessException("Volume root or unsupported drive");
        // Systems link /home or /tmp elsewhere, so parents may be links. The chosen folder itself may not.
        var chosen = Native.InspectPath(full) ?? throw new DirectoryNotFoundException(full);
        if (chosen.IsLink) throw new IOException("Link, junction or offline placeholder");
        if (!chosen.IsDirectory) throw new DirectoryNotFoundException(full);
        var real = Native.Canonical(full);
        var volume = Native.Volume(real);
        if (!volume.Local || volume.Root == real) throw new UnauthorizedAccessException("Volume root or unsupported drive");
        Check(real, history, git);
        var handle = Native.OpenAt(null, real, Native.DirectoryOnly) ?? throw new DirectoryNotFoundException(real);
        try
        {
            var opened = Native.Inspect(handle);
            if (!opened.IsDirectory || opened.Inode != chosen.Inode || opened.Device != chosen.Device || Native.Canonical(real) != real) throw new IOException("File changed");
            return new(handle, real, IdentityOf(opened, volume.Type, real));
        }
        catch { handle.Dispose(); throw; }
    }

    internal static void Check(string path, string history, bool git)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
            if (part.Equals("lost+found", StringComparison.Ordinal) || part.StartsWith(".Trash", StringComparison.Ordinal) || part == "$RECYCLE.BIN" ||
                part.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) || !git && part.Equals(".git", StringComparison.OrdinalIgnoreCase)) throw Protected();
        if (Inside(path, Resolve(history)) || Own.Any(o => o != "/" && Inside(path, o))) throw Protected();
        if (path == Home || path == Temp || path is "/home" or "/Users" or "/mnt" or "/media" or "/srv" or "/tmp" or "/Volumes" || Open_.Contains(path)) throw Protected();
        if (parts is ["home" or "Users", _] or ["var", "home", _] or ["run", "media", _] or ["media", _]) throw Protected();
        bool home = Home.Length > 1 && Inside(path, Home);
        if (home)
        {
            // Settings and caches live in the hidden folders, and in ~/Library on a Mac.
            var first = path[(Home.Length + 1)..].Split('/')[0];
            if (!Inside(path, Temp) && (first.StartsWith('.') || OperatingSystem.IsMacOS() && first == "Library")) throw Protected();
            return;
        }
        if (Open_.Any(o => Inside(path, o)) || Inside(path, Temp) && Temp.Length > 1) return;
        if (System.Any(s => Inside(path, s))) throw Protected();
    }

    /// <summary>Inode and birth date follow a folder through renames and reboots. The device number does not, so it stays out.
    /// FAT and NTFS drivers invent inodes at every mount: there the path stands in, and the contents are compared as always.</summary>
    static string IdentityOf(Stat s, string type, string path)
    {
        bool stable = s.BirthNs != 0 && type is not ("vfat" or "msdos" or "exfat" or "fuseblk" or "ntfs" or "ntfs3" or "fuse.ntfs-3g" or "hfs");
        return stable ? $"u1-{s.Inode:x}-{s.BirthNs:x}" : PathIdentity(path);
    }

    static string PathIdentity(string path) => "p1-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(path)))[..32];

    internal static bool ValidIdentity(string path, string identity)
    {
        if (path.Length is < 2 or >= 4096 || path[0] != '/' || path.Contains('\0') ||
            path[1..].Split('/').Any(part => part is "" or "." or "..")) return false;
        if (identity.StartsWith("p1-", StringComparison.Ordinal)) return identity == PathIdentity(path);
        var parts = identity.Split('-');
        return parts is ["u1", { Length: > 0 and <= 16 } inode, { Length: > 0 and <= 16 } birth] &&
            inode.All(char.IsAsciiHexDigitLower) && birth.All(char.IsAsciiHexDigitLower) &&
            inode.Any(c => c != '0') && birth.Any(c => c != '0');
    }

    internal static UnixFolder OpenByIdentity(string recorded, string identity, string history)
    {
        Exception? failure = null;
        try
        {
            var folder = Open(recorded, history);
            if (folder.Identity == identity) return folder;
            folder.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { failure = ex; }
        if (Find(recorded, identity) is { } current)
        {
            var folder = Open(current, history);
            if (folder.Identity == identity) return folder;
            folder.Dispose();
        }
        throw new IOException("The folder was moved or is unavailable. Restore it manually. / La carpeta se movió o no está disponible. Restáurala a mano.", failure);
    }

    // There is no lookup by inode for a normal user. A renamed or moved folder is usually near its old place.
    static string? Find(string recorded, string identity)
    {
        var parts = identity.Split('-');
        if (parts.Length != 3 || parts[0] != "u1" || !ulong.TryParse(parts[1], global::System.Globalization.NumberStyles.HexNumber, null, out var inode) ||
            !long.TryParse(parts[2], global::System.Globalization.NumberStyles.HexNumber, null, out var birth)) return null;
        var start = Path.GetDirectoryName(recorded);
        while (start != null && !Directory.Exists(start)) start = Path.GetDirectoryName(start);
        if (start is null or "/" || Native.InspectPath(start) is not { } origin) return null;
        var visited = new HashSet<string>(StringComparer.Ordinal);
        int budget = 20_000;
        // The nearest parent first, then one level up for a folder moved beside it.
        foreach (var root in new[] { start, Path.GetDirectoryName(start) })
        {
            if (root is null or "/") break;
            var queue = new Queue<string>([root]);
            while (queue.TryDequeue(out var folder) && budget > 0)
            {
                if (!visited.Add(folder)) continue;
                IEnumerable<string> children;
                try { children = Directory.GetDirectories(folder); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
                foreach (var child in children)
                {
                    if (--budget <= 0) break;
                    if (Native.InspectPath(child) is not { IsDirectory: true } s || s.Device != origin.Device) continue;
                    if (s.Inode == inode && s.BirthNs == birth) return child;
                    var name = Path.GetFileName(child);
                    if (!name.StartsWith('.') && name != "node_modules") queue.Enqueue(child);
                }
            }
        }
        return null;
    }

    // GVfs writes by path, unlike the files changed through our descriptor.
    internal bool StillAtPath()
    {
        var opened = Native.Inspect(handle);
        return Native.InspectPath(Folder) is { IsDirectory: true } now && now.Inode == opened.Inode && now.Device == opened.Device;
    }

    internal long Modified
    {
        get => Native.Inspect(handle).ModifiedNs;
        set => Native.SetModified(handle, value);
    }
    internal void Sync() => Native.Sync(handle);
    /// <summary>A file that was moved keeps its new name after a power cut only when its folder has reached the disk.</summary>
    internal static void SyncDirectory(string path)
    {
        using var folder = Native.OpenAt(null, path, Native.DirectoryOnly) ?? throw new DirectoryNotFoundException(path);
        Native.Sync(folder);
    }
    internal void CreateChild(string name) => Native.MakeDirectory(handle, name);
    internal bool RemoveEmptyChild(string name) => Native.RemoveEmptyDirectory(handle, name);

    static SafeFileHandle Regular(SafeFileHandle h, int limit, out Stat stat)
    {
        try
        {
            stat = Native.Inspect(h);
            if (!stat.IsFile || stat.Links != 1 || stat.Size > limit) throw new InvalidDataException("Linked, encrypted or oversized file");
            return h;
        }
        catch { h.Dispose(); throw; }
    }
    static byte[] ReadAll(SafeFileHandle h, long size)
    {
        var data = new byte[size];
        for (int at = 0; at < data.Length;)
        {
            int n = RandomAccess.Read(h, data.AsSpan(at), at);
            if (n == 0) throw new EndOfStreamException();
            at += n;
        }
        return data;
    }
    internal static byte[]? ReadPath(string path, int limit)
    {
        if (Native.OpenAt(null, path, Native.NonBlocking) is not { } h) return null;
        using (Regular(h, limit, out var stat)) return ReadAll(h, stat.Size);
    }

    /// <summary>Contents and metadata of a file in this folder, or null.</summary>
    internal UnixFile? ReadFile(string name, int limit) => ReadFile(name, limit, name == FinderIcon.Name);

    // A file set aside under another name keeps its kind: the Finder icon is still read by its fork.
    UnixFile? ReadFile(string name, int limit, bool finder)
    {
        if (Native.OpenAt(handle, name, Native.NonBlocking) is not { } h) return null;
        using (Regular(h, limit, out var stat))
        {
            var metadata = UnixFileMetadata.Read(h, stat, finder);
            if (!finder) return new(ReadAll(h, stat.Size), metadata);
            if (stat.Size != 0) throw new InvalidDataException("Linked, encrypted or oversized file");
            var info = Native.GetAttribute(h, FinderIcon.InfoAttribute, 32);
            var fork = Native.GetAttribute(h, FinderIcon.ForkAttribute, 4_000_000);
            var packed = FinderIcon.Pack(info, fork ?? []);
            // Older records use the packed representation. Refuse a file whose attributes it would normalize.
            if (info != null && (packed.AsSpan(0, 32).IndexOfAnyExcept((byte)0) < 0 ||
                !info.AsSpan().SequenceEqual(packed.AsSpan(0, 32))) || fork is { Length: 0 })
                throw new InvalidDataException("Unsupported file metadata");
            return new(packed, metadata);
        }
    }

    void Write(string name, byte[] data, int mode, bool finder, UnixFileMetadata? metadata = null, bool verify = true, int requiredMode = 0)
    {
        using var h = Native.OpenAt(handle, name, Native.ReadWrite | Native.Create | Native.Exclusive) ?? throw new IOException("Icon collision");
        try
        {
            // openat is called without its variadic mode, so a new file starts with arbitrary permissions. Attributes
            // need write permission in them. The final ones are set below.
            try { Native.SetMode(h, 0x180); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (finder)
            {
                if (data.Length > 32) Native.SetAttribute(h, FinderIcon.ForkAttribute, data[32..]);
                if (data.AsSpan(0, 32).IndexOfAnyExcept((byte)0) >= 0) Native.SetAttribute(h, FinderIcon.InfoAttribute, data[..32]);
            }
            else RandomAccess.Write(h, data, 0);
            if (metadata != null)
            {
                var stat = Native.Inspect(h);
                if (stat.Owner != metadata.Owner || stat.Group != metadata.Group) Native.SetOwner(h, metadata.Owner, metadata.Group);
                foreach (var attribute in metadata.Attributes) Native.SetAttribute(h, attribute.Name, attribute.Value);
            }
            // FAT may have fixed permissions. A replacement must still match the permissions read from the original.
            try { Native.SetMode(h, mode); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (verify && !UnixFile.Matches(ReadFile(name, Math.Max(data.Length, 32), finder), Hash(data), metadata, requiredMode))
                throw new IOException("File changed");
            Native.Sync(h);
        }
        catch
        {
            Native.Unlink(handle, name, true);
            throw;
        }
    }

    // Tests act here as another program that writes at the worst moment.
    internal Action? BetweenChecks { get; set; }

    internal static string? Hash(byte[]? data) => data == null ? null : Journal.Hash(data);

    // The name depends only on the original, so an interrupted replacement can be finished later.
    static string AsideName(string name) => ".cm-" + Journal.Hash(Encoding.UTF8.GetBytes(name))[..32].ToLowerInvariant() + ".bak";

    bool Matches(string name, int limit, bool finder, string? hash, UnixFileMetadata? metadata, int mode = 0)
    {
        try { return UnixFile.Matches(ReadFile(name, limit, finder), hash, metadata, mode); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Puts back a file that a power cut left aside. Only contents and metadata recorded in the history are
    /// moved back or removed. Anything else is kept under a name of its own.</summary>
    internal void Recover(string name, int limit, params IEnumerable<string?> known) =>
        RecoverFile(name, limit, known.Select(hash => (hash, (UnixFileMetadata?)null)));

    internal void RecoverFile(string name, int limit, IEnumerable<(string? Hash, UnixFileMetadata? Metadata)> known)
    {
        bool finder = name == FinderIcon.Name;
        string aside = AsideName(name);
        using (var probe = Native.OpenAt(handle, aside, Native.NonBlocking))
            if (probe == null) return;
        if (!known.Any(k => k.Hash != null && Matches(aside, limit, finder, k.Hash, k.Metadata)))
            Native.MoveNew(handle, aside, $".cm-{Guid.NewGuid():N}.bak");
        else if (Matches(name, limit, finder, null, null)) Native.MoveNew(handle, aside, name);
        else Native.Unlink(handle, aside, true);
    }

    /// <summary>Replaces, creates or removes a file if its contents and metadata still match.</summary>
    internal void Replace(string name, string? expected, byte[]? next, int mode, int limit,
        UnixFileMetadata? expectedMetadata = null, UnixFileMetadata? nextMetadata = null, int requiredMode = 0)
    {
        bool finder = name == FinderIcon.Name;
        var original = ReadFile(name, limit, finder);
        if (!UnixFile.Matches(original, expected, expectedMetadata, requiredMode)) throw UnixEngine.Conflict();
        if (original == null && next == null) return;
        BetweenChecks?.Invoke();
        string temp = $".cm-{Guid.NewGuid():N}.tmp", aside = AsideName(name);
        bool ours = false;
        try
        {
            if (next != null) { Write(temp, next, mode, finder, nextMetadata, requiredMode: requiredMode); ours = true; }
            else if (original != null && expectedMetadata != null)
            {
                // A deletion needs a reproducible backup too. Check that the recorded inode metadata can be set here.
                Write(temp, original.Data, expectedMetadata.Mode, finder, expectedMetadata);
                ours = true;
            }
            if (expected == null)
            {
                if (!Native.MoveNew(handle, temp, name)) throw UnixEngine.Conflict();
                ours = false;
                return;
            }
            if (next != null && Native.Exchange(handle, temp, name))
            {
                ours = false;
                if (Matches(temp, limit, finder, expected, expectedMetadata, requiredMode)) { Native.Unlink(handle, temp); return; }
                if (Native.Exchange(handle, temp, name)) ours = Matches(temp, limit, finder, Hash(next), nextMetadata, requiredMode);
                throw UnixEngine.Conflict();
            }
            RecoverFile(name, limit, [(expected, expectedMetadata)]);
            if (!Native.MoveNew(handle, name, aside)) throw UnixEngine.Conflict();
            bool replaced = false;
            try
            {
                if (!Matches(aside, limit, finder, expected, expectedMetadata) || next != null && !Native.MoveNew(handle, temp, name)) throw UnixEngine.Conflict();
                replaced = true;
                if (next != null) ours = false;
            }
            finally { if (!replaced) Native.MoveNew(handle, aside, name); }
            Native.Unlink(handle, aside);
        }
        finally { if (ours) Native.Unlink(handle, temp, true); }
    }

    // Append only, on one descriptor that is held from the inspection to the write.
    internal void Append(string name, Func<byte[], byte[]> suffix)
    {
        var h = Native.OpenAt(handle, name, Native.ReadWrite | Native.NonBlocking);
        if (h == null) { Write(name, suffix([]), 0x1A4, false, verify: false); return; }
        using (Regular(h, 1024 * 1024, out var stat))
        {
            var extra = suffix(ReadAll(h, stat.Size));
            if (extra.Length > 0) RandomAccess.Write(h, extra, stat.Size);
        }
    }

    internal bool FinderFlag
    {
        get => FinderIcon.HasFlag(Native.GetAttribute(handle, FinderIcon.InfoAttribute, 32));
        set => Native.SetAttribute(handle, FinderIcon.InfoAttribute, FinderIcon.WithFlag(Native.GetAttribute(handle, FinderIcon.InfoAttribute, 32), value));
    }
}
