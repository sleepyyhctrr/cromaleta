using Microsoft.Win32.SafeHandles;
using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Studio.Core.Unix;

internal readonly record struct Stat(uint Mode, uint Links, ulong Inode, long Size, long BirthNs, long ModifiedNs, ulong Device, uint Owner, uint Group, uint Flags)
{
    internal bool IsDirectory => (Mode & 0xF000) == 0x4000;
    internal bool IsFile => (Mode & 0xF000) == 0x8000;
    internal bool IsLink => (Mode & 0xF000) == 0xA000;
    internal int Permissions => (int)(Mode & 0xFFF);
}

// The few system calls that .NET does not offer relative to an open directory.
internal static unsafe partial class Native
{
    internal static readonly bool Mac = OperatingSystem.IsMacOS();
    static readonly bool Arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
    internal static readonly int
        NoFollow = Mac ? 0x100 : Arm ? 0x8000 : 0x20000, DirectoryOnly = Mac ? 0x100000 : Arm ? 0x4000 : 0x10000,
        CloseOnExec = Mac ? 0x1000000 : 0x80000, Create = Mac ? 0x200 : 0x40, Exclusive = Mac ? 0x800 : 0x80, NonBlocking = Mac ? 4 : 0x800;
    internal const int WriteOnly = 1, ReadWrite = 2, ENOENT = 2, EEXIST = 17, EINVAL = 22, EXDEV = 18;
    internal static readonly int ELOOP = Mac ? 62 : 40, ENOATTR = Mac ? 93 : 61;
    static readonly int[] Unsupported = Mac ? [1, 22, 45, 78, 102] : [1, 22, 38, 95];
    internal static bool NotSupported(int error) => Unsupported.Contains(error);

    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int OpenAtRaw(int dir, string path, int flags);
    [LibraryImport("libc", SetLastError = true)] private static partial int fchmod(int fd, uint mode);
    [LibraryImport("libc", SetLastError = true)] private static partial int fchown(int fd, uint owner, uint group);
    [LibraryImport("libc", SetLastError = true)] private static partial int fsync(int fd);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int unlinkat(int dir, string path, int flags);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int mkdirat(int dir, string path, uint mode);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int renameat(int from, string a, int to, string b);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int linkat(int from, string a, int to, string b, int flags);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int renameat2(int from, string a, int to, string b, uint flags);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int renameatx_np(int from, string a, int to, string b, uint flags);
    [LibraryImport("libc", SetLastError = true)] private static partial int futimens(int fd, long* times);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial nint realpath(string path, nint buffer);
    [LibraryImport("libc")] private static partial void free(nint pointer);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int statx(int dir, string path, int flags, uint mask, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "fstat")] private static partial int FstatArm(int fd, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "fstat$INODE64")] private static partial int FstatIntel(int fd, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "lstat", StringMarshalling = StringMarshalling.Utf8)] private static partial int LstatArm(string path, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "lstat$INODE64", StringMarshalling = StringMarshalling.Utf8)] private static partial int LstatIntel(string path, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "statfs", StringMarshalling = StringMarshalling.Utf8)] private static partial int StatfsArm(string path, byte* buffer);
    [LibraryImport("libc", SetLastError = true, EntryPoint = "statfs$INODE64", StringMarshalling = StringMarshalling.Utf8)] private static partial int StatfsIntel(string path, byte* buffer);
    // macOS only: its extended attribute calls take a position and options.
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial nint fgetxattr(int fd, string name, byte* value, nuint size, uint position, int options);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int fsetxattr(int fd, string name, byte* value, nuint size, uint position, int options);
    [LibraryImport("libc", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)] private static partial int fremovexattr(int fd, string name, int options);

    [LibraryImport("libc", EntryPoint = "flistxattr", SetLastError = true)] private static partial nint ListLinux(int fd, byte* names, nuint size);
    [LibraryImport("libc", EntryPoint = "flistxattr", SetLastError = true)] private static partial nint ListMac(int fd, byte* names, nuint size, int options);
    [LibraryImport("libc", EntryPoint = "fgetxattr", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetLinux(int fd, string name, byte* value, nuint size);
    [LibraryImport("libc", EntryPoint = "fsetxattr", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetLinux(int fd, string name, byte* value, nuint size, int flags);
    [LibraryImport("libc", EntryPoint = "fremovexattr", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int RemoveLinux(int fd, string name);
    [LibraryImport("libc", SetLastError = true)] private static partial nint acl_get_fd_np(int fd, int type);
    [LibraryImport("libc", SetLastError = true)] private static partial int acl_get_entry(nint acl, int entry, out nint value);
    [LibraryImport("libc")] private static partial int acl_free(nint acl);

    internal static void SetOwner(SafeFileHandle h, uint owner, uint group)
    {
        if (fchown(Fd(h), owner, group) != 0) throw Failure(Error);
        GC.KeepAlive(h);
    }

    internal static bool HasMacAcl(SafeFileHandle h)
    {
        const int extended = 0x100, first = 0;
        nint acl = acl_get_fd_np(Fd(h), extended);
        GC.KeepAlive(h);
        if (acl == 0) return Error is ENOENT or 45 or 102 ? false : throw Failure(Error);
        try
        {
            // Darwin returns zero for an entry and -1 when there are none.
            return acl_get_entry(acl, first, out _) == 0;
        }
        finally { acl_free(acl); }
    }

    internal static string[] AttributeNames(SafeFileHandle h)
    {
        nint List(byte* names, nuint length) => Mac ? ListMac(Fd(h), names, length, 0) : ListLinux(Fd(h), names, length);
        nint size = List(null, 0);
        if (size < 0) return Error == (Mac ? 45 : 95) || Mac && Error == 102 ? [] : throw Failure(Error);
        if (size == 0) return [];
        if (size > UnixFileMetadata.Limit) throw new InvalidDataException("Unsupported file metadata");
        var data = new byte[size];
        fixed (byte* names = data)
            if (List(names, (nuint)size) != size) throw new IOException("File changed");
        try { return new System.Text.UTF8Encoding(false, true).GetString(data).Split('\0', StringSplitOptions.RemoveEmptyEntries); }
        catch (System.Text.DecoderFallbackException e) { throw new InvalidDataException("Unsupported file metadata", e); }
    }

    internal static int Error => Marshal.GetLastPInvokeError();
    internal static Exception Failure(int error, string? what = null) => error switch
    {
        1 or 13 or 30 => new UnauthorizedAccessException(new Win32Exception(error).Message),
        ENOENT => new DirectoryNotFoundException(what),
        _ => new IOException(new Win32Exception(error).Message, error)
    };
    static int Fd(SafeFileHandle h) => (int)h.DangerousGetHandle();

    /// <summary>Opens below a directory. Null when it does not exist. A link in the last component is an error.</summary>
    internal static SafeFileHandle? OpenAt(SafeFileHandle? dir, string path, int flags)
    {
        int fd = OpenAtRaw(dir == null ? (Mac ? -2 : -100) : Fd(dir), path, flags | CloseOnExec | NoFollow);
        GC.KeepAlive(dir);
        if (fd >= 0) return new(fd, true);
        int error = Error;
        if (error == ENOENT) return null;
        throw error == ELOOP ? new IOException("Link, junction or offline placeholder") : Failure(error, path);
    }
    internal static void SetMode(SafeFileHandle h, int mode) { if (fchmod(Fd(h), (uint)mode) != 0) throw Failure(Error); GC.KeepAlive(h); }
    internal static void Sync(SafeFileHandle h) { if (fsync(Fd(h)) != 0 && !NotSupported(Error)) throw Failure(Error); GC.KeepAlive(h); }
    internal static void Unlink(SafeFileHandle dir, string name, bool missingOk = false)
    {
        if (unlinkat(Fd(dir), name, 0) != 0 && Error is var error && !(missingOk && error == ENOENT)) throw Failure(error, name);
        GC.KeepAlive(dir);
    }
    internal static void MakeDirectory(SafeFileHandle dir, string name)
    {
        if (mkdirat(Fd(dir), name, 0x1FF) != 0) throw Error == EEXIST ? new IOException("A folder or file with that name already exists.") : Failure(Error, name);
        GC.KeepAlive(dir);
    }
    internal static bool RemoveEmptyDirectory(SafeFileHandle dir, string name) { bool ok = unlinkat(Fd(dir), name, Mac ? 0x80 : 0x200) == 0; GC.KeepAlive(dir); return ok; }

    /// <summary>Tests use it to behave like FAT, which has none of the modern renames.</summary>
    internal static bool SimpleFileSystem;

    /// <summary>Gives a file a name that must be free. False when somebody already uses it.</summary>
    internal static bool MoveNew(SafeFileHandle dir, string from, string to)
    {
        int d = Fd(dir), error;
        if (!SimpleFileSystem) try
        {
            if ((Mac ? renameatx_np(d, from, d, to, 4) : renameat2(d, from, d, to, 1)) == 0) return true;
            error = Error;
            if (error == EEXIST) return false;
            if (!NotSupported(error)) throw Failure(error, from);
        }
        catch (EntryPointNotFoundException) { }
        // Older kernels and simple file systems: a hard link also refuses an existing name.
        if (linkat(d, from, d, to, 0) == 0) { Unlink(dir, from); return true; }
        error = Error;
        if (error == EEXIST) return false;
        if (!NotSupported(error)) throw Failure(error, from);
        using (var probe = OpenAt(dir, to, NonBlocking)) if (probe != null) return false;
        if (renameat(d, from, d, to) != 0) throw Failure(Error, from);
        GC.KeepAlive(dir);
        return true;
    }
    /// <summary>Swaps two names in one step. False when the file system cannot.</summary>
    internal static bool Exchange(SafeFileHandle dir, string a, string b)
    {
        int d = Fd(dir);
        if (SimpleFileSystem) return false;
        try
        {
            if ((Mac ? renameatx_np(d, a, d, b, 2) : renameat2(d, a, d, b, 2)) == 0) return true;
            if (!NotSupported(Error)) throw Failure(Error, a);
        }
        catch (EntryPointNotFoundException) { }
        GC.KeepAlive(dir);
        return false;
    }

    internal static void SetModified(SafeFileHandle h, long ns)
    {
        long* times = stackalloc long[4];
        if (Mac) { times[0] = 0; times[1] = -2; } // Leaves the access time alone.
        else
        {
            // The same access time, written again. When only one time is set, inotify reports new contents instead of new
            // attributes, and GNOME Files, Nemo and Caja then wait two seconds before they draw the icon.
            byte* now = stackalloc byte[256];
            new Span<byte>(now, 256).Clear();
            if (statx(Fd(h), "", 0x1000, 0xFFF, now) != 0) throw Failure(Error);
            times[0] = *(long*)(now + 64); times[1] = *(uint*)(now + 72);
        }
        times[2] = Math.DivRem(ns, 1_000_000_000, out long rest);
        if (rest < 0) { rest += 1_000_000_000; times[2]--; }
        times[3] = rest;
        if (futimens(Fd(h), times) != 0) throw Failure(Error);
        GC.KeepAlive(h);
    }

    static Stat ParseLinux(byte* b)
    {
        var s = new ReadOnlySpan<byte>(b, 256);
        static long Time(ReadOnlySpan<byte> t) => MemoryMarshal.Read<long>(t) * 1_000_000_000 + MemoryMarshal.Read<uint>(t[8..]);
        // Per-file compression, immutable, append-only, nodump, encryption and verity.
        const ulong fileFlags = 0x100874;
        bool birth = (MemoryMarshal.Read<uint>(s) & 0x800) != 0;
        return new(MemoryMarshal.Read<ushort>(s[28..]), MemoryMarshal.Read<uint>(s[16..]), MemoryMarshal.Read<ulong>(s[32..]), MemoryMarshal.Read<long>(s[40..]),
            birth ? Time(s[80..]) : 0, Time(s[112..]), (ulong)MemoryMarshal.Read<uint>(s[136..]) << 32 | MemoryMarshal.Read<uint>(s[140..]),
            MemoryMarshal.Read<uint>(s[20..]), MemoryMarshal.Read<uint>(s[24..]), (uint)(MemoryMarshal.Read<ulong>(s[8..]) & fileFlags));
    }
    static Stat ParseMac(byte* b)
    {
        var s = new ReadOnlySpan<byte>(b, 144);
        static long Time(ReadOnlySpan<byte> t) => MemoryMarshal.Read<long>(t) * 1_000_000_000 + MemoryMarshal.Read<long>(t[8..]);
        return new(MemoryMarshal.Read<ushort>(s[4..]), MemoryMarshal.Read<ushort>(s[6..]), MemoryMarshal.Read<ulong>(s[8..]), MemoryMarshal.Read<long>(s[96..]),
            Time(s[80..]), Time(s[48..]), MemoryMarshal.Read<uint>(s), MemoryMarshal.Read<uint>(s[16..]),
            MemoryMarshal.Read<uint>(s[20..]), MemoryMarshal.Read<uint>(s[116..]));
    }
    internal static Stat Inspect(SafeFileHandle h)
    {
        byte* buffer = stackalloc byte[256];
        new Span<byte>(buffer, 256).Clear();
        int result = Mac ? Arm ? FstatArm(Fd(h), buffer) : FstatIntel(Fd(h), buffer) : statx(Fd(h), "", 0x1000, 0xFFF, buffer);
        GC.KeepAlive(h);
        return result != 0 ? throw Failure(Error) : Mac ? ParseMac(buffer) : ParseLinux(buffer);
    }
    /// <summary>Describes a path without following a final link. Null when it cannot be read.</summary>
    internal static Stat? InspectPath(string path)
    {
        byte* buffer = stackalloc byte[256];
        new Span<byte>(buffer, 256).Clear();
        int result = Mac ? Arm ? LstatArm(path, buffer) : LstatIntel(path, buffer) : statx(-100, path, 0x100, 0xFFF, buffer);
        return result != 0 ? null : Mac ? ParseMac(buffer) : ParseLinux(buffer);
    }

    internal static string Canonical(string path)
    {
        nint text = realpath(path, 0);
        if (text == 0) throw Failure(Error, path);
        try { return Marshal.PtrToStringUTF8(text)!; } finally { free(text); }
    }

    /// <summary>The mount that holds a canonical path: its root, its type, and whether it is local.</summary>
    internal static (string Root, string Type, bool Local) Volume(string path)
    {
        if (Mac)
        {
            byte* buffer = stackalloc byte[4096];
            new Span<byte>(buffer, 4096).Clear();
            if ((Arm ? StatfsArm(path, buffer) : StatfsIntel(path, buffer)) != 0) throw Failure(Error, path);
            return (Marshal.PtrToStringUTF8((nint)(buffer + 88))!, Marshal.PtrToStringUTF8((nint)(buffer + 72))!, (*(uint*)(buffer + 64) & 0x1000) != 0);
        }
        string root = "/", type = "";
        foreach (var line in File.ReadLines("/proc/self/mountinfo"))
        {
            var fields = line.Split(' ');
            int dash = Array.IndexOf(fields, "-", 6);
            if (fields.Length < 7 || dash < 0 || dash + 1 >= fields.Length) continue;
            string at = Unescape(fields[4]);
            // Later lines cover earlier ones on the same point.
            if (at.Length < root.Length || !(path == at || at == "/" || path.StartsWith(at + "/", StringComparison.Ordinal))) continue;
            (root, type) = (at, fields[dash + 1]);
        }
        bool remote = type is "nfs" or "nfs4" or "cifs" or "smb3" or "smbfs" or "9p" or "ceph" or "afs" or "glusterfs" or "davfs" or "virtiofs" or "autofs" or
            "fuse.sshfs" or "fuse.rclone" or "fuse.gvfsd-fuse" or "fuse.davfs2" or "fuse.s3fs" or "fuse.glusterfs" or "fuse.portal" or "proc" or "sysfs" or "devtmpfs" or "cgroup2";
        return (root, type, !remote);
    }
    // mountinfo writes space, tab, newline and backslash as three octal digits.
    internal static string Unescape(string s)
    {
        if (!s.Contains('\\')) return s;
        var text = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
            if (s[i] == '\\' && i + 3 < s.Length && s.AsSpan(i + 1, 3).IndexOfAnyExceptInRange('0', '7') < 0) { text.Append((char)((s[i + 1] - '0') * 64 + (s[i + 2] - '0') * 8 + s[i + 3] - '0')); i += 3; }
            else text.Append(s[i]);
        return text.ToString();
    }

    internal static byte[]? GetAttribute(SafeFileHandle h, string name, int limit)
    {
        nint Get(byte* value, nuint length) => Mac
            ? fgetxattr(Fd(h), name, value, length, 0, 0)
            : GetLinux(Fd(h), name, value, length);
        nint size = Get(null, 0);
        if (size < 0) return Error == ENOATTR ? null : throw Failure(Error, name);
        if (size > limit) throw new InvalidDataException("Linked, encrypted or oversized file");
        var data = new byte[size];
        fixed (byte* p = data) if (Get(p, (nuint)size) != size) throw new IOException("File changed");
        GC.KeepAlive(h);
        return data;
    }
    internal static void SetAttribute(SafeFileHandle h, string name, byte[]? value)
    {
        int result;
        if (value == null) { result = Mac ? fremovexattr(Fd(h), name, 0) : RemoveLinux(Fd(h), name); if (result != 0 && Error == ENOATTR) return; }
        else fixed (byte* p = value) result = Mac ? fsetxattr(Fd(h), name, p, (nuint)value.Length, 0, 0) : SetLinux(Fd(h), name, p, (nuint)value.Length, 0);
        if (result != 0) throw Failure(Error, name);
        GC.KeepAlive(h);
    }
}
