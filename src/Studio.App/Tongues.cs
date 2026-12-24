using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Studio.App;

/// <summary>A text with things in it, as «{n} folders». It keeps the text without them, which is what a language is asked for.</summary>
[InterpolatedStringHandler]
internal readonly struct Told
{
    readonly StringBuilder text, template;
    readonly List<string> things;
    public Told(int literal, int count) => (text, template, things) = (new(literal + count * 8), new(literal + count * 3), new(count));
    public void AppendLiteral(string part) { text.Append(part); template.Append(part.Replace("{", "{{").Replace("}", "}}")); }
    public void AppendFormatted<T>(T thing) => Add(thing?.ToString() ?? "");
    public void AppendFormatted<T>(T thing, string? format) => Add(thing is IFormattable measured ? measured.ToString(format, CultureInfo.CurrentCulture) : thing?.ToString() ?? "");
    void Add(string thing) { text.Append(thing); template.Append('{').Append(things.Count).Append('}'); things.Add(thing); }
    public static implicit operator Told(string plain) { var made = new Told(plain.Length, 0); made.AppendLiteral(plain); return made; }
    internal string Template => template.ToString();
    internal string With(string other) => string.Format(CultureInfo.CurrentCulture, other, [.. things]);
    public override string ToString() => text.ToString();
}

/// <summary>The languages that are a file: the English text and, after a tab, its own. Spanish, English and Chinese are written beside the code.
/// What a file does not have is said in English.</summary>
internal static class Tongues
{
    internal static readonly (UiLanguage Language, string Code, string Name)[] All =
    [
        (UiLanguage.Spanish, "es", "Español"), (UiLanguage.English, "en", "English"), (UiLanguage.SimplifiedChinese, "zh-Hans", "简体中文"),
        (UiLanguage.German, "de", "Deutsch"), (UiLanguage.French, "fr", "Français"), (UiLanguage.Italian, "it", "Italiano"), (UiLanguage.Portuguese, "pt-BR", "Português"),
        (UiLanguage.Japanese, "ja", "日本語"), (UiLanguage.Korean, "ko", "한국어"), (UiLanguage.Russian, "ru", "Русский"),
        (UiLanguage.TraditionalChinese, "zh-Hant", "繁體中文"), (UiLanguage.Polish, "pl", "Polski"), (UiLanguage.Turkish, "tr", "Türkçe")
    ];
    static readonly ConcurrentDictionary<UiLanguage, Dictionary<string, string>> read = new();

    internal static bool IsFile(this UiLanguage language) => language > UiLanguage.SimplifiedChinese;
    internal static string Code(this UiLanguage language) => All[(int)language].Code;
    internal static CultureInfo Culture(this UiLanguage language) => CultureInfo.GetCultureInfo(language.Code());
    internal static UiLanguage? Of(string? code) => All.FirstOrDefault(t => t.Code == code) is { Code: not null } found ? found.Language : null;

    internal static string Say(this UiLanguage language, string english) => language.IsFile() ? Words(language).GetValueOrDefault(english, english) : english;
    internal static string Say(this UiLanguage language, Told english)
    {
        if (!Words(language).TryGetValue(english.Template, out var own)) return english.ToString();
        try { return english.With(own); }
        catch (FormatException) { return english.ToString(); }
    }

    internal static Dictionary<string, string> Words(UiLanguage language) => read.GetOrAdd(language, static l =>
    {
        var words = new Dictionary<string, string>(StringComparer.Ordinal);
        using var file = typeof(Tongues).Assembly.GetManifestResourceStream("Language." + l.Code());
        if (file == null) return words;
        using var text = new StreamReader(file);
        while (text.ReadLine() is { } line)
            if (line.Split('\t') is [{ Length: > 0 } english, { Length: > 0 } own]) words[english.Replace("\\n", "\n")] = own.Replace("\\n", "\n");
        return words;
    });
}
