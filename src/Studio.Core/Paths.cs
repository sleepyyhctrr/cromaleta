using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Text;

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
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle h, StringBuilder s, uint n, uint flags);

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
    private static readonly string[] Protected =
    [
        Environment.SystemDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppContext.BaseDirectory, Journal.DefaultRoot
    ];
    private static bool Inside(string path, string parent) => parent.Length > 0 &&
        (path + "\\").StartsWith(Path.TrimEndingDirectorySeparator(parent) + "\\", StringComparison.OrdinalIgnoreCase);

    internal static FolderLease Open(string folder, string history)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder) ||
            folder.StartsWith('\\') || folder.StartsWith('/') || folder[1] != ':' ||
            folder[2..].Contains(':') || folder.Replace('/', '\\').Split('\\').Any(s => s.EndsWith('.') || s.EndsWith(' ')))
            throw new ArgumentException("Choose a local absolute directory");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var root = Path.GetPathRoot(full)!;
        if (full == root || new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw new UnauthorizedAccessException("Volume root or unsupported drive");
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.Equals(full, Path.TrimEndingDirectorySeparator(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
            || (Inside(full, local) && !Inside(full, Path.GetTempPath())) ||
            new[] { "Windows", "Program Files", "Program Files (x86)", "ProgramData" }.Any(name => Inside(full, Path.Combine(root, name))))
            throw new UnauthorizedAccessException("Protected directory");
        var lease = new FolderLease();
        try
        {
            var path = root;
            foreach (var part in full[root.Length..].Split('\\'))
            {
                path = Path.Combine(path, part);
                var h = CreateFileW(@"\\?\" + path, 128, FileShare.ReadWrite, 0, 3, 0x02200000, 0);
                lease.handles.Add(h);
                var info = Inspect(h);
                if (!info.Attributes.HasFlag(FileAttributes.Directory)) throw new DirectoryNotFoundException(path);
                lease.Identity = info.Identity;
                var buf = new StringBuilder(32768);
                uint size = GetFinalPathNameByHandleW(h, buf, (uint)buf.Capacity, 0);
                if (size == 0 || size >= buf.Capacity) throw new Win32Exception();
                string native = buf.ToString();
                if (!native.Equals(@"\\?\" + path, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Aliased path");
                if (part.ToUpperInvariant() is "$RECYCLE.BIN" or "SYSTEM VOLUME INFORMATION" or "RECOVERY"
                    or "WINDOWSAPPS" or ".GIT" or "BOOT" or "EFI" || Protected.Any(p => Inside(path, p)) || Inside(path, history))
                    throw new UnauthorizedAccessException("Protected directory");
            }
            if (new[] { Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Path.Combine(root,"Users"),Path.Combine(root,"Program Files"),Path.Combine(root,"Windows")
                }.Any(p => p.Equals(full, StringComparison.OrdinalIgnoreCase)))
                throw new UnauthorizedAccessException("Protected directory");
            lease.Folder = full;
            return lease;
        }
        catch { lease.Dispose(); throw; }
    }

    public void Dispose()
    {
        for (int i = handles.Count - 1; i >= 0; --i) handles[i].Dispose();
    }

    internal static void SetFileFlags(string path, FileAttributes flags, byte[] expected)
    {
        using var h = CreateFileW(@"\\?\" + path, 0x80000100, FileShare.Read, 0, 3, 0x00200000, 0);
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low != expected.Length) throw new IOException("File changed");
        using var input = new FileStream(h, FileAccess.Read);
        var buffer = new byte[expected.Length];
        input.ReadExactly(buffer);
        if (!buffer.AsSpan().SequenceEqual(expected)) throw new IOException("File changed");
        File.SetAttributes(h, flags);
    }

    internal static byte[]? Read(string file, int limit = DesktopIni.Limit)
    {
        using var h = CreateFileW(@"\\?\" + file, 0x80000000, FileShare.Read, 0, 3, 0x00200000, 0);
        if (h.IsInvalid && Marshal.GetLastWin32Error() == 2) return null;
        var info = Inspect(h);
        if (info.Links != 1 || info.High != 0 || info.Low > limit ||
            (info.Attributes & (FileAttributes.Directory | FileAttributes.Encrypted)) != 0)
            throw new InvalidDataException("Linked, encrypted or oversized file");
        using var stream = new FileStream(h, FileAccess.Read);
        byte[] bytes = new byte[info.Low];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
