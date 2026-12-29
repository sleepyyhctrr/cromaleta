using Studio.Core.Platform;

namespace Studio.Core;

// Updates live below the original install. Preferences, shortcuts and portable data stay at the root.
public static class Installation
{
    public const string Versions = ".cromaleta-versions";
    public static string Root { get; } = FindRoot(AppContext.BaseDirectory);
    public static bool IsPackaged { get; } = WindowsPackage.IsPackaged();

    public static string FindRoot(string path)
    {
        var here = new DirectoryInfo(path);
        if (here.Parent is { Name: Versions, Parent: { } root } && Guid.TryParseExact(here.Name, "N", out _)
            && File.Exists(Path.Combine(root.FullName, OperatingSystem.IsWindows() ? "Cromaleta.exe" : "Cromaleta"))) return root.FullName;
        return Path.TrimEndingDirectorySeparator(here.FullName);
    }
}
