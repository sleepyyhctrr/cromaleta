using System.ComponentModel;
using System.Text;
using Studio.Core.Platform;

namespace Studio.Core;

// A failed local ignore update must never invalidate a successfully applied design.
internal static class GitExclude
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly string[] Entries = OperatingSystem.IsWindows() ? ["desktop.ini", "cm-*.ico"] : Unix.UnixGit.Entries;

    private static string? ReadPointer(string path)
    {
        var bytes = FolderLease.Read(path, 32768);
        if (bytes == null) return null;
        var line = Utf8.GetString(bytes).TrimEnd('\r', '\n');
        return line.AsSpan().ContainsAny('\0', '\r', '\n') ? null : line;
    }

    private static byte[] MissingEntries(byte[] bytes)
    {
        var text = Utf8.GetString(bytes).TrimStart('\uFEFF');
        if (text.Contains('\0')) return [];
        var seen = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var missing = Entries.Where(entry => !seen.Contains(entry)).ToArray();
        if (missing.Length == 0) return [];
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var prefix = text.Length > 0 && text[^1] is not ('\r' or '\n') ? newline : "";
        return Utf8.GetBytes(prefix + string.Join(newline, missing) + newline);
    }

    private static void Append(string git, string history)
    {
        using var repo = FolderLease.OpenGitMetadata(git, history, git);
        var info = Path.Combine(git, "info");
        if (!Path.Exists(info)) WindowsShell.CreateDirectory(info);
        using var metadata = FolderLease.OpenGitMetadata(info, history, git);
        metadata.AppendGitExclusions(MissingEntries);
    }

    public static bool InRepository(string folder)
    {
        for (var dir = new DirectoryInfo(folder); dir?.Parent != null; dir = dir.Parent)
            if (Path.Exists(Path.Combine(dir.FullName, ".git"))) return true;
        return false;
    }

    public static void TryAdd(string folder, string history)
    {
        try
        {
            if (!OperatingSystem.IsWindows()) { Unix.UnixGit.TryAdd(folder, history, MissingEntries, ReadPointer); return; }
            // The caller already holds every ancestor of the styled folder.
            for (var dir = new DirectoryInfo(folder); dir?.Parent != null; dir = dir.Parent)
            {
                var marker = Path.Combine(dir.FullName, ".git");
                FileAttributes attrs;
                try { attrs = File.GetAttributes(marker); }
                catch (FileNotFoundException) { continue; }
                if ((attrs & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) return;
                if ((attrs & FileAttributes.Directory) != 0)
                {
                    Append(marker, history);
                    return;
                }

                // Linked worktrees must point back to this exact marker. Never accept
                // an arbitrary gitdir/commondir as a destination for an external write.
                var pointer = ReadPointer(marker);
                if (pointer == null || !pointer.StartsWith("gitdir: ", StringComparison.Ordinal)) return;
                var admin = Path.GetFullPath(pointer[8..], dir.FullName);
                var group = Directory.GetParent(admin);
                var common = group?.Parent;
                if (common == null || group!.Name != "worktrees" || common.Name != ".git") return;
                using var worktree = FolderLease.OpenGitMetadata(admin, history, common.FullName);
                if (ReadPointer(Path.Combine(admin, "commondir")) != "../..") return;
                var back = ReadPointer(Path.Combine(admin, "gitdir"));
                if (string.IsNullOrEmpty(back) ||
                    !Path.GetFullPath(back, admin).Equals(marker, StringComparison.OrdinalIgnoreCase)) return;
                Append(common.FullName, history);
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or Win32Exception or NotSupportedException or InvalidDataException or System.Security.SecurityException)
        {
            // Optional hygiene only. Leave unknown or unavailable metadata untouched.
        }
    }
}
