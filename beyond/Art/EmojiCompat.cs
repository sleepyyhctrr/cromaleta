using System.IO;

namespace System.Windows.Media;

// Kept in beyond/Art rather than beyond/Compat so Compat/Ui/PixelText.cs continues to resolve Avalonia.Media.GlyphTypeface.
// Colour emoji tables (Segoe UI Emoji COLR/CPAL) are Windows-only; TryGetGlyphTypeface returns false so Studio.Art.Emoji fails cleanly on Linux/macOS.
internal sealed class GlyphTypeface
{
    public Uri FontUri => throw new NotSupportedException();
    public Stream GetFontStream() => throw new NotSupportedException();
    public Geometry GetGlyphOutline(ushort glyphIndex, double renderingEmSize, double hintingEmSize) => throw new NotSupportedException();
}

internal sealed class GlyphRun
{
    public GlyphTypeface GlyphTypeface => throw new NotSupportedException();
    public IList<ushort> GlyphIndices => [];
    public IList<double> AdvanceWidths => [];
    public IList<Point>? GlyphOffsets => null;
    public Point BaselineOrigin => default;
}

internal sealed class GlyphRunDrawing(GlyphRun glyphRun) : Drawing
{
    public GlyphRun GlyphRun { get; } = glyphRun;
}

internal static class EmojiTypefaceExtensions
{
    public static bool TryGetGlyphTypeface(this Typeface _, out GlyphTypeface glyphTypeface)
    {
        glyphTypeface = null!;
        return false;
    }
}
