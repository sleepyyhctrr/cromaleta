using System.IO;
using System.Text.Json;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>Remembers the design behind each icon that was put somewhere. The history keeps the icon, which is only a picture; with the design,
/// <summary>Remembers which design produced each icon hash, so a folder whose icon we drew can be recognised and dressed again safely.</summary>
internal sealed class Looks(Journal journal)
{
    const int Largest = 1024 * 1024;
    readonly string folder = Path.Combine(journal.Root, "looks");
    string FileOf(string iconHash) => Path.Combine(folder, iconHash[..Math.Min(32, iconHash.Length)] + ".json");

    /// <summary>The icon of a design, which from now on knows where it comes from.</summary>
    internal byte[] Icon(Design design)
    {
        byte[] icon = Painter.Ico(design);
        try
        {
            string file = FileOf(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(icon)));
            if (!File.Exists(file) && JsonSerializer.SerializeToUtf8Bytes(design) is { Length: <= Largest } note)
            {
                Directory.CreateDirectory(folder);
                Journal.Atomic(file, note, true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journal.Log(ex); }
        return icon;
    }

    internal Design? Of(string iconHash)
    {
        if (iconHash.Length < 32 || !iconHash.All(char.IsAsciiHexDigit)) return null;
        try
        {
            string file = FileOf(iconHash);
            return File.Exists(file) && new FileInfo(file).Length <= Largest ? JsonSerializer.Deserialize<Design>(File.ReadAllBytes(file))?.Validate() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or FormatException or ArgumentException or NotSupportedException or NullReferenceException) { return null; }
    }
}
