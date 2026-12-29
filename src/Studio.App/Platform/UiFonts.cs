using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using Studio.Core.Platform;

namespace Studio.App.Platform;

// Select MDL2 explicitly on Windows 10. Private-use characters cannot rely on general
// font fallback, and installing a newer font should not silently change the layout.
internal static class UiFonts
{
    private static readonly bool Modern = WindowsSupport.IsWindows11OrLater(App.WindowsBuild);
    public static readonly FontFamily Text = new(Modern ? "Segoe UI Variable Text, Segoe UI" : "Segoe UI");
    static readonly string Latin = Text.Source;

    // The same character is drawn in another way in each language. Without a font of its own, Windows takes the Japanese one.
    internal static string Han(UiLanguage language) => language switch
    {
        UiLanguage.SimplifiedChinese => "Microsoft YaHei UI, Microsoft YaHei",
        UiLanguage.TraditionalChinese => "Microsoft JhengHei UI, Microsoft JhengHei",
        UiLanguage.Korean => "Malgun Gothic",
        _ => ""
    };
    static FontFamily With(string first, string han) => new(han.Length == 0 ? first : first + ", " + han);
    internal static FontFamily For(UiLanguage language) => With(Latin, Han(language));

    /// <summary>The letters of a window and of what floats over it, in the language that it speaks.</summary>
    internal static void Dress(Window window, UiLanguage language)
    {
        window.FontFamily = For(language);
        if (Han(language).Length > 0 || language == UiLanguage.Japanese) window.Language = XmlLanguage.GetLanguage(language.Code());
        else window.ClearValue(FrameworkElement.LanguageProperty);
        if (Application.Current is { } app) app.Resources["TipTypeface"] = With(SystemFonts.StatusFontFamily.Source, Han(language));
    }

    internal static string Glyph(string glyph) => glyph;

    public static readonly FontFamily Icons = new(Modern ? "Segoe Fluent Icons, Segoe MDL2 Assets" : "Segoe MDL2 Assets");
}
