using System.IO;

namespace Studio.Art;

public sealed record CoverMatch(string Folder, string SourceFile, Design Style);

public static class CoverScanner
{
    private const FileAttributes UnsafeFlags = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.Directory;
    private static readonly string[] PriorityNames = ["cover", "folder", "poster", "front", "album", "thumb", "artwork", "banner", "backdrop", "icon"];
    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg"];

    private static bool IsSafeLocalFile(FileInfo f, long maxBytes = 4_000_000) =>
        f.Exists && (f.Attributes & UnsafeFlags) == 0 && f.Length >= 8 && f.Length <= maxBytes;

    public static string? FindCoverSource(string folder)
    {
        if (!Directory.Exists(folder)) return null;
        var dir = new DirectoryInfo(folder);
        if ((dir.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0) return null;

        var files = new List<FileInfo>();
        try
        {
            foreach (var f in dir.EnumerateFiles())
            {
                if (files.Count >= 2000) break;
                if ((f.Attributes & UnsafeFlags) != 0) continue;
                files.Add(f);
            }
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }

        foreach (var stem in PriorityNames)
        {
            foreach (var ext in ImageExtensions)
            {
                var hit = files.FirstOrDefault(f =>
                    f.Name.Equals(stem + ext, StringComparison.OrdinalIgnoreCase) && IsSafeLocalFile(f));
                if (hit != null) return hit.FullName;
            }
            var icoHit = files.FirstOrDefault(f =>
                f.Name.Equals(stem + ".ico", StringComparison.OrdinalIgnoreCase) &&
                !f.Name.StartsWith("cm-", StringComparison.OrdinalIgnoreCase) && IsSafeLocalFile(f));
            if (icoHit != null) return icoHit.FullName;
        }

        var largestImage = files
            .Where(f => ImageExtensions.Contains(f.Extension, StringComparer.OrdinalIgnoreCase) && IsSafeLocalFile(f))
            .OrderByDescending(f => f.Length)
            .FirstOrDefault();
        if (largestImage != null) return largestImage.FullName;

        var customIco = files
            .Where(f => f.Extension.Equals(".ico", StringComparison.OrdinalIgnoreCase) &&
                        !f.Name.StartsWith("cm-", StringComparison.OrdinalIgnoreCase) && IsSafeLocalFile(f))
            .OrderByDescending(f => f.Length)
            .FirstOrDefault();
        if (customIco != null) return customIco.FullName;

        var exe = files
            .Where(f => f.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) &&
                        !f.Name.Contains("unins", StringComparison.OrdinalIgnoreCase) &&
                        !f.Name.Contains("crash", StringComparison.OrdinalIgnoreCase) &&
                        IsSafeLocalFile(f, 512_000_000))
            .OrderByDescending(f => f.Length)
            .FirstOrDefault();
        return exe?.FullName;
    }

    public static CoverMatch? Detect(string folder, Design template, bool autoTint = true)
    {
        var source = FindCoverSource(folder);
        if (source == null) return null;
        try
        {
            byte[] png;
            if (Path.GetExtension(source).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                var icon = ShellIcon.ReadHighRes(source);
                png = Painter.Png(SafeImage.Rasterize(dc => dc.DrawImage(icon, SafeImage.Fit(icon, 512)), 512));
            }
            else
            {
                png = SafeImage.Import(source);
            }
            string rawName = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            if (string.IsNullOrWhiteSpace(rawName)) rawName = "Cover";
            // Never half of an emoji: it could not be saved.
            string title = rawName.Length > 40 ? rawName[..(char.IsHighSurrogate(rawName[39]) ? 39 : 40)] : rawName;
            var style = template.WithCover(png, autoTint) with { Name = title, English = title, Collection = "Covers" };
            return new CoverMatch(folder, source, style.Validate());
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static IReadOnlyList<CoverMatch> Scan(IEnumerable<string> folders, Design template, bool autoTint = true, CancellationToken token = default)
    {
        var matches = new List<CoverMatch>();
        foreach (var folder in folders)
        {
            token.ThrowIfCancellationRequested();
            var match = Detect(folder, template, autoTint);
            if (match != null) matches.Add(match);
        }
        return matches;
    }
}
