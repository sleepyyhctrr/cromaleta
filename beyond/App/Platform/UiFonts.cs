using System.Windows;
using System.Windows.Media;

namespace Studio.App.Platform;

internal static class UiFonts
{
    public static readonly FontFamily Text = new("Cromaleta Sans");
    internal static void Dress(Window window, UiLanguage language) => window.FontFamily = Text;

    // The local Fluent subset has equivalents for these newer Segoe code points.
    internal static string Glyph(string glyph) => glyph switch
    {
        "\uE768" => "\uE72A", // play
        "\uE771" => "\uE790", // theme
        "\uE838" => "\uE8B7", // styled folders
        "\uE840" => "\uE718", // pinned
        "\uE8B3" => "\uE762", // select all
        "\uE928" => "\uEA80", // ideas
        "\uE943" => "\uE8FD", // branch
        _ => glyph
    };

    public static readonly FontFamily Icons = new("Cromaleta Icons");
}
