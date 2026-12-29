using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace System.Windows.Media;

public static class FontSetup
{
    sealed class Collection : FontCollectionBase
    {
        public override Uri Key { get; } = new("fonts:cromaleta");
        public Collection() { foreach (var name in BundledFonts.Files) { using var stream = BundledFonts.Open(name); TryAddGlyphTypeface(stream, out _); } }
    }
    public static AppBuilder WithCromaletaFonts(this AppBuilder builder) => builder
        .UsePixelText()
        .With(new FontManagerOptions { DefaultFamilyName = "fonts:cromaleta#Cromaleta Sans" })
        .ConfigureFonts(manager => manager.AddFontCollection(new Collection()));
}
