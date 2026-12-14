using System.Runtime.InteropServices;

namespace Studio.Core;

// Updates live below the original install. Preferences, shortcuts and portable data stay at the root.
public static class Installation
{
    public const string Versions = ".cromaleta-versions";
    public static string Root { get; } = FindRoot(AppContext.BaseDirectory);
    public static bool IsPackaged { get; } = DetectPackaged();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int length, char[]? name);

    private static bool DetectPackaged()
    {
        try
        {
            int length = 0;
            // ERROR_INSUFFICIENT_BUFFER (122) means the process has an MSIX / Store package identity.
            return GetCurrentPackageFullName(ref length, null) == 122;
        }
        catch
        {
            return false;
        }
    }

    public static string FindRoot(string path)
    {
        var here = new DirectoryInfo(path);
        if (here.Parent is { Name: Versions, Parent: { } root } && Guid.TryParseExact(here.Name, "N", out _)
            && File.Exists(Path.Combine(root.FullName, "Cromaleta.exe"))) return root.FullName;
        return Path.TrimEndingDirectorySeparator(here.FullName);
    }
}
