using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Studio.Core.Platform;

namespace Studio.App.Platform;

// Single place for DWM window-frame attributes. Windows 10 uses its supported dark-title-bar
// attribute and standard frame; only Windows 11 requests rounded corners.
internal static class WindowFrame
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct PointPx { public int X, Y; }
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointPx point);
    [StructLayout(LayoutKind.Sequential)]
    private struct RectPx { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public RectPx Monitor, Work; public int Flags; }
    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(PointPx point, int flags);
    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint hwnd, int flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int kind, out uint x, out uint y);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    private const int Nearest = 2;
    private const uint MoveOnly = 0x0001 | 0x0004 | 0x0010; // no size, no z-order, no activation

    private readonly record struct Screen(nint Monitor, Rect Work, double Scale);

    // The screen under the pointer, measured in its own points. WorkArea only knows the main one.
    private static Screen? ScreenAt(PointPx cursor)
    {
        nint monitor = MonitorFromPoint(cursor, Nearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfo(monitor, ref info) || GetDpiForMonitor(monitor, 0, out uint dpi, out _) != 0 || dpi == 0) return null;
        double scale = dpi / 96d;
        var work = info.Work;
        return new(monitor, new Rect(work.Left / scale, work.Top / scale, (work.Right - work.Left) / scale, (work.Bottom - work.Top) / scale), scale);
    }

    // Both Explorer popups use SizeToContent. On a short or scaled work area their
    // natural height can exceed the desktop, leaving an invalid range for Math.Clamp.
    internal static void FitPopup(Window window, Border root, Panel content, bool atCursor, double offset)
    {
        var screen = atCursor && GetCursorPos(out var start) ? ScreenAt(start) : null;
        var area = screen?.Work ?? SystemParameters.WorkArea;
        window.MaxWidth = Math.Max(1, area.Width - 24);
        window.MaxHeight = Math.Max(1, area.Height - 24);
        root.Child = new ScrollViewer
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false
        };
        window.Content = root;
        if (!atCursor) return;
        window.Loaded += (_, _) =>
        {
            if (!GetCursorPos(out var cursor)) return;
            nint handle = new WindowInteropHelper(window).Handle;
            if (ScreenAt(cursor) is { } there && there.Monitor != MonitorFromWindow(handle, Nearest))
            {
                var place = PopupPosition(there.Work, window.RenderSize, new Point(cursor.X / there.Scale, cursor.Y / there.Scale), offset);
                // Crossing to a screen with another scale moves the window again, so the place is given twice.
                for (int i = 0; i < 2; i++) SetWindowPos(handle, 0, (int)Math.Round(place.X * there.Scale), (int)Math.Round(place.Y * there.Scale), 0, 0, MoveOnly);
                return;
            }
            var dpi = VisualTreeHelper.GetDpi(window);
            var position = PopupPosition(SystemParameters.WorkArea, window.RenderSize,
                new Point(cursor.X / dpi.DpiScaleX, cursor.Y / dpi.DpiScaleY), offset);
            window.Left = position.X;
            window.Top = position.Y;
        };
    }

    internal static Point PopupPosition(Rect area, Size size, Point cursor, double offset) => new(
        Math.Clamp(cursor.X - size.Width / 2, area.Left + 12, Math.Max(area.Left + 12, area.Right - size.Width - 12)),
        Math.Clamp(cursor.Y - offset, area.Top + 12, Math.Max(area.Top + 12, area.Bottom - size.Height - 12)));

    public static void Apply(Window window, bool dark)
    {
        nint handle = new WindowInteropHelper(window).Handle;
        if (handle == 0) return;
        int build = App.WindowsBuild;
        int value = dark ? 1 : 0;
        int preferred = WindowsSupport.DarkTitleBarAttribute(build);
        if (DwmSetWindowAttribute(handle, preferred, ref value, sizeof(int)) != 0)
        {
            int fallback = preferred == 20 ? 19 : 20;
            DwmSetWindowAttribute(handle, fallback, ref value, sizeof(int));
        }
        if (WindowsSupport.UsesRoundedWindowCorners(build))
        {
            int round = DwmwcpRound;
            DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref round, sizeof(int));
        }
    }
}
