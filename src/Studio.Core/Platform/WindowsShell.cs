using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Studio.Core.Platform;

// Win32 Explorer notifications and atomic directory creation live here so the transaction
// engine stays free of shell P/Invokes. A macOS port replaces this file with Finder equivalents.
internal static class WindowsShell
{
    private const uint PathWFlush = 0x0005 | 0x1000;
    private const int Mkdir = 0x00000008;
    private const int UpdateDir = 0x00001000;
    private const int UpdateItem = 0x00002000;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int what, uint flags, string path, nint other);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateDirectoryW(string path, nint security);

    public static void CreateDirectory(string path)
    {
        if (!CreateDirectoryW(@"\\?\" + path, 0))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == 183) throw new IOException("A folder or file with that name already exists.");
            throw new Win32Exception(error);
        }
    }

    public static void NotifyCreated(string folder)
        => SHChangeNotify(Mkdir, PathWFlush, folder, 0);

    public static void NotifyChanged(string folder)
    {
        // Called only after releasing the transaction and folder handles.
        SHChangeNotify(UpdateDir, PathWFlush, folder, 0);
        SHChangeNotify(UpdateItem, PathWFlush, folder, 0);
        if (Path.GetDirectoryName(folder) is { Length: > 0 } parent)
            SHChangeNotify(UpdateDir, PathWFlush, parent, 0);
    }
}
