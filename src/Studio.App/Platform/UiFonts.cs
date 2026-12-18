using System.Windows.Media;
using Studio.Core.Platform;

namespace Studio.App.Platform;

// Select MDL2 explicitly on Windows 10. Private-use characters cannot rely on general
// font fallback, and installing a newer font should not silently change the layout.
internal static class UiFonts
{
    private static readonly bool Modern = WindowsSupport.IsWindows11OrLater(App.WindowsBuild);
    public static readonly FontFamily Text = new(Modern ? "Segoe UI Variable Text, Segoe UI" : "Segoe UI");
    public static readonly FontFamily Icons = new(Modern ? "Segoe Fluent Icons, Segoe MDL2 Assets" : "Segoe MDL2 Assets");
}
