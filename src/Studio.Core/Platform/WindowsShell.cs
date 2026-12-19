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

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FolderCustomSettings
    {
        public uint Size, Mask;
        public nint ViewId;
        public nint WebViewTemplate;
        public uint WebViewTemplateLength;
        public nint WebViewTemplateVersion;
        public nint InfoTip;
        public uint InfoTipLength;
        public nint Clsid;
        public uint Flags;
        public nint IconFile;
        public uint IconFileLength;
        public int IconIndex;
        public nint Logo;
        public uint LogoLength;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int what, uint flags, string path, nint other);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetSetFolderCustomSettings(ref FolderCustomSettings settings, string path, uint readWrite);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateDirectoryW(string path, nint security);

    private const uint ForceWrite = 0x2;
    private const uint MaskIconFile = 0x10;
    internal const int MaxPath = 260;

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

    // Writing desktop.ini does not invalidate the folder preview/thumbnail Explorer cached before the
    // apply, so Medium and Large icons can keep drawing the old yellow folder. Asking the Shell to set
    // the same icon through SHGetSetFolderCustomSettings makes it read the folder again and drop that
    // preview (issue #6). The API limits pszPath to MAX_PATH characters.
    public static bool ShowCustomIcon(string folder, string iconName)
    {
        if (folder.Length >= MaxPath || iconName.Length == 0 || iconName.IndexOfAny(['\\', '/']) >= 0)
            return false;
        nint icon = Marshal.StringToHGlobalUni(iconName);
        try
        {
            var settings = new FolderCustomSettings
            {
                Size = (uint)Marshal.SizeOf<FolderCustomSettings>(),
                Mask = MaskIconFile,
                IconFile = icon,
                IconFileLength = 0,
                IconIndex = 0,
            };
            return SHGetSetFolderCustomSettings(ref settings, folder, ForceWrite) >= 0;
        }
        finally { Marshal.FreeHGlobal(icon); }
    }

    public static void NotifyChanged(string folder)
    {
        // Called only after releasing the transaction and folder handles.
        SHChangeNotify(UpdateDir, PathWFlush, folder, 0);
        SHChangeNotify(UpdateItem, PathWFlush, folder, 0);
        if (Path.GetDirectoryName(folder) is { Length: > 0 } parent)
            SHChangeNotify(UpdateDir, PathWFlush, parent, 0);
    }
}
