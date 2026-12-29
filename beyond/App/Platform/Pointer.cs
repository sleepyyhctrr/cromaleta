using Avalonia;
using Avalonia.Controls;
using System.Runtime.InteropServices;

namespace Studio.App.Platform;

/// <summary>Where the mouse is, in screen pixels, before any window of this program has seen it.</summary>
internal static partial class Pointer
{
    [LibraryImport("libX11.so.6")] private static partial nint XOpenDisplay(nint name);
    [LibraryImport("libX11.so.6")] private static partial nint XDefaultRootWindow(nint display);
    [LibraryImport("libX11.so.6")] private static partial int XCloseDisplay(nint display);
    [LibraryImport("libX11.so.6")] private static partial int XQueryPointer(nint display, nint window, out nint root, out nint child, out int x, out int y, out int insideX, out int insideY, out uint mask);
    [StructLayout(LayoutKind.Sequential)] private struct CGPoint { public double X, Y; }
    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")] private static partial nint CGEventCreate(nint source);
    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")] private static partial CGPoint CGEventGetLocation(nint e);
    [LibraryImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")] private static partial void CFRelease(nint e);

    static PixelPoint? X11()
    {
        nint display = XOpenDisplay(0);
        if (display == 0) return null;
        try { return XQueryPointer(display, XDefaultRootWindow(display), out _, out _, out int x, out int y, out _, out _, out _) != 0 ? new(x, y) : null; }
        finally { XCloseDisplay(display); }
    }

    internal static async Task<PixelPoint?> Find(Window owner)
    {
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                nint e = CGEventCreate(0);
                if (e == 0) return null;
                try { var p = CGEventGetLocation(e); return new((int)p.X, (int)p.Y); } finally { CFRelease(e); }
            }
            if (!OperatingSystem.IsLinux()) return null;
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"))) return X11();
            return await UnderWayland(owner);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return null; }
    }

    // Wayland tells a program about the pointer only while it is over one of its windows. An invisible one that covers
    // the screen for an instant gets that message, and is gone before the popup appears.
    static async Task<PixelPoint?> UnderWayland(Window owner)
    {
        var found = new TaskCompletionSource<PixelPoint?>();
        var sheet = new Window
        {
            WindowDecorations = WindowDecorations.None, WindowState = WindowState.FullScreen, ShowInTaskbar = false, ShowActivated = false, Topmost = true,
            TransparencyLevelHint = [WindowTransparencyLevel.Transparent], Background = Avalonia.Media.Brushes.Transparent, Title = "Cromaleta"
        };
        void Seen(object? sender, Avalonia.Input.PointerEventArgs e) => found.TrySetResult(sheet.PointToScreen(e.GetPosition(sheet)));
        sheet.PointerEntered += Seen;
        sheet.PointerMoved += Seen;
        sheet.Show();
        await Task.WhenAny(found.Task, Task.Delay(250));
        found.TrySetResult(null);
        sheet.Close();
        return await found.Task;
    }
}
