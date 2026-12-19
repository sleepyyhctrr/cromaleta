using Microsoft.Win32.SafeHandles;
using System.Buffers;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace Studio.Core;

// Hold directory handles without FILE_SHARE_DELETE until a transaction finishes.
// OPEN_REPARSE_POINT lets us inspect each component before opening its child.
internal sealed class FolderLease : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Info
    {
        public FileAttributes Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation, Access, Write;
        public uint Volume, High, Low, Links, IdHigh, IdLow;
        public readonly string Identity => $"{Volume:X8}-{IdHigh:X8}{IdLow:X8}-{Creation.dwHighDateTime:X8}{Creation.dwLowDateTime:X8}";
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, FileShare share,
        nint security, uint creation, uint flags, nint template);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle h, out Info i);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle h, [Out] char[] s, uint n, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetDriveTypeW(string root);

    internal static Info Inspect(SafeFileHandle h)
    {
        if (h.IsInvalid || !GetFileInformationByHandle(h, out var i)) throw new Win32Exception();
        if ((i.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
            throw new IOException("Link, junction or offline placeholder");
        return i;
    }

    private readonly List<SafeFileHandle> handles = [];
    public string Folder { get; private set; } = "";
    public string Identity { get; private set; } = "";
    public string Ini => Path.Combine(Folder, "desktop.ini");
    private static readonly string LocalAppData = Trim(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    private static readonly string TempDir = Trim(Path.GetTempPath());
    private static readonly string UserProfile = Trim(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    private static readonly string[] Protected =
    [
        Trim(Environment.SystemDirectory),
        Trim(Environment.GetFolderPath(Environment.SpecialFolder.Windows)),
        Trim(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)),
        Trim(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)),
        Trim(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)),
        Trim(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
        Trim(AppContext.BaseDirectory),
        Trim(Installation.Root),
        Trim(Journal.DefaultRoot)
    ];
    private static readonly string[] RootProtectedNames = ["Windows", "Program Files", "Program Files (x86)", "ProgramData"];
    private static string Trim(string path) => path.Length == 0 ? "" : Path.TrimEndingDirectorySeparator(path);
    private static bool Inside(string path, string parent) =>
        parent.Length > 0 &&
        path.StartsWith(parent, StringComparison.OrdinalIgnoreCase) &&
        (path.Length == parent.Length || path[parent.Length] == '\\');
    private static bool HasBadSegmentEnding(ReadOnlySpan<char> path)
    {
        for (int i = 0; i < path.Length; i++)
        {
            char c = path[i];
            if ((c is '\\' or '/') && i > 0 && path[i - 1] is '.' or ' ') return true;
        }
        return path.Length > 0 && path[^1] is '.' or ' ';
    }
    private static bool IsProtectedSegment(ReadOnlySpan<char> part) =>
        part.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) ||
        part.Equals("SYSTEM VOLUME INFORMATION", StringComparison.OrdinalIgnoreCase) ||
        part.Equals("RECOVERY", StringComparison.OrdinalIgnoreCase) ||
        part.Equals("WINDOWSAPPS", StringComparison.OrdinalIgnoreCase) ||
        part.Equals(".GIT", StringComparison.OrdinalIgnoreCase) ||
        part.Equals("BOOT", StringComparison.OrdinalIgnoreCase) ||
        part.Equals("EFI", StringComparison.OrdinalIgnoreCase);

    internal static FolderLease Open(string folder, string history) => OpenCore(folder, history, null);

    // Keep the normal ban on styling .git. Only GitExclude can inspect these metadata paths.
    internal static FolderLease OpenGitMetadata(string directory, string history, string gitRoot)
        => OpenCore(directory, history, gitRoot);

    private static FolderLease OpenCore(string folder, string history, string? gitRoot)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder) ||
            folder[0] is '\\' or '/' || folder[1] != ':' ||
            folder.AsSpan(2).Contains(':') || HasBadSegmentEnding(folder))
            throw new ArgumentException("Choose a local absolute directory");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var root = Path.GetPathRoot(full)!;
        if (full == root || GetDriveTypeW(root) is not (2 or 3))
            throw new UnauthorizedAccessException("Volume root or unsupported drive");
        if (string.Equals(full, TempDir, StringComparison.OrdinalIgnoreCase)
            || (Inside(full, LocalAppData) && !Inside(full, TempDir)))
            throw new UnauthorizedAccessException("Protected directory");
        var tail = full.AsSpan(root.Length);
        int firstSep = tail.IndexOf('\\');
        var top = firstSep < 0 ? tail : tail[..firstSep];
        foreach (var name in RootProtectedNames)
            if (top.Equals(name, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Protected directory");
        if (full.Equals(UserProfile, StringComparison.OrdinalIgnoreCase) ||
            full.Equals(LocalAppData, StringComparison.OrdinalIgnoreCase) ||
            (firstSep < 0 && top.Equals("Users", StringComparison.OrdinalIgnoreCase)))
            throw new UnauthorizedAccessException("Protected directory");

        string cleanHistory = Trim(history);
        var lease = new FolderLease();
        char[] buf = ArrayPool<char>.Shared.Rent(32768);
        try
        {
            int pos = root.Length;
            while (pos < full.Length)
            {
                int next = full.IndexOf('\\', pos);
                int end = next < 0 ? full.Length : next;
                var part = full.AsSpan(pos, end - pos);
                string path = end == full.Length ? full : full[..end];
                var h = CreateFileW(@"\\?\" + path, 128, FileShare.ReadWrite, 0, 3, 0x02200000, 0);
                lease.handles.Add(h);
                var info = Inspect(h);
                if (!info.Attributes.HasFlag(FileAttributes.Directory)) throw new DirectoryNotFoundException(path);
                if (end == full.Length) lease.Identity = info.Identity;
                uint size = GetFinalPathNameByHandleW(h, buf, (uint)buf.Length, 0);
                if (size == 0 || size >= buf.Length) throw new Win32Exception();
                var native = buf.AsSpan(0, (int)size);
                if (native.Length != path.Length + 4 || !native[..4].SequenceEqual(@"\\?\") ||
                    !native[4..].Equals(path.AsSpan(), StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Aliased path");
                if ((IsProtectedSegment(part) && !path.Equals(gitRoot, StringComparison.OrdinalIgnoreCase)) ||
                    Inside(path, cleanHistory))
                    throw new UnauthorizedAccessException("Protected directory");
                for (int i = 0; i < Protected.Length; i++)
                    if (Inside(path, Protected[i]))
                        throw new UnauthorizedAccessException("Protected directory");
                pos = end + 1;
            }
            lease.Folder = full;
            return lease;
        }
        catch { lease.Dispose(); throw; }
        finally { ArrayPool<char>.Shared.Return(buf); }
    }

    public void Dispose()
    {
        for (int i = handles.Count - 1; i >= 0; --i) handles[i].Dispose();
    }

    private static void ReadAll(SafeFileHandle h, Span<byte> buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = RandomAccess.Read(h, buffer[offset..], offset);
            if (read == 0) throw new EndOfStreamException();
            offset += read;
        }
    }

    // The Shell opens desktop.ini for writing. Allow that, but keep the file from
    // being removed or exchanged behind us until the final comparison finishes.
    internal SafeFileHandle PinIni()
    {
        var h = CreateFileW(@"\\?\" + Ini, 0x80000000, FileShare.ReadWrite, 0, 3, 0x00200000, 0);
        try
        {
            var info = Inspect(h);
            if (info.Links != 1 || (info.Attributes & (FileAttributes.Directory | FileAttributes.Encrypted)) != 0)
                throw new IOException("Unexpected desktop.ini");
            return h;
        }
        catch { h.Dispose(); throw; }
    }

    internal static void SetFileFlags(string path, FileAttributes flags, byte[] expected)
    {
        using var h = CreateFileW(@"\\?\" + path, 0x80000100, FileShare.Read, 0, 3, 0x00200000, 0);
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low != expected.Length) throw new IOException("File changed");
        byte[] buffer = ArrayPool<byte>.Shared.Rent(expected.Length);
        try
        {
            var span = buffer.AsSpan(0, expected.Length);
            ReadAll(h, span);
            if (!span.SequenceEqual(expected)) throw new IOException("File changed");
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
        File.SetAttributes(h, flags);
    }

    // Hold one exclusive, non-following handle from inspection through append. Never truncate
    // an existing exclude file or write through a link, including a second NTFS hard link.
    internal void AppendGitExclusions(Func<byte[], byte[]> suffix)
    {
        using var h = CreateFileW(@"\\?\" + Path.Combine(Folder, "exclude"),
            0xC0000000, FileShare.None, 0, 4, 0x00200000, 0);
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low > 1024 * 1024 ||
            (info.Attributes & (FileAttributes.Directory | FileAttributes.Encrypted | FileAttributes.ReadOnly)) != 0)
            return;
        byte[] existing = new byte[info.Low];
        ReadAll(h, existing);
        var extra = suffix(existing);
        if (extra.Length != 0) RandomAccess.Write(h, extra, existing.Length);
    }

    internal static byte[]? Read(string file, int limit = DesktopIni.Limit)
    {
        using var h = CreateFileW(@"\\?\" + file, 0x80000000, FileShare.Read, 0, 3, 0x00200000, 0);
        if (h.IsInvalid && Marshal.GetLastWin32Error() == 2) return null;
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low > limit ||
            (info.Attributes & (FileAttributes.Directory | FileAttributes.Encrypted)) != 0)
            throw new InvalidDataException("Linked, encrypted or oversized file");
        byte[] bytes = new byte[info.Low];
        ReadAll(h, bytes);
        return bytes;
    }

    internal static T? ReadPooled<T>(string file, int limit, Func<ReadOnlySpan<byte>, T> parse)
    {
        using var h = CreateFileW(@"\\?\" + file, 0x80000000, FileShare.Read, 0, 3, 0x00200000, 0);
        if (h.IsInvalid && Marshal.GetLastWin32Error() == 2) return default;
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low > limit ||
            (info.Attributes & (FileAttributes.Directory | FileAttributes.Encrypted)) != 0)
            throw new InvalidDataException("Linked, encrypted or oversized file");
        int length = (int)info.Low;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            var span = buffer.AsSpan(0, length);
            ReadAll(h, span);
            return parse(span);
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }
}
