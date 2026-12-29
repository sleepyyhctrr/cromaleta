using System.Windows;
using System.Windows.Input;

namespace Studio.App.Platform;

internal static class WindowFrame
{
    internal static void FitPopup(System.Windows.Window window, Border root, Panel content, bool atCursor, double offset)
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
        // Opened from a file manager: appear beside the pointer, on its screen, as on Windows.
        window.Opacity = 0;
        window.Loaded += async (_, _) =>
        {
            var pointer = await Pointer.Find(window);
            var screen = pointer is { } p ? window.Screens.ScreenFromPoint(p) ?? window.Screens.Primary : window.Screens.Primary;
            double scale = screen?.Scaling ?? 1;
            var work = screen?.WorkingArea ?? new Avalonia.PixelRect(0, 0, 1280, 800);
            double w = window.Bounds.Width * scale, h = window.Bounds.Height * scale, edge = 12 * scale;
            double x = pointer is { } at ? at.X - w / 2 : work.X + (work.Width - w) / 2, y = pointer is { } to ? to.Y - offset * scale : work.Y + (work.Height - h) / 2;
            window.Position = new((int)Math.Clamp(x, work.X + edge, Math.Max(work.X + edge, work.Right - w - edge)), (int)Math.Clamp(y, work.Y + edge, Math.Max(work.Y + edge, work.Bottom - h - edge)));
            window.Opacity = 1;
            window.Activate();
        };
    }

    public static void Apply(System.Windows.Window window, bool dark)
    {
        window.RequestedThemeVariant = dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        System.Windows.Media.FontFamily.OnDark = dark;
        window.FontFamily = UiFonts.Text;
    }
}
