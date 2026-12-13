using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.ComponentModel;

namespace Studio.Art;

public static class ShellIcon
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileInfo
    {
        public nint Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Type;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern nuint SHGetFileInfoW(string path, uint attr, out FileInfo info, uint size, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);

    public static BitmapSource Read(string folder)
    {
        if (SHGetFileInfoW(folder, 0, out var info, (uint)Marshal.SizeOf<FileInfo>(), 0x100) == 0 || info.Icon == 0)
            throw new Win32Exception();
        try
        {
            var src = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        finally { DestroyIcon(info.Icon); }
    }
}
