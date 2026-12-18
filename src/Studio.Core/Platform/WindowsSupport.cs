namespace Studio.Core.Platform;

// Single place for Windows build capability decisions used by shell and UI adapters.
// Windows 10 keeps its standard frame and classic menu wording; Windows 11 opts into newer DWM features.
public static class WindowsSupport
{
    public const int Windows10Fallback = 17763; // Windows 10 1809
    public const int Windows10_2004 = 19041;
    public const int Windows11 = 22000;
    public static bool IsWindows11OrLater(int build) => build >= Windows11;
    public static bool UsesRoundedWindowCorners(int build) => build >= Windows11;
    // DWMWA_USE_IMMERSIVE_DARK_MODE was 19 before Windows 10 2004 and is 20 from 2004 onward.
    public static int DarkTitleBarAttribute(int build) => build >= Windows10_2004 ? 20 : 19;
}
