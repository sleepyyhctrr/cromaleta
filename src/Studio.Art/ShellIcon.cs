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

    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        // The result is looked at here: a list without the icon gives way to the next one.
        [PreserveSig] int Add(nint hbmImage, nint hbmMask, ref int pi);
        [PreserveSig] int ReplaceIcon(int i, nint hicon, ref int pi);
        [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
        [PreserveSig] int Replace(int i, nint hbmImage, nint hbmMask);
        [PreserveSig] int AddMasked(nint hbmImage, int crMask, ref int pi);
        [PreserveSig] int Draw(nint pimldp);
        [PreserveSig] int Remove(int i);
        [PreserveSig] int GetIcon(int i, int flags, out nint picon);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern nuint SHGetFileInfoW(string path, uint attr, out FileInfo info, uint size, uint flags);
    [DllImport("shell32.dll")]
    private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);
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

    public static BitmapSource ReadHighRes(string path)
    {
        if (SHGetFileInfoW(path, 0, out var info, (uint)Marshal.SizeOf<FileInfo>(), 0x4000) != 0)
        {
            var iid = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
            foreach (int listKind in new[] { 4, 2 }) // SHIL_JUMBO (256), SHIL_EXTRALARGE (48)
            {
                if (SHGetImageList(listKind, ref iid, out var list) == 0)
                {
                    try
                    {
                        if (list.GetIcon(info.Index, 1, out nint icon) == 0 && icon != 0)
                        {
                            try
                            {
                                var src = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                                src.Freeze();
                                return src;
                            }
                            finally { DestroyIcon(icon); }
                        }
                    }
                    finally { Marshal.ReleaseComObject(list); }
                }
            }
        }
        return Read(path);
    }
}
