namespace Studio.Core.Unix;

internal static class UnixGit
{
    internal static readonly string[] Entries = OperatingSystem.IsMacOS() ? ["Icon?"] : [".directory", ".cm-*.png"];

    // The same rule as on Windows: only a real .git folder, or a worktree whose two pointers agree.
    internal static void TryAdd(string folder, string history, Func<byte[], byte[]> missing, Func<string, string?> pointer)
    {
        for (var dir = new DirectoryInfo(folder); dir?.Parent != null; dir = dir.Parent)
        {
            var marker = Path.Combine(dir.FullName, ".git");
            if (Native.InspectPath(marker) is not { } stat) continue;
            if (stat.IsDirectory) { Append(marker, history, missing); return; }
            if (!stat.IsFile || pointer(marker) is not { } line || !line.StartsWith("gitdir: ", StringComparison.Ordinal)) return;
            var admin = Path.GetFullPath(line[8..], dir.FullName);
            var group = Directory.GetParent(admin);
            if (group is not { Name: "worktrees", Parent: { Name: ".git" } common } || pointer(Path.Combine(admin, "commondir")) != "../..") return;
            if (pointer(Path.Combine(admin, "gitdir")) is not { Length: > 0 } back || Path.GetFullPath(back, admin) != marker) return;
            Append(common.FullName, history, missing);
            return;
        }
    }
    static void Append(string git, string history, Func<byte[], byte[]> missing)
    {
        using var repo = UnixFolder.Open(git, history, true);
        if (Native.InspectPath(Path.Combine(git, "info")) == null) repo.CreateChild("info");
        using var info = UnixFolder.Open(Path.Combine(git, "info"), history, true);
        info.Append("exclude", missing);
    }
}
