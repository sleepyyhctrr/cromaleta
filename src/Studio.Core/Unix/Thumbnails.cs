using System.Security.Cryptography;
using System.Text;

namespace Studio.Core.Unix;

/// <summary>Thunar draws folders from the shared thumbnail cache, which only notices changes of a whole second.
/// Forgetting the folder's entry is safe: any desktop makes it again when it is needed.</summary>
internal static class Thumbnails
{
    // The address exactly as GLib writes it, because its MD5 is the name of the file.
    internal static string Address(string path)
    {
        var text = new StringBuilder("file://");
        foreach (byte b in Encoding.UTF8.GetBytes(path))
            if (char.IsAsciiLetterOrDigit((char)b) || b < 128 && "-_.!~*'()/&=:@+$,".Contains((char)b)) text.Append((char)b); else text.Append('%').Append(b.ToString("X2"));
        return text.ToString();
    }
    internal static void Forget(string folder)
    {
        if (!OperatingSystem.IsLinux()) return;
        try
        {
            var cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } set && Path.IsPathFullyQualified(set) ? set
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
            var root = Path.Combine(cache, "thumbnails");
            if (!Directory.Exists(root)) return;
            string name = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(Address(folder)))) + ".png";
            var fail = Path.Combine(root, "fail");
            foreach (var place in new[] { "normal", "large", "x-large", "xx-large" }.Select(s => Path.Combine(root, s)).Concat(Directory.Exists(fail) ? Directory.GetDirectories(fail) : []))
                File.Delete(Path.Combine(place, name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
