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

    // Both Explorer popups use SizeToContent. On a short or scaled work area their
    // natural height can exceed the desktop, leaving an invalid range for Math.Clamp.
    internal static void FitPopup(Window window, Border root, Panel content, bool atCursor, double offset)
    {
        var area = SystemParameters.WorkArea;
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
