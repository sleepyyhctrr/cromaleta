namespace Studio.Core;

/// <summary>How folder paths compare on this system. Only Linux tells upper and lower case apart.</summary>
public static class FolderPaths
{
    public static StringComparer Comparer { get; } = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    public static StringComparison Comparison { get; } = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
}
