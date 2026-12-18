using System.Runtime.InteropServices;

namespace Studio.Core.Platform;

// Detects MSIX / Microsoft Store package identity for the current process.
// Returns false for unpackaged installer and portable builds on every supported Windows version.
internal static class WindowsPackage
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int length, char[]? name);

    public static bool IsPackaged()
    {
        try
        {
            int length = 0;
            // ERROR_INSUFFICIENT_BUFFER (122) means the process has package identity.
            return GetCurrentPackageFullName(ref length, null) == 122;
        }
        catch
        {
            return false;
        }
    }
}
