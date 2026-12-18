using System.Globalization;
using Studio.Art;

namespace Studio.App;

internal enum UiLanguage { Spanish, English, SimplifiedChinese }

internal static class Localization
{
    // Only choose a language from the OS when there is no saved preference.
    internal static UiLanguage DefaultFor(CultureInfo culture)
    {
        if (culture.TwoLetterISOLanguageName == "es") return UiLanguage.Spanish;
        if (culture.Name is "zh-Hans" or "zh-CN" or "zh-SG" || culture.Parent.Name == "zh-Hans")
            return UiLanguage.SimplifiedChinese;
        return UiLanguage.English;
    }

    internal static string Tr(this UiLanguage language, string es, string en, string? zh = null) => language switch
    {
        UiLanguage.Spanish => es,
        UiLanguage.SimplifiedChinese => zh ?? Chinese.Text(en),
        _ => en
    };

    internal static string Text(this UiLanguage language, string value) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Text(value) : value;
    internal static string? Error(this UiLanguage language, string? value) =>
        value == null ? null : language.Text(value);
    internal static string Category(this UiLanguage language, string value) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Name(value) : value;
    internal static string Title(this UiLanguage language, Design design) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Title(design) : design.Title(language == UiLanguage.English);
    internal static string Symbol(this UiLanguage language, string id) =>
        language == UiLanguage.SimplifiedChinese ? Chinese.Symbol(id) : Catalog.Title(id, language == UiLanguage.English);
    internal static string[] Labels(this UiLanguage language, string[] es, string[] en) => language switch
    {
        UiLanguage.Spanish => es,
        UiLanguage.SimplifiedChinese => Array.ConvertAll(en, Chinese.Text),
        _ => en
    };

    // The editor and search index must agree on display names, e.g. Shape.Cut is "Chamfer".
    internal static readonly string[] Textures =
        ["Smooth", "Grain", "Stripes", "Dots", "Mesh", "Volcanic magma", "Arctic frost", "Stellar nebula", "Wood grain", "Pebbled leather", "Brushed metal", "Carbon fiber", "Boreal aurora"];
    internal static readonly string[] Shapes =
        ["Classic", "Soft", "Chamfer", "Card", "Custom", "Windows 11", "File box", "Envelope", "Notebook", "Minimal",
         "Vault", "Folio", "Pouch", "Tray", "Satchel", "Clip", "Buckle", "Prism",
         "Commits", "Zipper", "Parcel", "Spiral", "Crop", "Kintsugi",
         "Clapper", "Vinyl", "Polaroid", "Swatches", "Cassette", "Sketchpad",
         "Pass", "Wallet", "Basket", "Calendar", "Blueprint", "Book",
         "Terminal", "Circuit", "Server", "Cartridge", "Vault Lock", "Cloud",
         "Briefcase", "Airmail", "Lab Flask", "Botanical", "Capsule", "Origami",
         "Calculator", "Clipboard", "Geometry Kit", "Lab Glass", "Diploma", "Language Cards",
         "Camera Lens", "Paint Palette", "Cash Envelope", "Film Strip", "Canvas Easel", "Brush Roll",
         "Recipe Tin", "Toolbox", "First Aid", "Plant Pot", "Fish Tank", "Suitcase", "Lunchbox", "Coffee Maker",
         "Piggy Bank", "Ledger", "Cash Register", "Coin Jar", "Safe Box", "Certificate",
         "Apple Crate", "Invoice Folder", "Snow Globe", "Umbrella", "Pumpkin", "Gift Box", "Love Letter", "Cake Stand", "Passport", "Alarm Clock", "Party Popper"];
}
