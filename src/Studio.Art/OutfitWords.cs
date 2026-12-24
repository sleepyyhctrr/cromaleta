using System.Globalization;
using System.Text;

namespace Studio.Art;

public enum ConceptFamily
{
    Work = 0,
    Money = 1,
    Creative = 2,
    Home = 3,
    Knowledge = 4,
    Travel = 5,
    Health = 6,
    Tech = 7
}

internal enum SeriesKind { None, Year, Month, Numbered }

internal readonly record struct SeriesMatch(SeriesKind Kind, int Number, int Year, int Month);

internal sealed record FolderConcept(
    string Id,
    ConceptFamily Family,
    int MemberIndex,
    Shape? PhysicalShape,
    string[] Symbols,
    string[] Es,
    string[] En,
    string[] Zh);

internal readonly record struct NameAnalysis(
    FolderConcept? Concept,
    SeriesMatch Series,
    double Confidence,
    bool IsSensitive = false);

/// <summary>Multilingual folder-name vocabulary (Spanish, English, Simplified Chinese) and precision-first matching.</summary>
internal static class OutfitWords
{
    // One name, even when it is written with a capital inside: a MacBook is not a book. It goes first, because the vocabulary below is split with it.
    private static readonly HashSet<string> Whole = new(StringComparer.Ordinal)
    {
        "youtube", "github", "gitlab", "onedrive", "dropbox", "icloud", "playstation", "wordpress", "macbook", "chromebook",
        "facebook", "soundcloud", "quickbooks", "testflight", "openoffice", "libreoffice", "photoshop", "appstore", "playstore",
        "notebook", "notebooks", "sketchbook", "screenshot", "screenshots", "audiobook", "audiobooks"
    };

    internal static readonly IReadOnlyList<FolderConcept> Concepts = BuildConcepts();

    private static readonly Dictionary<string, FolderConcept> ConceptById = Concepts.ToDictionary(c => c.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, FolderConcept> EsSingleWord = BuildLanguageSingleWordIndex(es: true);
    private static readonly Dictionary<string, FolderConcept> EnSingleWord = BuildLanguageSingleWordIndex(es: false);
    private static readonly List<(string[] Words, FolderConcept? Concept)> Expressions = BuildExpressionIndex();
    private static readonly List<(string Term, FolderConcept? Concept)> ChineseExpressions = BuildChineseExpressionIndex();
    private static readonly List<(string Term, FolderConcept Concept)> ChineseMulti = BuildChineseMultiIndex();
    private static readonly Dictionary<string, FolderConcept> ChineseExact = BuildChineseExactIndex();

    private static readonly HashSet<string> SensitiveLatinSingle = BuildSensitiveLatinSingle();
    private static readonly List<string[]> SensitiveLatinPhrases = BuildSensitiveLatinPhrases();
    private static readonly string[] SensitiveChineseTerms = BuildSensitiveChineseTerms();
    // Split like the names are, into the parts of each syllable.
    private static readonly string[] SensitiveKoreanTerms = [.. new[]
    {
        "이혼", "장례", "사망", "부고", "유언", "상속", "항암", "암투병", "재판", "소송", "교도소", "채무", "파산", "낙태", "교회", "선거", "정치", "폭력", "자살", "음란"
    }.Select(t => t.Normalize(NormalizationForm.FormD))];

    // Words with different meanings in Spanish vs. English (or strongly ambiguous across languages).
    // Only recognized when another token in the folder name disambiguates the language.
    private static readonly HashSet<string> CrossLangAmbiguous = new(StringComparer.Ordinal)
    {
        "red", "ticket", "tickets", "carpet", "carpeta", "exit", "exito", "sin", "once",
        "pie", "dime", "sale", "actual", "pan", "bar", "bill", "bills", "chip", "chips",
        "fin", "son", "hay", "mar", "may", "real", "net", "plan", "plano",
        // Too many meanings by themselves, also inside one language: «Todos», «Applications», «Quotes», «Libraries»…
        "memoria", "mates", "todo", "campana", "agente", "agent", "application", "brand", "statement", "credit", "quote", "sample",
        "show", "utility", "library", "training", "exercise", "branch", "site"
    };

    // They mean something else in German, French, Italian, Polish, Portuguese or Turkish. They only count when nothing in the name is of those languages.
    private static readonly HashSet<string> FalseFriends = new(StringComparer.Ordinal)
    {
        "carta", "cena", "fondo", "piso", "renta", "memoria", "piano", "gift", "brand", "patron", "course", "resume", "statement", "order",
        "oficina", "padres", "ropa", "tesis", "portable", "application", "pension", "camara", "mates", "partida", "art", "data", "ai"
    };
    private static readonly HashSet<string> ForeignStopwords = new(StringComparer.Ordinal)
    {
        "le", "les", "des", "du", "au", "aux", "et", "avec", "pour", "dans",
        "der", "die", "das", "dem", "den", "und", "von", "fur", "mit", "im", "zum", "zur",
        "di", "il", "gli", "della", "dello", "dei", "delle", "degli", "da", "do", "das", "dos", "em", "com", "nao",
        "dla", "od", "na", "ve", "icin", "ile"
    };

    private static readonly HashSet<string> SpanishStopwords = new(StringComparer.Ordinal)
    {
        "de", "del", "la", "las", "el", "los", "un", "una", "unos", "unas",
        "y", "e", "o", "u", "en", "con", "para", "por", "a", "al",
        "mi", "mis", "tu", "tus", "su", "sus", "nuestro", "nuestra", "nuestros", "nuestras",
        "sobre", "entre", "hacia", "desde", "hasta", "sin"
    };

    private static readonly HashSet<string> EnglishStopwords = new(StringComparer.Ordinal)
    {
        "the", "a", "an", "of", "for", "to", "in", "on", "at", "by",
        "with", "from", "and", "or", "my", "our", "your", "his", "her", "its", "their"
    };

    private static readonly Dictionary<string, int> FullMonths = new(StringComparer.Ordinal)
    {
        ["enero"] = 1, ["febrero"] = 2, ["marzo"] = 3, ["abril"] = 4,
        ["mayo"] = 5, ["junio"] = 6, ["julio"] = 7, ["agosto"] = 8,
        ["septiembre"] = 9, ["setiembre"] = 9, ["octubre"] = 10, ["noviembre"] = 11, ["diciembre"] = 12,
        ["january"] = 1, ["february"] = 2, ["march"] = 3, ["april"] = 4,
        ["june"] = 6, ["july"] = 7, ["august"] = 8,
        ["september"] = 9, ["october"] = 10, ["november"] = 11, ["december"] = 12,
    };

    private static readonly Dictionary<string, int> ShortMonths = new(StringComparer.Ordinal)
    {
        ["ene"] = 1, ["jan"] = 1, ["feb"] = 2, ["abr"] = 4, ["apr"] = 4,
        ["jun"] = 6, ["jul"] = 7, ["aug"] = 8,
        ["sep"] = 9, ["sept"] = 9, ["oct"] = 10, ["nov"] = 11, ["dic"] = 12, ["dec"] = 12,
    };

    private static readonly Dictionary<string, int> AmbiguousMonths = new(StringComparer.Ordinal)
    {
        ["mar"] = 3, ["may"] = 5, ["ago"] = 8,
    };

    // People and places have these names too: Julio Pérez, April Smith, Jan Kowalski, Mayo Clinic.
    private static readonly HashSet<string> NameLikeMonths = new(StringComparer.Ordinal)
    {
        "abril", "mayo", "junio", "julio", "march", "april", "june", "august", "jan", "jun"
    };

    private static readonly Dictionary<string, int> ChineseMonths = new(StringComparer.Ordinal)
    {
        ["一月"] = 1, ["二月"] = 2, ["三月"] = 3, ["四月"] = 4, ["五月"] = 5, ["六月"] = 6,
        ["七月"] = 7, ["八月"] = 8, ["九月"] = 9, ["十月"] = 10, ["十一月"] = 11, ["十二月"] = 12,
    };

    internal static NameAnalysis Analyze(string? folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName))
            return new(null, default, 0);

        // The same name can come with its accents apart, as other systems write it.
        folderName = Sound(folderName).Normalize(NormalizationForm.FormC);
        var tokens = Tokenize(folderName);
        if (tokens.Count == 0)
            return new(null, default, 0);

        // Precision & dignity first: sensitive topics always stay clean (NoClue), even if another word or date matches.
        if (IsSensitive(tokens))
            return new(null, default, 0, IsSensitive: true);

        var series = DetectSeries(tokens, folderName);
        var concept = MatchConcept(tokens, folderName);

        double confidence = concept != null
            ? 0.92
            : series.Kind is SeriesKind.Year or SeriesKind.Month ? 0.90
            : series.Kind == SeriesKind.Numbered ? 0.55
            : 0;

        return new(concept, series, confidence);
    }

    internal static FolderConcept? MatchProject(IReadOnlyCollection<string>? projects)
    {
        if (projects == null || projects.Count == 0) return null;
        foreach (var raw in projects)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string key = raw.Trim().ToLowerInvariant();
            string? id = key switch
            {
                "git" => "git",
                "obsidian" => "notes",
                "docker" => "servers",
                "unity" => "games",
                "dotnet" or "node" or "rust" or "python" or "go" or "java" or "php" or "ruby" or "flutter" or "cmake" => "code",
                _ => null
            };
            if (id != null && FindById(id) is { } found) return found;
        }
        return null;
    }

    internal static (FolderConcept? Concept, string Detail) MatchContent(FolderHint? hint)
    {
        if (hint == null) return (null, "");

        if (!string.IsNullOrWhiteSpace(hint.Category))
        {
            string cat = hint.Category.Trim().ToLowerInvariant();
            string? id = cat switch
            {
                "git" => "git",
                "finance" => "finance",
                "docs" => "documents",
                "photos" => "photos",
                "music" => "music",
                "downloads" => "downloads",
                "video" => "video",
                "backup" => "backups",
                "code" => "code",
                _ => null
            };
            if (id != null && FindById(id) is { } found) return (found, cat);
        }

        if (hint.DominantExtensions != null)
        {
            foreach (var rawExt in hint.DominantExtensions)
            {
                if (string.IsNullOrWhiteSpace(rawExt)) continue;
                string ext = rawExt.Trim().TrimStart('.').ToLowerInvariant();
                string? id = ext switch
                {
                    "jpg" or "jpeg" or "png" or "webp" or "heic" or "raw" or "dng" or "cr2" or "nef" or "tif" or "tiff" or "gif" => "photos",
                    "mp4" or "mkv" or "mov" or "avi" or "webm" or "wmv" or "m4v" => "video",
                    "mp3" or "flac" or "wav" or "ogg" or "m4a" or "aac" or "opus" or "midi" or "mid" => "music",
                    "pdf" or "doc" or "docx" or "odt" or "rtf" or "txt" => "documents",
                    "md" or "markdown" => "notes",
                    "xls" or "xlsx" or "ods" or "csv" => "spreadsheets",
                    "ppt" or "pptx" or "odp" or "key" => "presentations",
                    "cs" or "py" or "js" or "ts" or "tsx" or "jsx" or "rs" or "go" or "java" or "cpp" or "c" or "h" or "hpp" or "rb" or "php" or "swift" or "kt" or "html" or "css" or "json" or "yaml" or "yml" or "xml" => "code",
                    "sql" or "sqlite" or "db" or "mdb" => "databases",
                    "psd" or "ai" or "fig" or "sketch" or "xd" or "svg" or "eps" or "indd" or "afdesign" or "afphoto" => "design",
                    "blend" or "obj" or "fbx" or "stl" or "gltf" or "glb" or "3mf" => "3d",
                    "epub" or "mobi" or "azw3" or "cbz" or "cbr" => "books",
                    "zip" or "7z" or "rar" or "tar" or "gz" or "bz2" or "xz" => "archive",
                    "bak" or "iso" or "img" or "vhd" or "vhdx" => "backups",
                    "ttf" or "otf" or "woff" or "woff2" => "fonts",
                    "exe" or "msi" or "msix" or "appx" or "dmg" or "deb" => "software",
                    _ => null
                };
                if (id != null && FindById(id) is { } found) return (found, ext);
            }
        }

        return (null, "");
    }

    internal static FolderConcept? FindById(string id) =>
        ConceptById.TryGetValue(id, out var concept) ? concept : null;

    // Windows allows half characters in a name, and normalizing one of them fails.
    private static string Sound(string text)
    {
        StringBuilder? sound = null;
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) { i++; continue; }
            if (char.IsSurrogate(text[i]) || text[i] >= '\uFFFE') (sound ??= new(text))[i] = ' ';
        }
        return sound?.ToString() ?? text;
    }

    private static string JoinWhole(string text)
    {
        StringBuilder? joined = null;
        for (int start = 0; start < text.Length; start++)
        {
            if (!char.IsAsciiLetter(text[start])) continue;
            int end = start;
            bool inside = false;
            for (; end < text.Length && char.IsAsciiLetter(text[end]); end++)
                inside |= end > start && char.IsAsciiLetterUpper(text[end]) && char.IsAsciiLetterLower(text[end - 1]);
            if (inside && text[start..end].ToLowerInvariant() is var word && Whole.Contains(word))
            {
                joined ??= new(text);
                for (int i = 0; i < word.Length; i++) joined[start + i] = word[i];
            }
            start = end;
        }
        return joined?.ToString() ?? text;
    }

    internal static List<string> Tokenize(string input)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        int prevKind = 0; // 1 = latin, 2 = digit, 3 = cjk

        void Flush()
        {
            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
            prevKind = 0;
        }

        string decomposed = JoinWhole(Sound(input).Normalize(NormalizationForm.FormD));
        bool prevWasLower = false;

        foreach (char ch in decomposed)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;

            if (IsCjk(ch))
            {
                if (prevKind != 3) Flush();
                current.Append(ch);
                prevKind = 3;
                prevWasLower = false;
            }
            else if (ch is >= '0' and <= '9')
            {
                if (prevKind != 2) Flush();
                current.Append(ch);
                prevKind = 2;
                prevWasLower = false;
            }
            else if (char.IsLetter(ch))
            {
                bool isUpper = char.IsUpper(ch);
                if (prevKind != 1 || (isUpper && prevWasLower))
                    Flush();
                // MEZARLIK and mezarlık are the same word, whatever the language of Windows.
                current.Append(ch == 'ı' ? 'i' : char.ToLowerInvariant(ch));
                prevKind = 1;
                prevWasLower = !isUpper;
            }
            else
            {
                Flush();
                prevWasLower = false;
            }
        }
        Flush();
        return tokens;
    }

    private static bool IsCjk(char c) =>
        c is (>= '\u4E00' and <= '\u9FFF') or (>= '\u3400' and <= '\u4DBF');

    private static bool IsKana(char c) => c is >= '\u3041' and <= '\u30FF';
    private static bool IsHangul(char c) => c is >= '\u1100' and <= '\u11FF';

    private static bool IsSensitive(List<string> tokens)
    {
        // Multi-word sensitive phrases (ES / EN)
        foreach (var phrase in SensitiveLatinPhrases)
        {
            if (ContainsPhrase(tokens, phrase))
                return true;
        }

        foreach (string token in tokens)
        {
            if (token.Length == 0 || char.IsDigit(token[0])) continue;

            if (IsCjk(token[0]))
            {
                foreach (string term in SensitiveChineseTerms)
                {
                    if (token.Contains(term, StringComparison.Ordinal))
                        return true;
                }
            }
            else if (IsHangul(token[0]))
            {
                foreach (string term in SensitiveKoreanTerms)
                    if (token.Contains(term, StringComparison.Ordinal)) return true;
            }
            else
            {
                if (SensitiveLatinSingle.Contains(token))
                    return true;
                foreach (string stem in PluralStems(token))
                {
                    if (SensitiveLatinSingle.Contains(stem))
                        return true;
                }
            }
        }

        return false;
    }

    private static bool ContainsPhrase(List<string> tokens, string[] words)
    {
        if (words.Length > tokens.Count) return false;
        for (int i = 0; i <= tokens.Count - words.Length; i++)
        {
            bool all = true;
            for (int j = 0; j < words.Length; j++)
            {
                if (!TokenMatchesWord(tokens[i + j], words[j])) { all = false; break; }
            }
            if (all) return true;
        }
        return false;
    }

    // Later ones are of films and games: Blade Runner 2049, Cyberpunk 2077.
    private const int LastYear = 2045;

    // 1920x1080 is not a year.
    private static bool IsSize(List<string> tokens, int at) =>
        (at + 2 < tokens.Count && tokens[at + 1] == "x" && char.IsAsciiDigit(tokens[at + 2][0]))
        || (at >= 2 && tokens[at - 1] == "x" && char.IsAsciiDigit(tokens[at - 2][0]));

    private static bool IsFirstOfAName(List<string> tokens, int at)
    {
        if (at + 1 >= tokens.Count || (at > 0 && char.IsAsciiDigit(tokens[at - 1][0]))) return false;
        string next = tokens[at + 1];
        return !char.IsAsciiDigit(next[0]) && !IsCjk(next[0]) && !SpanishStopwords.Contains(next) && !EnglishStopwords.Contains(next)
            && !FullMonths.ContainsKey(next) && !ShortMonths.ContainsKey(next) && !AmbiguousMonths.ContainsKey(next);
    }

    private static SeriesMatch DetectSeries(List<string> tokens, string rawName)
    {
        int year = 0;
        int month = 0;
        int numbered = 0;

        if (tokens.Count >= 2 && TryDigits(tokens[0], out int firstNum) && firstNum is >= 1 and <= 99 && tokens[0].Length <= 2)
            numbered = firstNum;

        for (int i = 0; i < tokens.Count; i++)
        {
            string t = tokens[i];
            if (year == 0 && t.Length == 4 && TryDigits(t, out int y) && y is >= 1900 and <= LastYear && !IsSize(tokens, i))
                year = y;

            if (month == 0)
            {
                if (NameLikeMonths.Contains(t) && IsFirstOfAName(tokens, i)) continue;
                if (FullMonths.TryGetValue(t, out int fm))
                    month = fm;
                else if (ShortMonths.TryGetValue(t, out int sm))
                    month = sm;
                else if (ChineseMonths.TryGetValue(t, out int cm))
                    month = cm;
                else if (t == "月" && i > 0 && TryDigits(tokens[i - 1], out int digitMonth) && digitMonth is >= 1 and <= 12)
                    month = digitMonth;
                else if (AmbiguousMonths.TryGetValue(t, out int am))
                {
                    bool hasNumericContext = numbered > 0 || year > 0
                        || (i > 0 && TryDigits(tokens[i - 1], out _))
                        || (i + 1 < tokens.Count && TryDigits(tokens[i + 1], out _));
                    if (hasNumericContext) month = am;
                }
            }
        }

        if (year > 0 && month == 0 && tokens.Count >= 2)
        {
            for (int i = 0; i < tokens.Count - 1; i++)
            {
                if (tokens[i].Length == 4 && TryDigits(tokens[i], out int y) && y == year
                    && tokens[i + 1].Length == 2 && TryDigits(tokens[i + 1], out int m) && m is >= 1 and <= 12
                    && (rawName.Contains(tokens[i] + "-", StringComparison.Ordinal) || rawName.Contains(tokens[i] + "_", StringComparison.Ordinal)))
                {
                    month = m;
                    break;
                }
            }
        }

        if (month == 0)
        {
            for (int i = 0; i < tokens.Count - 1; i++)
            {
                if (TryDigits(tokens[i], out int m) && m is >= 1 and <= 12 && tokens[i + 1].StartsWith('月'))
                {
                    month = m;
                    break;
                }
            }
        }

        if (month > 0) return new(SeriesKind.Month, month, year, month);
        if (year > 0) return new(SeriesKind.Year, year, year, 0);
        if (numbered > 0) return new(SeriesKind.Numbered, numbered, 0, 0);
        return default;
    }

    private static bool TryDigits(string token, out int value)
    {
        value = 0;
        if (token.Length == 0 || token.Length > 4) return false;
        foreach (char c in token)
            if (c is < '0' or > '9') return false;
        return int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static FolderConcept? MatchConcept(List<string> tokens, string rawName)
    {
        // 1. Multi-word expressions & polysemy overrides go BEFORE single words.
        //    A null target explicitly suppresses matching (returns NoClue) so component words do not misfire.
        foreach (var (words, concept) in Expressions)
        {
            if (ContainsPhrase(tokens, words))
                return concept;
        }

        // A Japanese name is one phrase whose head is at the end: 旅行の写真 are photos, not a trip.
        if (rawName.Any(IsKana) && tokens.Any(t => IsCjk(t[0])))
            return tokens.FindLast(t => !char.IsAsciiDigit(t[0]) && t is not ("年" or "月" or "日")) is { } head && IsCjk(head[0])
                ? MatchChineseToken(head).Concept : null;

        // 2. Chinese expressions & head-noun matching (head is at the END of a CJK compound).
        foreach (string token in tokens)
        {
            if (token.Length == 0 || !IsCjk(token[0])) continue;
            var zhResult = MatchChineseToken(token);
            if (zhResult.Handled)
                return zhResult.Concept;
        }

        // 3. Latin single-word matching with cross-language disambiguation and head-noun rule.
        return MatchLatinTokens(tokens, rawName);
    }

    private static (bool Handled, FolderConcept? Concept) MatchChineseToken(string token)
    {
        // Check explicit Chinese expressions first (longest-first).
        foreach (var (term, concept) in ChineseExpressions)
        {
            if (token.Contains(term, StringComparison.Ordinal))
                return (true, concept);
        }

        // Head-noun rule for Chinese: the recognized concept must sit at the END of the CJK phrase
        // (e.g. "王小明的照片" -> photos, "手机备份" -> backups, "照片整理王小明" -> NoClue).
        FolderConcept? bestEnd = null;
        int bestLen = 0;
        foreach (var (term, concept) in ChineseMulti)
        {
            if (term.Length <= bestLen) break;
            if (token.EndsWith(term, StringComparison.Ordinal))
            {
                bestEnd = concept;
                bestLen = term.Length;
            }
        }
        if (bestEnd != null) return (true, bestEnd);

        if (token.Length == 1 && ChineseExact.TryGetValue(token, out var single))
            return (true, single);

        return (true, null);
    }

    // Multi-word head-noun rule (ES/EN):
    // When a folder name has more than one significant word, the head noun must be recognized
    // (first significant word in Spanish, last in English); otherwise we return NoClue.
    // Example: "Fotos boda Ana" -> head is "fotos" (ES first) -> photos;
    // "Marta fotos viejas trabajo" -> head is "marta" (unrecognized in ES first) -> NoClue.
    private static FolderConcept? MatchLatinTokens(List<string> tokens, string rawName)
    {
        var sigTokens = new List<string>(tokens.Count);
        int esSignals = HasSpanishDiacritic(rawName) ? 1 : 0;
        int enSignals = 0;

        foreach (string token in tokens)
        {
            if (token.Length == 0 || IsCjk(token[0]) || char.IsDigit(token[0]))
                continue;

            bool isEsStop = SpanishStopwords.Contains(token);
            bool isEnStop = EnglishStopwords.Contains(token);
            if (isEsStop && !isEnStop) esSignals++;
            else if (isEnStop && !isEsStop) enSignals++;

            if (isEsStop || isEnStop)
                continue;

            sigTokens.Add(token);
        }

        if (sigTokens.Count == 0)
            return null;

        // Collect per-token ES/EN matches and count unambiguous language signals.
        var esMatches = new FolderConcept?[sigTokens.Count];
        var enMatches = new FolderConcept?[sigTokens.Count];
        for (int i = 0; i < sigTokens.Count; i++)
        {
            string t = sigTokens[i];
            bool ambiguous = IsCrossLangAmbiguous(t);
            esMatches[i] = LookupSingle(EsSingleWord, t);
            enMatches[i] = LookupSingle(EnSingleWord, t);

            if (!ambiguous)
            {
                if (esMatches[i] != null && enMatches[i] == null) esSignals++;
                else if (enMatches[i] != null && esMatches[i] == null) enSignals++;
            }
        }

        if (LooksForeign(tokens, rawName))
        {
            for (int i = 0; i < sigTokens.Count; i++)
                if (FalseFriends.Contains(sigTokens[i]) || PluralStems(sigTokens[i]).Any(FalseFriends.Contains)) esMatches[i] = enMatches[i] = null;
        }

        // Enforce cross-language disambiguation: ambiguous words (red, tickets, bill, etc.)
        // are only accepted if another signal in the folder name clarifies their language.
        for (int i = 0; i < sigTokens.Count; i++)
        {
            if (!IsCrossLangAmbiguous(sigTokens[i])) continue;
            if (esMatches[i] != null && esSignals == 0) esMatches[i] = null;
            if (enMatches[i] != null && enSignals == 0) enMatches[i] = null;
            // If the opposite language clearly dominates, drop the cross-language match.
            if (esMatches[i] != null && enSignals > esSignals) esMatches[i] = null;
            if (enMatches[i] != null && esSignals > enSignals) enMatches[i] = null;
        }

        if (sigTokens.Count == 1)
        {
            if (esSignals >= enSignals && esMatches[0] != null) return esMatches[0];
            if (enMatches[0] != null) return enMatches[0];
            return esMatches[0];
        }

        // Multiple significant words: require the head noun (first in Spanish, last in English) to be recognized.
        if (esSignals > enSignals)
            return esMatches[0];

        if (enSignals > esSignals)
            return enMatches[^1];

        // Language tie (e.g. shared cognates with unknown modifiers): when neither ES nor EN has any
        // disambiguating signal, avoid guessing head position for a shared cognate; stay clean (NoClue).
        if (esSignals == 0 && enSignals == 0)
            return null;

        bool firstIsEs = esMatches[0] != null;
        bool lastIsEn = enMatches[^1] != null;
        if (firstIsEs && !lastIsEn) return esMatches[0];
        if (lastIsEn && !firstIsEs) return enMatches[^1];
        if (firstIsEs && lastIsEn && esMatches[0] == enMatches[^1]) return esMatches[0];

        return null;
    }

    private static bool LooksForeign(List<string> tokens, string rawName)
    {
        bool elision = rawName.Contains('\'') || rawName.Contains('’');
        foreach (string token in tokens)
            if (ForeignStopwords.Contains(token) || (elision && token is ("d" or "l" or "j" or "qu"))) return true;
        foreach (char c in rawName)
            if (c > '\u007F' && c is not ('ª' or 'º') && char.IsLetter(c) && !IsSpanishLetter(c)) return true;
        return false;
    }

    private static bool IsCrossLangAmbiguous(string token)
    {
        if (CrossLangAmbiguous.Contains(token)) return true;
        foreach (string stem in PluralStems(token))
            if (CrossLangAmbiguous.Contains(stem)) return true;
        return false;
    }

    private static bool IsSpanishLetter(char c) =>
        c is 'á' or 'é' or 'í' or 'ó' or 'ú' or 'ñ' or 'ü' or 'Á' or 'É' or 'Í' or 'Ó' or 'Ú' or 'Ñ' or 'Ü';

    private static bool HasSpanishDiacritic(string raw) => raw.Any(IsSpanishLetter);

    private static FolderConcept? LookupSingle(Dictionary<string, FolderConcept> map, string token)
    {
        if (map.TryGetValue(token, out var exact)) return exact;
        foreach (string stem in PluralStems(token))
            if (map.TryGetValue(stem, out var stemmed)) return stemmed;
        return null;
    }

    private static bool TokenMatchesWord(string token, string word)
    {
        if (token == word) return true;
        foreach (string stem in PluralStems(token))
            if (stem == word) return true;
        return false;
    }

    private static IEnumerable<string> PluralStems(string token)
    {
        if (token.Length >= 4 && token.EndsWith("ies", StringComparison.Ordinal))
            yield return token[..^3] + "y";
        if (token.Length >= 4 && token.EndsWith("ces", StringComparison.Ordinal))
            yield return token[..^3] + "z";
        if (token.Length >= 4 && token.EndsWith("es", StringComparison.Ordinal))
            yield return token[..^2];
        if (token.Length >= 4 && token.EndsWith('s') && !token.EndsWith("ss", StringComparison.Ordinal))
            yield return token[..^1];
    }

    private static Dictionary<string, FolderConcept> BuildLanguageSingleWordIndex(bool es)
    {
        var map = new Dictionary<string, FolderConcept>(StringComparer.Ordinal);
        foreach (var concept in Concepts)
        {
            foreach (var raw in es ? concept.Es : concept.En)
            {
                var parts = Tokenize(raw);
                if (parts.Count == 1)
                    map.TryAdd(parts[0], concept);
            }
        }
        return map;
    }

    private static List<(string[] Words, FolderConcept? Concept)> BuildExpressionIndex()
    {
        var list = new List<(string[] Words, FolderConcept? Concept)>();

        void Add(string phrase, string? conceptId)
        {
            var parts = Tokenize(phrase);
            if (parts.Count >= 2)
                list.Add((parts.ToArray(), conceptId != null ? FindById(conceptId) : null));
        }

        // --- Spanish expressions & polysemies (55+) ---
        Add("partida de nacimiento", "documents");
        Add("partidas de nacimiento", "documents");
        Add("fondo de pantalla", "photos");
        Add("fondos de pantalla", "photos");
        Add("fondo de escritorio", "photos");
        Add("fondos de escritorio", "photos");
        Add("fondo de armario", "wardrobe");
        Add("fondo de inversion", "savings");
        Add("fondos de inversion", "savings");
        Add("fondo marino", null);
        Add("fondo negro", null);
        Add("fondo blanco", null);
        Add("camara de comercio", null);
        Add("camara frigorifica", null);
        Add("camara de diputados", null);
        Add("camara de senadores", null);
        Add("camara de aire", null);
        Add("camara lenta", "video");
        Add("camara de seguridad", "security");
        Add("gato hidraulico", "tools");
        Add("gato mecanico", "tools");
        Add("gato montes", null);
        Add("gato encerrado", null);
        Add("cartas magic", "games");
        Add("cartas pokemon", "games");
        Add("cartas de poker", "games");
        Add("cartas tarot", null);
        Add("carta de vinos", "recipes");
        Add("carta de restaurante", "recipes");
        Add("carta de presentacion", "resume");
        Add("carta de recomendacion", "resume");
        Add("carta nautica", "travel");
        Add("fuentes de energia", null);
        Add("fuente de energia", null);
        Add("fuente de alimentacion", "hardware");
        Add("fuente de poder", "hardware");
        Add("fuente de agua", null);
        Add("fuente de chocolate", null);
        Add("fuente de luz", null);
        Add("codigo fuente", "code");
        Add("cuenta atras", null);
        Add("cuenta kilometros", null);
        Add("cuenta gotas", null);
        Add("cuenta bancaria", "bank");
        Add("cuenta corriente", "bank");
        Add("cuenta de ahorro", "savings");
        Add("rendicion de cuentas", "reports");
        Add("banco de pruebas", null);
        Add("banco de sangre", null);
        Add("banco de alimentos", null);
        Add("banco de madera", null);
        Add("banco de niebla", null);
        Add("banco de peces", null);
        Add("banco de datos", "databases");
        Add("banco de imagenes", "photos");
        Add("banco de trabajo", "tools");
        Add("partida presupuestaria", "budget");
        Add("partida de ajedrez", "games");
        Add("punto de partida", null);
        Add("planta baja", null);
        Add("planta alta", null);
        Add("planta industrial", null);
        Add("planta nuclear", null);
        Add("planta potabilizadora", null);
        Add("planta electrica", null);
        Add("planta del pie", null);
        Add("estacion de tren", "travel");
        Add("estacion de metro", "travel");
        Add("estacion de autobuses", "travel");
        Add("estacion de esqui", "travel");
        Add("estacion de servicio", "car");
        Add("estacion espacial", "science");
        Add("estacion meteorologica", "weather");
        Add("estacion de trabajo", "hardware");
        Add("juego de sabanas", "home");
        Add("juego de toallas", "home");
        Add("juego de llaves", "home");
        Add("juego de te", null);
        Add("juego de cafe", null);
        Add("juego de herramientas", "tools");
        Add("juego de tronos", "movies");
        Add("juegos olimpicos", "fitness");
        Add("juegos de mesa", "games");
        Add("mesa de comedor", "home");
        Add("mesa de noche", "home");
        Add("mesa redonda", "meetings");
        Add("mesa de mezclas", "music");
        Add("disco duro", "hardware");
        Add("disco externo", "hardware");
        Add("letras de canciones", "music");
        Add("bolsa de viaje", "travel");
        Add("bolsa de trabajo", "work");
        Add("bolsa de empleo", "work");
        Add("estrella galicia", null);
        Add("estrella de mar", null);
        Add("tiempo libre", null);
        Add("tiempo de espera", null);
        Add("control de tiempo", null);
        Add("red bull", null);
        Add("redes sociales", "marketing");
        Add("red social", "marketing");
        Add("carnet de conducir", "car");
        Add("formula 1", null);
        Add("formula uno", null);
        Add("nota fiscal", "invoices");
        Add("carpeta nueva", null);
        Add("sin clasificar", null);
        Add("borrador general", null);

        // --- English expressions & polysemies (55+) ---
        Add("traffic tickets", null);
        Add("traffic ticket", null);
        Add("parking tickets", null);
        Add("concert tickets", null);
        Add("movie tickets", null);
        Add("flight tickets", "travel");
        Add("plane tickets", "travel");
        Add("train tickets", "travel");
        Add("support tickets", "work");
        Add("game of thrones", "movies");
        Add("spring cleaning", "home");
        Add("spring boot", "code");
        Add("spring framework", "code");
        Add("spring roll", "recipes");
        Add("spring rolls", "recipes");
        Add("hot spring", "travel");
        Add("hot springs", "travel");
        Add("spring break", "travel");
        Add("coil spring", null);
        Add("box spring", null);
        Add("water spring", null);
        Add("fall foliage", null);
        Add("free fall", null);
        Add("fall out boy", null);
        Add("fall protection", null);
        Add("fall prevention", null);
        Add("third party", null);
        Add("search party", null);
        Add("landing party", null);
        Add("working party", "work");
        Add("wedding party", "family");
        Add("dinner party", "celebrations");
        Add("birthday party", "celebrations");
        Add("match point", null);
        Add("match box", null);
        Add("football match", "fitness");
        Add("tennis match", "fitness");
        Add("chess match", "games");
        Add("mix and match", null);
        Add("river bank", null);
        Add("blood bank", null);
        Add("food bank", null);
        Add("seed bank", "garden");
        Add("power bank", "hardware");
        Add("memory bank", "hardware");
        Add("data bank", "databases");
        Add("piggy bank", "savings");
        Add("bank account", "bank");
        Add("bank statement", "bank");
        Add("bar soap", null);
        Add("energy bar", null);
        Add("protein bar", null);
        Add("bar chart", "reports");
        Add("bar graph", "reports");
        Add("bar exam", "study");
        Add("salad bar", "recipes");
        Add("coffee bar", "recipes");
        Add("iron bar", null);
        Add("crow bar", "tools");
        Add("power plant", null);
        Add("nuclear plant", null);
        Add("assembly plant", null);
        Add("manufacturing plant", null);
        Add("chemical plant", null);
        Add("water plant", null);
        Add("treatment plant", null);
        Add("nail file", null);
        Add("metal file", "tools");
        Add("single file", null);
        Add("rank and file", null);
        Add("world record", null);
        Add("track record", null);
        Add("vinyl record", "music");
        Add("record player", "music");
        Add("record label", "music");
        Add("medical record", "health");
        Add("dental record", "health");
        Add("off the record", null);
        Add("stone tablet", null);
        Add("clay tablet", null);
        Add("drawing tablet", "art");
        Add("graphics tablet", "art");
        Add("tablet pc", "hardware");
        Add("red carpet", null);
        Add("red velvet", null);
        Add("red cross", null);
        Add("red hat", null);
        Add("bill gates", null);
        Add("cold medicine", "health");
        Add("cold brew", "recipes");
        Add("cold storage", "archive");
        Add("steam deck", "games");
        Add("cheat sheet", "notes");
        Add("bed sheets", "home");
        Add("bed sheet", "home");
        Add("sheet music", "music");
        Add("return policy", "contracts");
        Add("privacy policy", "contracts");
        Add("tax return", "taxes");
        Add("tax returns", "taxes");
        Add("formula one", null);
        Add("deep learning", "ai");
        Add("data warehouse", "databases");
        Add("web site", "web");
        Add("tv show", "movies");
        Add("photo library", "photos");
        Add("music library", "music");
        Add("new folder", null);
        Add("old friends", null);

        // Multi-word concept entries from BuildConcepts()
        foreach (var concept in Concepts)
        {
            foreach (var raw in concept.Es.Concat(concept.En))
            {
                var parts = Tokenize(raw);
                if (parts.Count >= 2)
                    list.Add((parts.ToArray(), concept));
            }
        }

        list.Sort((a, b) => b.Words.Length.CompareTo(a.Words.Length));
        return list;
    }

    private static List<(string Term, FolderConcept? Concept)> BuildChineseExpressionIndex()
    {
        var list = new List<(string Term, FolderConcept? Concept)>();
        void Add(string term, string? conceptId) =>
            list.Add((term, conceptId != null ? FindById(conceptId) : null));

        // 45+ Chinese expressions & polysemy overrides
        Add("电脑壁纸", "photos");
        Add("手机壁纸", "photos");
        Add("桌面壁纸", "photos");
        Add("动态壁纸", "photos");
        Add("康复训练", "health");
        Add("手术康复", "health");
        Add("产后康复", "health");
        Add("运动康复", "health");
        Add("心理康复", "health");
        Add("康复记录", "health");
        Add("食品安全", null);
        Add("交通安全", null);
        Add("消防安全", null);
        Add("生产安全", null);
        Add("国家安全", null);
        Add("安全教育", null);
        Add("安全演练", null);
        Add("社交网络", null);
        Add("神经网络", "ai");
        Add("关系网络", null);
        Add("心理测试", null);
        Add("核酸测试", null);
        Add("性格测试", null);
        Add("体能测试", "fitness");
        Add("建筑材料", null);
        Add("装修材料", "home");
        Add("原材料", null);
        Add("复合材料", null);
        Add("减肥计划", "fitness");
        Add("健身计划", "fitness");
        Add("旅行计划", "travel");
        Add("学习计划", "study");
        Add("治疗方案", "health");
        Add("康复方案", "health");
        Add("装修方案", "home");
        Add("市场研究", "work");
        Add("用户研究", "design");
        Add("银行卡", "bank");
        Add("信用卡", "bank");
        Add("游戏手柄", "games");
        Add("宠物医院", "pets");
        Add("新建文件夹", null);
        Add("文件夹", null);
        Add("电脑桌面", null);
        Add("书桌", null);
        Add("咖啡豆", null);
        Add("茶具", null);
        Add("老朋友", null);
        Add("男朋友", null);
        Add("女朋友", null);
        Add("其他事项", null);
        Add("学习资料", "study");
        Add("保险单", "insurance");
        Add("历史记录", null);
        Add("浏览器历史", null);
        Add("中国历史", null);
        Add("世界历史", null);
        Add("家庭影院", "movies");
        Add("充电宝", "hardware");
        Add("花园洋房", null);
        Add("车库", null);

        return [.. list.OrderByDescending(x => x.Term.Length)];
    }

    private static List<(string Term, FolderConcept Concept)> BuildChineseMultiIndex()
    {
        var list = new List<(string Term, FolderConcept Concept)>();
        foreach (var concept in Concepts)
        {
            foreach (var raw in concept.Zh)
            {
                string t = raw.Trim();
                if (t.Length >= 2) list.Add((t, concept));
            }
        }
        return [.. list.OrderByDescending(x => x.Term.Length)];
    }

    private static Dictionary<string, FolderConcept> BuildChineseExactIndex()
    {
        var map = new Dictionary<string, FolderConcept>(StringComparer.Ordinal);
        foreach (var concept in Concepts)
        {
            foreach (var raw in concept.Zh)
            {
                string t = raw.Trim();
                if (t.Length == 1) map.TryAdd(t, concept);
            }
        }
        return map;
    }

    // The same matters in the other languages of the app. It only leaves folders without a drawing.
    private const string SensitiveElsewhere = """
        mort deuil décès enterrement obsèques veuve veuf succession procès viol dette avortement église élection politique tumeur drogue sexe érotique cimetière
        tod todesfall sterbefall trauer beerdigung bestattung friedhof testament erbschaft nachlass scheidung sorgerecht krebs gericht gefängnis schulden insolvenz
        abtreibung fehlgeburt kirche wahlen politik gewalt missbrauch sucht selbstmord suizid erotik
        morte lutto funerale cimitero eredità divorzio separazione tribunale carcere debiti chiesa elezioni violenza sesso tumore
        óbito falecimento enterro velório herança divórcio prisão dívida igreja eleição eleições estupro câncer
        śmierć pogrzeb żałoba cmentarz spadek rozwód rak nowotwór sądowe sądowa więzienie długi kościół wybory polityka przemoc aborcja poronienie samobójstwo seks
        ölüm vefat cenaze mezarlık miras boşanma kanser mahkeme dava hapis cezaevi borç icra kürtaj cami kilise seçim siyaset şiddet taciz intihar
        смерть похороны кладбище завещание наследство развод рак онкология опухоль суд тюрьма долг долги банкротство аборт церковь выборы политика насилие самоубийство эротика порно секс
        """;

    private static HashSet<string> BuildSensitiveLatinSingle() => new(SensitiveElsewhere.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).SelectMany(Tokenize), StringComparer.Ordinal)
    {
        // --- SPANISH ---
        // Duelo / muerte
        "duelo", "luto", "muerte", "muerto", "muerta", "fallecimiento", "fallecido", "fallecida",
        "defuncion", "difunto", "difunta", "funeral", "entierro", "sepelio", "velatorio",
        "tanatorio", "cementerio", "tumba", "nicho", "cremacion", "incineracion", "ceniza",
        "esquela", "obituario", "testamento", "herencia", "sucesion", "autopsia", "cadaver",
        "suicidio", "suicida", "eutanasia", "homicidio", "asesinato", "morgue", "ataud",
        "feretro", "panteon", "viudo", "viuda", "huerfano", "huerfana", "pesame", "condolencia",
        // Enfermedad grave
        "cancer", "cancerigeno", "oncologia", "oncologico", "oncologica", "tumor", "quimioterapia",
        "quimio", "radioterapia", "metastasis", "leucemia", "linfoma", "melanoma", "sarcoma",
        "biopsia", "incurable", "sida", "vih", "alzheimer", "parkinson", "esclerosis", "epilepsia",
        "infarto", "ictus", "dialisis", "trasplante", "uci", "esquizofrenia", "bipolar",
        "depresion", "anorexia", "bulimia", "autolesion", "discapacidad", "minusvalia",
        "invalidez", "demencia", "paralisis", "paliativo", "mastectomia", "amputacion",
        // Divorcio / ruptura
        "divorcio", "divorciado", "divorciada", "separacion", "ruptura", "custodia", "manutencion",
        "exmarido", "exmujer", "expareja", "exnovio", "exnovia", "infidelidad", "adulterio", "nulidad",
        // Violencia
        "violencia", "maltrato", "maltratador", "agresion", "agresor", "abuso", "acoso", "acosador",
        "violacion", "asalto", "atraco", "robo", "secuestro", "extorsion", "amenaza", "paliza",
        "golpiza", "tortura", "terrorismo", "atentado", "tiroteo", "guerra", "genocidio", "masacre",
        "bullying", "ciberacoso",
        // Juzgados / cárcel
        "juzgado", "tribunal", "juicio", "demanda", "querella", "denuncia", "litigio", "pleito",
        "sentencia", "condena", "apelacion", "citacion", "requerimiento", "fiscalia", "imputado",
        "procesado", "acusado", "delito", "crimen", "penal", "carcel", "prision", "penitenciaria",
        "preso", "recluso", "calabozo", "detencion", "arresto", "fianza", "antecedente", "multa",
        "sancion", "despido", "indemnizacion", "burofax",
        // Adicciones
        "adiccion", "adicto", "adicta", "alcoholismo", "alcoholico", "alcoholica", "drogadiccion",
        "droga", "cocaina", "heroina", "ludopatia", "desintoxicacion", "rehab", "abstinencia",
        "sobriedad", "recaida", "sobredosis", "narcotico",
        // Aborto / pérdida bebé
        "aborto", "legrado",
        // Religión
        "religion", "religioso", "religiosa", "iglesia", "parroquia", "misa", "catequesis",
        "comunion", "bautizo", "bautismo", "biblia", "evangelio", "sermon", "homilia", "oracion",
        "rezo", "rosario", "cuaresma", "procesion", "cofradia", "hermandad", "mezquita", "coran",
        "ramadan", "sinagoga", "tora", "templo", "budismo", "budista", "hinduismo", "cristianismo",
        "catolico", "catolica", "protestante", "evangelico", "islam", "musulman", "judaismo",
        "judio", "pastor", "sacerdote", "monja", "obispo", "dios", "jesus", "cristo", "virgen",
        "culto", "secta", "liturgia", "salmo", "diocesis",
        // Política
        "politica", "politico", "eleccion", "votacion", "voto", "militancia", "militante",
        "sindicato", "huelga", "manifestacion", "protesta", "parlamento", "senado", "diputado",
        "concejal", "alcalde", "ministro", "gobierno", "referendum", "comicio", "urna", "mitin",
        "ideologia", "fascismo", "comunismo", "socialismo", "nacionalismo", "anarquismo", "electoral",
        // Deudas / embargos
        "deuda", "endeudamiento", "morosidad", "moroso", "impago", "embargo", "desahucio",
        "quiebra", "bancarrota", "insolvencia", "insolvente", "acreedor", "recobro", "cobrador",
        "asnef",
        // Contenido íntimo
        "intimo", "intima", "erotico", "erotica", "porno", "pornografia", "pornografico",
        "sexual", "sexo", "desnudo", "desnuda", "adulto", "nsfw", "xxx", "onlyfans", "fetiche",
        "lenceria", "boudoir", "nude",

        // --- ENGLISH ---
        // Bereavement / death
        "grief", "bereavement", "mourning", "death", "dead", "deceased", "dying", "burial",
        "cremation", "ash", "cemetery", "grave", "graveyard", "tomb", "obituary", "memorial",
        "eulogy", "mortuary", "coffin", "casket", "coroner", "probate", "suicide", "suicidal",
        "hospice", "palliative", "widow", "widower", "orphan", "condolence", "stillborn", "stillbirth",
        // Serious illness
        "oncology", "tumour", "chemo", "chemotherapy", "radiotherapy", "leukemia", "leukaemia",
        "lymphoma", "biopsy", "hiv", "aids", "alzheimers", "parkinsons", "sclerosis", "epilepsy",
        "stroke", "dialysis", "transplant", "icu", "schizophrenia", "depression", "selfharm",
        "dementia", "paralysis", "mastectomy", "amputation", "terminally",
        // Divorce / breakup
        "divorce", "divorced", "breakup", "custody", "alimony", "infidelity", "adultery",
        "estranged", "exwife", "exhusband",
        // Violence
        "violence", "violent", "abuse", "abusive", "assault", "harassment", "stalking", "stalker",
        "rape", "robbery", "mugging", "kidnapping", "extortion", "blackmail", "threat",
        "cyberbullying", "torture", "terrorism", "terrorist", "shooting", "murder", "homicide",
        "manslaughter", "genocide", "massacre",
        // Courts / jail
        "court", "courthouse", "lawsuit", "litigation", "trial", "verdict", "sentence", "sentencing",
        "indictment", "summons", "subpoena", "deposition", "affidavit", "prosecution", "prosecutor",
        "defendant", "plaintiff", "felony", "misdemeanor", "crime", "criminal", "arrest", "arrested",
        "detention", "bail", "parole", "probation", "prison", "jail", "inmate", "convict",
        "penitentiary", "incarceration", "warrant", "eviction", "foreclosure", "bankruptcy",
        "garnishment", "restraining", "disciplinary", "layoff", "settlement",
        // Addictions
        "addiction", "addict", "addicted", "alcoholism", "alcoholic", "detox", "sobriety", "sober",
        "relapse", "overdose", "narcotic", "cocaine", "heroin", "opioid", "meth", "gambling",
        "withdrawal",
        // Abortion / baby loss
        "abortion", "miscarriage", "ectopic", "sids",
        // Religion
        "religious", "church", "parish", "bible", "biblical", "gospel", "prayer", "worship",
        "ministry", "priest", "chapel", "cathedral", "baptism", "communion", "rosary", "liturgy",
        "psalm", "scripture", "theology", "mosque", "quran", "koran", "synagogue", "torah",
        "talmud", "buddhism", "buddhist", "hinduism", "hindu", "christianity", "christian",
        "catholic", "protestant", "evangelical", "islamic", "muslim", "judaism", "jewish",
        "sikh", "temple", "shrine", "cult", "diocese", "congregation",
        // Politics
        "politic", "political", "politician", "election", "voting", "ballot", "parliament",
        "senate", "congress", "senator", "congressman", "governor", "mayor", "lobbying",
        "activism", "protest", "partisan", "democrat", "republican", "conservative", "liberal",
        "socialist", "communist", "fascist", "ideology", "geopolitic",
        // Debt / foreclosure
        "debt", "indebted", "delinquent", "arrear", "repossession", "repossessed", "insolvency",
        "insolvent", "creditor", "collection", "bailiff", "lien", "overdue",
        // Intimate / adult
        "intimate", "erotic", "erotica", "porn", "pornography", "naked", "nudity", "sexy",
        "sex", "fetish", "bdsm", "kink", "lingerie", "hentai", "lewd", "explicit", "uncensored",
        "escort",
    };

    private static List<string[]> BuildSensitiveLatinPhrases()
    {
        string[] raw =
        [
            "pension alimenticia", "partido politico", "violencia de genero", "violencia domestica",
            "orden de alejamiento", "cuidados paliativos", "enfermedad terminal", "fase terminal",
            "perdida gestacional", "perdida del bebe", "muerte fetal", "muerte perinatal",
            "interrupcion del embarazo", "ejecucion hipotecaria", "concurso de acreedores",
            "regimen de visitas", "convenio regulador", "semana santa", "campana electoral",
            "certificado de defuncion", "acta de defuncion", "alcoholicos anonimos",
            "baby loss", "infant loss", "child loss", "pregnancy loss", "fetal loss",
            "political party", "election campaign", "child support", "spousal support",
            "legal separation", "restraining order", "domestic violence", "sexual assault",
            "child abuse", "hate crime", "terminal illness", "heart attack", "mental illness",
            "eating disorder", "life support", "palliative care", "debt collection",
            "credit repair", "payday loan", "last will", "living will", "death certificate",
            "sunday school", "bible study", "holy week", "alcoholics anonymous", "sex tape",
            "ex wife", "ex husband", "ex partner",
        ];
        var list = new List<string[]>(raw.Length);
        foreach (var phrase in raw)
        {
            var parts = Tokenize(phrase);
            if (parts.Count >= 2) list.Add(parts.ToArray());
        }
        return list;
    }

    private static string[] BuildSensitiveChineseTerms() =>
    [
        // Duelo / muerte
        "丧事", "葬礼", "追悼", "悼念", "哀悼", "治丧", "遗嘱", "遗产", "逝世", "去世",
        "死亡", "身故", "亡故", "祭奠", "祭扫", "扫墓", "墓地", "公墓", "骨灰", "火化",
        "殡仪", "灵堂", "讣告", "尸检", "自杀", "安乐死", "临终", "丧偶", "守孝", "守灵", "白事",
        // Enfermedad grave
        "癌症", "肿瘤", "化疗", "放疗", "绝症", "白血病", "淋巴瘤", "活检", "艾滋",
        "抑郁症", "精神病", "精神分裂", "阿尔茨海默", "痴呆", "帕金森", "渐冻症", "尿毒症",
        "透析", "重症", "抢救", "病危", "脑梗", "心梗", "中风", "瘫痪", "残疾", "截肢",
        "姑息治疗", "安宁疗护",
        // Divorcio / ruptura
        "离婚", "分居", "分手", "抚养权", "赡养费", "抚养费", "出轨", "外遇", "财产分割",
        "前夫", "前妻",
        // Violencia
        "暴力", "家暴", "虐待", "施暴", "殴打", "袭击", "骚扰", "强奸", "性侵", "猥亵",
        "霸凌", "恐吓", "威胁", "勒索", "绑架", "抢劫", "谋杀", "凶杀", "凶案", "枪击",
        "恐怖袭击", "战争", "屠杀", "受害者",
        // Juzgados / cárcel
        "法院", "法庭", "开庭", "起诉", "诉讼", "官司", "判决", "裁定", "传票", "原告",
        "被告", "律师函", "仲裁", "刑事", "犯罪", "罪犯", "嫌疑人", "拘留", "逮捕", "审讯",
        "取保候审", "保释", "缓刑", "假释", "监狱", "看守所", "服刑", "坐牢", "探监", "案底",
        "违章", "罚款", "处分", "辞退", "解雇", "开除",
        // Adicciones
        "成瘾", "戒毒", "戒酒", "戒赌", "酗酒", "吸毒", "毒品", "毒瘾", "酒瘾", "赌瘾",
        "赌博", "戒断", "复吸", "戒瘾",
        // Aborto / pérdida bebé
        "流产", "堕胎", "引产", "打胎", "胎停", "死胎", "夭折", "失独", "宫外孕", "清宫",
        // Religión
        "宗教", "教会", "教堂", "礼拜", "主日", "祷告", "祈祷", "圣经", "福音", "牧师",
        "神父", "修女", "弥撒", "洗礼", "受洗", "基督", "天主教", "佛教", "佛经", "念佛",
        "禅修", "寺庙", "寺院", "和尚", "道教", "道观", "伊斯兰", "清真寺", "古兰经",
        "经文", "传教", "教徒", "信徒", "朝圣",
        // Política
        "政治", "政党", "党委", "党建", "党务", "党课", "党费", "支部", "选举", "投票",
        "竞选", "议会", "国会", "政协", "示威", "游行", "抗议", "罢工", "意识形态",
        "党史", "政见", "反腐", "信访", "上访",
        // Deudas / embargos
        "债务", "欠款", "欠债", "负债", "借债", "催收", "催债", "讨债", "逾期", "违约",
        "查封", "冻结", "扣押", "强执", "强制执行", "失信", "老赖", "破产", "清算",
        "资不抵债", "法拍", "高利贷", "网贷",
        // Contenido íntimo
        "色情", "黄片", "成人", "私密照", "私房照", "裸照", "裸体", "情色", "性爱",
        "约炮", "里番", "福利姬", "涩图", "黄图", "禁片", "三级片", "私密视频",
        // The ones that are written otherwise in Traditional Chinese or in Japanese
        "喪事", "葬禮", "葬儀", "葬式", "治喪", "遺囑", "遺言", "遺產", "遺産", "掃墓", "墓參", "墓参", "殯儀", "靈堂", "訃告", "訃報", "屍檢", "自殺", "安樂死", "臨終", "喪偶",
        "腫瘤", "腫瘍", "化療", "放療", "絕症", "淋巴癌", "抑鬱症", "憂鬱症", "精神分裂", "癡呆", "重症", "搶救", "癱瘓", "殘疾",
        "離婚", "分居", "撫養權", "親權", "贍養費", "撫養費", "出軌", "外遇", "不倫", "家暴", "虐待", "襲擊", "騷擾", "強姦", "性侵", "霸凌", "恐嚇", "威脅", "綁架", "搶劫", "謀殺", "戰爭",
        "法庭", "開庭", "裁判", "起訴", "訴訟", "判決", "傳票", "律師函", "罪犯", "審訊", "監獄", "刑務所", "罰款", "解僱",
        "成癮", "戒菸", "吸毒", "賭博", "流產", "流産", "墮胎", "中絶", "死産", "教會", "禮拜", "禱告", "聖經", "聖書", "天主教", "寺廟",
        "政黨", "選舉", "選挙", "競選", "議會", "國會", "遊行", "抗議", "罷工", "債務", "欠債", "負債", "借金", "催討", "違約", "凍結", "破產", "破産",
        "裸體", "私密照", "性愛", "黃片",
    ];

    // Curated everyday folder concepts grouped into 8 semantic families (Work, Money, Creative, Home, Knowledge, Travel, Health, Tech).
    // Each concept carries its family, member index for subtle within-family nuance, optional Catalog physical model for "Objetos", and verified sticker symbols.
    private static List<FolderConcept> BuildConcepts() =>
    [
        // === 1. WORK (Trabajo, proyectos, clientes, oficina) ===
        new("work", ConceptFamily.Work, 0, Shape.Briefcase, ["brief", "tabler-briefcase", "tabler-building"],
            ["trabajo", "laboral", "oficina", "empleo", "empresa", "curro", "despacho"],
            ["work", "office", "job", "career", "business", "company", "workplace", "corp"],
            ["工作", "办公", "办公室", "公司", "职场", "业务", "上班"]),
        new("projects", ConceptFamily.Work, 1, Shape.Satchel, ["tabler-rocket", "brief", "tabler-target"],
            ["proyecto", "proyectos", "iniciativa", "lanzamiento", "encargo"],
            ["project", "projects", "initiative", "venture", "launch", "deliverable"],
            ["项目", "工程", "立项"]),
        new("clients", ConceptFamily.Work, 2, Shape.Clipboard, ["tabler-users", "tabler-briefcase", "tabler-building-store"],
            ["cliente", "clientes", "cuenta", "cuentas", "proveedor", "proveedores", "socio"],
            ["client", "clients", "customer", "customers", "vendor", "partner", "crm"],
            ["客户", "顾客", "甲方", "合作伙伴", "供应商"]),
        new("meetings", ConceptFamily.Work, 3, Shape.Calendar, ["tabler-calendar-event", "tabler-users", "tabler-message"],
            ["reunion", "reuniones", "acta", "actas", "junta", "entrevista", "cita"],
            ["meeting", "meetings", "minutes", "standup", "interview", "agenda"],
            ["会议", "例会", "纪要", "面试", "议程", "日程"]),
        new("resume", ConceptFamily.Work, 4, Shape.Diploma, ["tabler-id", "tabler-award", "tabler-file-text"],
            ["curriculum", "cv", "hoja de vida", "perfil", "candidatura"],
            ["resume", "cv", "curriculum", "application", "cover letter"],
            ["简历", "个人简历", "履历", "求职", "应聘", "个人简介"]),
        new("contracts", ConceptFamily.Work, 5, Shape.Folio, ["tabler-signature", "tabler-file-text", "docs"],
            ["contrato", "contratos", "acuerdo", "convenio", "legal", "juridico", "escritura", "notaria"],
            ["contract", "contracts", "agreement", "legal", "nda", "license", "policy", "terms"],
            ["合同", "协议", "法务", "法律", "公证", "条款"]),
        new("tasks", ConceptFamily.Work, 1, Shape.Clipboard, ["todo", "tabler-clipboard", "tabler-check"],
            ["tarea", "tareas", "pendiente", "pendientes", "checklist", "seguimiento"],
            ["task", "tasks", "todo", "todos", "checklist", "backlog", "sprint", "kanban"],
            ["任务", "待办", "清单", "事项", "进度", "计划表"]),
        new("presentations", ConceptFamily.Work, 2, null, ["tabler-podium", "tabler-chart-bar", "tabler-layout"],
            ["presentacion", "presentaciones", "diapositiva", "diapositivas", "charla", "ponencia", "pitch"],
            ["presentation", "presentations", "slide", "slides", "keynote"],
            ["演示", "幻灯片", "汇报", "演讲", "路演", "课件"]),
        new("reports", ConceptFamily.Work, 3, Shape.Clip, ["tabler-chart-bar", "tabler-chart-pie", "tabler-chart-area"],
            ["informe", "informes", "reporte", "memoria", "estadistica", "analisis", "metrica", "resumen"],
            ["report", "reports", "analytics", "metrics", "summary", "review", "audit", "dashboard"],
            ["报告", "报表", "统计", "分析", "总结", "周报", "月报", "年报"]),
        new("spreadsheets", ConceptFamily.Work, 4, Shape.Ledger, ["tabler-chart-area", "tabler-list", "tabler-calculator"],
            ["hoja de calculo", "excel", "tabla", "tablas", "calculo", "inventario", "registro"],
            ["spreadsheet", "spreadsheets", "excel", "inventory", "tracker"],
            ["表格", "电子表格", "台账", "清单表", "明细"]),
        new("mail", ConceptFamily.Work, 5, Shape.Airmail, ["mail", "tabler-mail", "tabler-inbox"],
            ["correo", "correos", "email", "bandeja", "correspondencia", "carta", "cartas"],
            ["mail", "email", "emails", "inbox", "correspondence", "newsletter", "letters"],
            ["邮件", "邮箱", "信件", "收件箱", "通信"]),
        new("marketing", ConceptFamily.Work, 0, null, ["tabler-target", "tabler-rss", "tabler-share"],
            ["marketing", "publicidad", "campana", "marca", "branding", "redes", "prensa", "seo"],
            ["marketing", "branding", "brand", "campaign", "ads", "social", "press", "media kit"],
            ["营销", "推广", "品牌", "广告", "宣传", "运营", "社媒"]),
        new("calendar", ConceptFamily.Work, 3, Shape.Calendar, ["tabler-calendar", "tabler-calendar-event", "tabler-clock"],
            ["calendario", "horario", "cronograma", "plazo", "plazos", "fechas"],
            ["calendar", "schedule", "timeline", "roadmap", "deadlines", "dates"],
            ["日历", "时间表", "排期", "截止日期"]),

        // === 2. MONEY (Finanzas, facturas, nóminas, impuestos, banco) ===
        new("finance", ConceptFamily.Money, 0, Shape.Ledger, ["coins", "tabler-coin", "budget"],
            ["finanza", "finanzas", "dinero", "economia", "contabilidad", "patrimonio", "tesoreria"],
            ["finance", "finances", "money", "accounting", "financial", "wealth", "treasury"],
            ["财务", "理财", "金融", "账目", "资金", "经济", "会计"]),
        new("invoices", ConceptFamily.Money, 1, Shape.InvoiceFolder, ["receipt", "billing", "tabler-receipt"],
            ["factura", "facturas", "facturacion", "recibo", "recibos", "ticket", "tickets", "albaran", "gasto", "gastos"],
            ["invoice", "invoices", "billing", "receipt", "receipts", "bill", "bills", "expense", "expenses"],
            ["发票", "账单", "收据", "报销", "凭证", "费用", "开销"]),
        new("payroll", ConceptFamily.Money, 2, Shape.MoneyEnvelope, ["tabler-cash", "wallet", "coins"],
            ["nomina", "nominas", "sueldo", "salario", "pago", "pagos", "ingreso", "ingresos"],
            ["payroll", "payslip", "payslips", "salary", "wages", "income", "paycheck", "compensation"],
            ["工资", "薪资", "工资条", "薪酬", "收入", "发薪"]),
        new("taxes", ConceptFamily.Money, 3, Shape.Certificate, ["taxes", "tabler-certificate", "receipt"],
            ["impuesto", "impuestos", "hacienda", "renta", "declaracion", "iva", "irpf", "tributo", "fiscal"],
            ["tax", "taxes", "irs", "vat", "fiscal", "deduction"],
            ["税务", "税收", "个税", "报税", "纳税", "税单"]),
        new("bank", ConceptFamily.Money, 4, Shape.SafeBox, ["bank", "tabler-building-bank", "tabler-credit-card"],
            ["banco", "bancos", "bancario", "extracto", "hipoteca", "prestamo", "tarjeta", "transferencia"],
            ["bank", "banking", "statement", "statements", "mortgage", "loan", "credit", "credit card"],
            ["银行", "流水", "账单明细", "贷款", "房贷", "信用卡", "转账"]),
        new("budget", ConceptFamily.Money, 5, Shape.CashRegister, ["budget", "tabler-chart-pie", "calc"],
            ["presupuesto", "presupuestos", "cotizacion", "estimacion", "plan financiero"],
            ["budget", "budgets", "quote", "quotes", "estimate", "forecast"],
            ["预算", "报价", "估价", "收支"]),
        new("savings", ConceptFamily.Money, 1, Shape.PiggyBank, ["savings", "tabler-pig-money", "tabler-diamond"],
            ["ahorro", "ahorros", "inversion", "inversiones", "fondo", "fondos", "cripto", "pension"],
            ["saving", "savings", "investment", "investments", "stocks", "crypto", "retirement", "portfolio finance"],
            ["储蓄", "存款", "投资", "基金", "股票", "理财产品", "养老金"]),
        new("insurance", ConceptFamily.Money, 2, Shape.ShieldVault, ["shield", "tabler-shield", "tabler-lifebuoy"],
            ["seguro", "seguros", "poliza", "garantia", "garantias", "cobertura"],
            ["insurance", "warranty", "warranties", "coverage", "claim"],
            ["保险", "保单", "质保", "理赔"]),
        new("shopping", ConceptFamily.Money, 3, Shape.Basket, ["tabler-shopping-bag", "tabler-shopping-cart", "tabler-tag"],
            ["compra", "compras", "pedido", "pedidos", "tienda", "envio", "deseos", "wishlist"],
            ["shopping", "order", "orders", "purchase", "purchases", "wishlist", "store", "shop"],
            ["购物", "订单", "网购", "快递", "心愿单", "采购"]),

        // === 3. CREATIVE (Fotos, vídeos, música, diseño, arte, juegos) ===
        new("photos", ConceptFamily.Creative, 0, Shape.CameraLens, ["camera", "tabler-photo", "tabler-camera"],
            ["foto", "fotos", "fotografia", "imagen", "imagenes", "album", "albumes", "camara", "retrato", "retratos", "captura", "capturas", "dcim", "galeria", "recuerdo", "recuerdos"],
            ["photo", "photos", "photography", "picture", "pictures", "image", "images", "pic", "pics", "camera", "album", "albums", "gallery", "dcim", "screenshot", "screenshots", "wallpaper", "wallpapers", "memories", "portraits"],
            ["照片", "相册", "图片", "摄影", "图库", "截图", "壁纸", "回忆", "人像", "相机"]),
        new("video", ConceptFamily.Creative, 1, Shape.Clapper, ["film", "tabler-video", "tabler-movie"],
            ["video", "videos", "grabacion", "grabaciones", "clip", "clips", "edicion", "montaje", "youtube", "vlog", "stream"],
            ["video", "videos", "clip", "clips", "footage", "recording", "recordings", "editing", "youtube", "vlog", "stream", "timelapse", "drone"],
            ["视频", "录像", "剪辑", "短片", "素材视频", "录屏", "直播"]),
        new("music", ConceptFamily.Creative, 2, Shape.Vinyl, ["music", "tabler-music", "tabler-headphones"],
            ["musica", "cancion", "canciones", "playlist", "sonido", "sonidos", "audio", "guitarra", "piano", "partitura", "partituras", "flauta", "vinilo", "mp3"],
            ["music", "song", "songs", "audio", "sound", "sounds", "playlist", "playlists", "soundtrack", "vinyl", "guitar", "piano", "sheet music", "beats", "samples"],
            ["音乐", "歌曲", "音频", "歌单", "唱片", "乐谱", "声效", "音效", "歌"]),
        new("design", ConceptFamily.Creative, 3, Shape.BrushRoll, ["pen", "tabler-palette", "tabler-artboard"],
            ["diseno", "grafico", "interfaz", "ui", "ux", "maqueta", "prototipo", "creativo"],
            ["design", "ui", "ux", "mockup", "mockups", "wireframe", "prototype", "creative", "graphic", "figma"],
            ["设计", "界面", "原型", "平面设计", "视觉", "创意", "美工"]),
        new("movies", ConceptFamily.Creative, 4, Shape.FilmStrip, ["play", "tabler-movie", "tabler-device-tv"],
            ["pelicula", "peliculas", "cine", "serie", "series", "anime", "documental", "documentales", "tv", "television"],
            ["movie", "movies", "film", "films", "cinema", "series", "show", "shows", "anime", "documentary", "tv"],
            ["电影", "影视", "电视剧", "剧集", "动漫", "纪录片", "番剧"]),
        new("podcast", ConceptFamily.Creative, 5, Shape.Tape, ["mic", "tabler-microphone", "tabler-radio"],
            ["podcast", "podcasts", "radio", "voz", "locucion", "audiolibro", "audiolibros", "entrevista audio"],
            ["podcast", "podcasts", "radio", "voice", "audiobook", "audiobooks", "broadcast"],
            ["播客", "电台", "录音", "语音", "有声书"]),
        new("art", ConceptFamily.Creative, 1, Shape.Sketch, ["tabler-brush", "tabler-paint", "tabler-palette"],
            ["arte", "ilustracion", "dibujo", "dibujos", "pintura", "boceto", "bocetos", "acuarela", "comic", "manga"],
            ["art", "artwork", "illustration", "drawing", "drawings", "painting", "sketch", "sketches", "comic", "comics", "manga"],
            ["艺术", "插画", "绘画", "画画", "手绘", "草图", "素描", "漫画", "画"]),
        new("portfolio", ConceptFamily.Creative, 2, Shape.CanvasEasel, ["portfolio", "tabler-layout", "tabler-sparkles"],
            ["portafolio", "portfolio", "escaparate"],
            ["portfolio", "showcase", "reel", "showreel", "case study"],
            ["作品集", "作品", "案例", "展示"]),
        new("assets", ConceptFamily.Creative, 3, Shape.PaletteDeck, ["tabler-layers-intersect", "tabler-color-swatch", "references"],
            ["recurso", "recursos", "asset", "assets", "textura", "texturas", "plantilla", "plantillas", "icono", "iconos", "vector", "vectores", "referencia", "referencias", "inspiracion"],
            ["asset", "assets", "resource", "resources", "template", "templates", "texture", "textures", "icon", "icons", "vector", "vectors", "reference", "references", "inspiration", "moodboard", "palette", "swatch"],
            ["素材", "资源", "模板", "贴图", "图标", "矢量", "参考", "灵感", "配色"]),
        new("fonts", ConceptFamily.Creative, 4, null, ["tabler-writing", "tabler-edit", "tabler-file-text"],
            ["fuente", "fuentes", "tipografia", "tipografias"],
            ["font", "fonts", "typeface", "typography"],
            ["字体", "字库", "排版"]),
        new("3d", ConceptFamily.Creative, 5, Shape.Blueprint, ["tabler-blocks", "tabler-box", "tabler-puzzle"],
            ["3d", "blender", "escultura", "impresion 3d", "cad", "plano", "planos", "arquitectura", "render", "renders"],
            ["3d", "blender", "cad", "blueprint", "blueprints", "architecture", "render", "renders", "printing", "stl"],
            ["建模", "三维", "渲染", "图纸", "建筑", "打印模型"]),
        new("craft", ConceptFamily.Creative, 0, Shape.Crop, ["scissors", "tabler-scissors", "tabler-wand"],
            ["manualidad", "manualidades", "costura", "patron", "patrones", "recorte", "recortes", "origami", "bricolaje", "diy"],
            ["craft", "crafts", "diy", "sewing", "pattern", "patterns", "handmade", "scrapbook", "woodworking"],
            ["手工", "手账", "剪纸", "编织", "木工"]),
        new("games", ConceptFamily.Creative, 4, Shape.Cartridge, ["games", "tabler-device-gamepad", "tabler-dice-5"],
            ["juego", "juegos", "videojuego", "videojuegos", "gaming", "partida", "partidas", "steam", "consola", "nintendo", "playstation", "xbox", "mods", "rom", "roms", "emulador", "ajedrez"],
            ["game", "games", "gaming", "steam", "console", "nintendo", "playstation", "xbox", "mods", "saves", "roms", "emulator", "chess", "boardgame", "rpg", "esports"],
            ["游戏", "单机", "网游", "主机", "存档", "模组", "攻略游戏", "桌游", "棋牌", "电竞"]),

        // === 4. HOME (Casa, recetas, coche, mascotas, familia, jardín) ===
        new("home", ConceptFamily.Home, 0, Shape.Pouch, ["home", "tabler-home", "tabler-key"],
            ["casa", "hogar", "piso", "vivienda", "apartamento", "alquiler", "reforma", "mudanza", "decoracion", "mueble", "muebles", "comunidad", "suministros"],
            ["home", "house", "apartment", "rent", "lease", "renovation", "moving", "furniture", "decor", "household", "utilities", "real estate"],
            ["家", "家庭事务", "房子", "租房", "装修", "搬家", "家居", "房产", "物业", "水电"]),
        new("recipes", ConceptFamily.Home, 1, Shape.RecipeTin, ["recipes", "tabler-chef-hat", "tabler-tools-kitchen-2"],
            ["receta", "recetas", "cocina", "comida", "menu", "menus", "dieta", "nutricion", "reposteria", "postre", "postres", "cena", "almuerzo", "desayuno", "cafe", "vino", "cerveza", "restaurante", "restaurantes"],
            ["recipe", "recipes", "cooking", "kitchen", "food", "meal", "meals", "meal plan", "diet", "nutrition", "baking", "dessert", "dinner", "coffee", "tea", "wine", "restaurant", "restaurants"],
            ["食谱", "菜谱", "美食", "做饭", "烹饪", "厨房", "菜单", "饮食", "烘焙", "咖啡", "餐厅", "茶"]),
        new("car", ConceptFamily.Home, 2, null, ["tabler-car", "tabler-steering-wheel", "tabler-gas-station"],
            ["coche", "coches", "auto", "vehiculo", "moto", "motocicleta", "taller", "itv", "gasolina", "conducir", "garaje", "parking"],
            ["car", "cars", "auto", "vehicle", "motorcycle", "motorbike", "garage", "mechanic", "driving", "fuel", "parking"],
            ["汽车", "车", "爱车", "车辆", "保养", "驾照", "车险", "摩托"]),
        new("pets", ConceptFamily.Home, 3, null, ["tabler-paw", "tabler-dog", "tabler-cat"],
            ["mascota", "mascotas", "perro", "perros", "gato", "gatos", "veterinario", "vet", "animal", "animales"],
            ["pet", "pets", "dog", "dogs", "cat", "cats", "puppy", "kitten", "vet", "veterinary", "animals"],
            ["宠物", "猫", "猫咪", "狗", "狗狗", "动物", "兽医"]),
        new("family", ConceptFamily.Home, 4, Shape.LoveLetter, ["heart", "tabler-users", "tabler-home"],
            ["familia", "familiar", "padres", "hijos", "bebe", "ninos", "boda", "pareja", "amigos"],
            ["family", "parents", "kids", "children", "baby", "wedding", "friends", "relatives"],
            ["家庭", "家人", "亲友", "父母", "孩子", "宝宝", "婚礼", "朋友"]),
        new("garden", ConceptFamily.Home, 5, Shape.PlantPot, ["leaf", "tabler-plant", "tabler-flower"],
            ["jardin", "jardineria", "planta", "plantas", "huerto", "flor", "flores", "naturaleza", "bosque", "arbol", "botanica"],
            ["garden", "gardening", "plant", "plants", "botanical", "flower", "flowers", "nature", "forest", "outdoor"],
            ["花园", "园艺", "植物", "花草", "自然", "绿植", "阳台"]),
        new("wardrobe", ConceptFamily.Home, 1, null, ["tabler-shirt", "tabler-hanger", "tabler-shoe"],
            ["ropa", "armario", "moda", "calzado", "zapatos"],
            ["clothes", "clothing", "wardrobe", "fashion", "outfit", "outfits", "shoes"],
            ["服装", "衣服", "穿搭", "衣橱", "时尚"]),
        new("celebrations", ConceptFamily.Home, 2, Shape.GiftBox, ["gift", "cake", "tabler-balloon"],
            ["cumpleanos", "regalo", "regalos", "fiesta", "fiestas", "navidad", "evento", "eventos", "aniversario", "celebracion", "halloween"],
            ["birthday", "birthdays", "gift", "gifts", "party", "christmas", "xmas", "celebration", "anniversary", "event", "events", "halloween"],
            ["生日", "礼物", "派对", "聚会", "节日", "圣诞", "春节", "纪念日"]),

        // === 5. KNOWLEDGE (Estudios, libros, documentos, notas, ciencia) ===
        new("study", ConceptFamily.Knowledge, 0, Shape.Diploma, ["gradcap", "tabler-school", "notebook"],
            ["estudio", "estudios", "universidad", "uni", "facultad", "colegio", "instituto", "escuela", "curso", "cursos", "clase", "clases", "asignatura", "master", "oposicion", "oposiciones", "examen", "examenes", "tesis", "tfg", "tfm", "apunte", "apuntes", "deberes"],
            ["study", "studies", "university", "college", "school", "course", "courses", "class", "classes", "lecture", "lectures", "exam", "exams", "homework", "assignment", "thesis", "degree", "academy", "tutorial", "tutorials", "learning"],
            ["学习", "大学", "学校", "课程", "课堂", "考试", "作业", "论文", "毕业", "考研", "复习", "教程", "培训"]),
        new("books", ConceptFamily.Knowledge, 1, Shape.LibraryBook, ["book", "tabler-books", "tabler-bookmark"],
            ["libro", "libros", "lectura", "biblioteca", "novela", "novelas", "ebook", "ebooks", "kindle", "epub", "revista", "revistas", "articulo", "articulos"],
            ["book", "books", "reading", "library", "novel", "novels", "ebook", "ebooks", "kindle", "magazine", "magazines", "article", "articles", "literature"],
            ["书籍", "图书", "电子书", "阅读", "书单", "小说", "杂志", "期刊", "文献", "书"]),
        new("documents", ConceptFamily.Knowledge, 2, Shape.Folio, ["docs", "tabler-file-text", "tabler-paperclip"],
            ["documento", "documentos", "doc", "docs", "papel", "papeles", "papeleo", "tramite", "tramites", "pdf", "escaneo", "escaneos", "certificado", "dni", "pasaporte", "expediente"],
            ["document", "documents", "doc", "docs", "paper", "papers", "paperwork", "pdf", "scan", "scans", "file", "files", "record", "records", "forms"],
            ["文档", "文件", "资料", "扫描件", "证件", "手续", "档案"]),
        new("notes", ConceptFamily.Knowledge, 3, Shape.Spiral, ["notebook", "tabler-notebook", "tabler-note"],
            ["nota", "notas", "cuaderno", "libreta", "diario", "idea", "ideas", "escritura", "wiki", "obsidian", "conocimiento"],
            ["note", "notes", "notebook", "journal", "diary", "idea", "ideas", "writing", "wiki", "obsidian", "knowledge", "memo", "memos"],
            ["笔记", "笔记本", "日记", "草稿", "想法", "备忘", "备忘录", "随笔", "知识库"]),
        new("languages", ConceptFamily.Knowledge, 4, Shape.LanguageCards, ["language", "tabler-language", "tabler-book"],
            ["idioma", "idiomas", "ingles", "frances", "aleman", "chino", "japones", "italiano", "portugues", "vocabulario", "traduccion"],
            ["language", "languages", "spanish", "english", "chinese", "french", "german", "japanese", "vocab", "vocabulary", "translation"],
            ["语言", "外语", "英语", "日语", "西语", "翻译", "词汇"]),
        new("science", ConceptFamily.Knowledge, 5, Shape.LabFlask, ["physics", "tabler-flask", "tabler-atom"],
            ["ciencia", "fisica", "quimica", "biologia", "laboratorio", "experimento", "investigacion", "astronomia", "genetica"],
            ["science", "physics", "chemistry", "biology", "lab", "laboratory", "research", "experiment", "astronomy", "genetics"],
            ["科学", "物理", "化学", "生物", "实验", "科研", "天文"]),
        new("math", ConceptFamily.Knowledge, 1, Shape.CalculatorDesk, ["calc", "tabler-calculator", "tabler-function"],
            ["matematica", "matematicas", "mates", "algebra", "geometria", "estadistica", "formula", "formulas"],
            ["math", "maths", "mathematics", "algebra", "calculus", "geometry", "statistics"],
            ["数学", "代数", "几何", "微积分", "公式"]),

        // === 6. TRAVEL (Viajes, vacaciones, clima) ===
        new("travel", ConceptFamily.Travel, 0, Shape.Suitcase, ["plane", "tabler-luggage", "tabler-compass"],
            ["viaje", "viajes", "vacaciones", "vuelo", "vuelos", "hotel", "hoteles", "billete", "billetes", "maleta", "mapa", "mapas", "ruta", "rutas", "turismo", "escapada", "camping", "montana", "playa", "verano", "crucero"],
            ["travel", "trip", "trips", "vacation", "holiday", "holidays", "flight", "flights", "hotel", "hotels", "itinerary", "luggage", "map", "maps", "route", "camping", "hiking", "beach", "summer", "tourism"],
            ["旅行", "旅游", "出游", "假期", "机票", "酒店", "攻略", "行程", "地图", "露营", "徒步", "出差"]),
        new("weather", ConceptFamily.Travel, 1, Shape.Umbrella, ["rain", "snow", "tabler-sun"],
            ["clima", "lluvia", "nieve", "invierno", "primavera", "otono"],
            ["weather", "winter", "spring", "autumn", "rain", "snow"],
            ["天气", "冬季", "春季", "秋季", "夏季"]),

        // === 7. HEALTH (Salud, medicina, deporte) ===
        new("health", ConceptFamily.Health, 0, Shape.FirstAid, ["health", "tabler-first-aid-kit", "tabler-stethoscope"],
            ["salud", "medico", "medicina", "doctor", "hospital", "clinica", "analitica", "receta medica", "farmacia", "dentista", "vacuna", "historial", "terapia", "psicologia"],
            ["health", "medical", "medicine", "doctor", "hospital", "clinic", "dental", "dentist", "pharmacy", "therapy", "checkup", "wellness", "first aid"],
            ["健康", "医疗", "医院", "体检", "病历", "药品", "看病", "牙科", "心理"]),
        new("fitness", ConceptFamily.Health, 1, null, ["tabler-barbell", "tabler-run", "tabler-yoga"],
            ["gimnasio", "gym", "entreno", "entrenamiento", "deporte", "deportes", "correr", "running", "yoga", "natacion", "ciclismo", "bici", "bicicleta", "futbol", "baloncesto", "tenis", "rutina", "fitness"],
            ["gym", "workout", "workouts", "fitness", "exercise", "sport", "sports", "running", "yoga", "swimming", "cycling", "bike", "football", "basketball", "tennis", "training"],
            ["健身", "运动", "锻炼", "跑步", "瑜伽", "游泳", "骑行", "体育", "训练"]),

        // === 8. TECH (Código, git, descargas, copias, servidores, sistemas) ===
        new("code", ConceptFamily.Tech, 0, Shape.Terminal, ["code", "tabler-code", "tabler-braces"],
            ["codigo", "programacion", "desarrollo", "software", "dev", "script", "scripts", "src"],
            ["code", "coding", "programming", "development", "dev", "devel", "src", "source", "script", "scripts", "sdk", "api"],
            ["代码", "编程", "开发", "源码", "程序", "脚本", "软件开发"]),
        new("downloads", ConceptFamily.Tech, 1, Shape.Parcel, ["download", "tabler-download", "tabler-inbox"],
            ["descarga", "descargas", "bajada", "recibido", "recibidos", "torrent", "torrents"],
            ["download", "downloads", "incoming", "received", "torrent", "torrents", "dropoff"],
            ["下载", "已下载", "接收", "传输", "中转"]),
        new("backups", ConceptFamily.Tech, 2, Shape.Zipper, ["tabler-cloud", "archive", "tabler-shield"],
            ["copia", "copias", "copia de seguridad", "copias de seguridad", "respaldo", "respaldos", "backup", "backups", "migracion", "clon", "sincronizacion"],
            ["backup", "backups", "bak", "mirror", "snapshot", "snapshots", "migration", "sync", "timemachine"],
            ["备份", "容灾", "恢复", "同步", "镜像", "迁移"]),
        new("git", ConceptFamily.Tech, 3, Shape.CodeGrid, ["git", "tabler-git-branch", "tabler-git-fork"],
            ["git", "repo", "repos", "repositorio", "repositorios", "github", "gitlab"],
            ["git", "repo", "repos", "repository", "repositories", "github", "gitlab", "branch", "branches"],
            ["仓库", "代码库", "版本控制"]),
        new("databases", ConceptFamily.Tech, 4, Shape.Server, ["db", "tabler-database", "tabler-server"],
            ["base de datos", "datos", "bbdd", "sql", "dataset"],
            ["database", "databases", "data", "dataset", "datasets", "sql", "db"],
            ["数据库", "数据", "数据集", "表结构"]),
        new("servers", ConceptFamily.Tech, 5, Shape.Server, ["tabler-server", "tabler-network", "tabler-plug"],
            ["servidor", "servidores", "infraestructura", "devops", "docker", "contenedor", "red", "redes", "hosting"],
            ["server", "servers", "infra", "infrastructure", "devops", "docker", "network", "networking", "homelab", "hosting"],
            ["服务器", "运维", "网络", "主机", "容器", "部署", "集群"]),
        new("hardware", ConceptFamily.Tech, 1, Shape.Circuit, ["chip", "tabler-cpu", "tabler-device-desktop"],
            ["hardware", "ordenador", "computadora", "pc", "portatil", "movil", "telefono", "impresora", "driver", "drivers", "firmware", "electronica"],
            ["hardware", "computer", "laptop", "desktop", "phone", "mobile", "driver", "drivers", "firmware", "electronics", "arduino", "raspberry"],
            ["硬件", "电脑", "手机", "驱动", "固件", "电子", "设备", "外设"]),
        new("ai", ConceptFamily.Tech, 2, null, ["tabler-robot", "tabler-brain", "tabler-sparkles"],
            ["ia", "inteligencia artificial", "prompt", "prompts", "agente", "agentes", "aprendizaje automatico"],
            ["ai", "ml", "llm", "machine learning", "prompt", "prompts", "agent", "agents", "neural", "robotics"],
            ["人工智能", "大模型", "提示词", "算法", "机器学习", "智能体"]),
        new("web", ConceptFamily.Tech, 3, null, ["tabler-globe", "tabler-sitemap", "tabler-link"],
            ["web", "sitio", "pagina", "dominio", "blog", "frontend", "backend", "html"],
            ["web", "website", "site", "blog", "domain", "frontend", "backend", "webapp"],
            ["网站", "网页", "前端", "后端", "博客", "域名"]),
        new("security", ConceptFamily.Tech, 4, Shape.ShieldVault, ["shield", "tabler-lock", "tabler-key"],
            ["seguridad", "clave", "claves", "contrasena", "contrasenas", "cifrado", "certificado", "ssh", "gpg"],
            ["security", "password", "passwords", "vault", "keys", "certs", "certificates", "encrypted", "ssh"],
            ["密码安全", "网络安全", "信息安全", "账号安全", "密码", "密钥", "隐私", "私密", "加密", "证书", "保密"]),
        new("software", ConceptFamily.Tech, 5, Shape.Toolbox, ["tabler-package", "tabler-box", "tabler-settings"],
            ["programa", "programas", "aplicacion", "aplicaciones", "app", "apps", "instalador", "instaladores", "herramienta", "herramientas", "utilidades", "plugin", "plugins"],
            ["software", "app", "apps", "application", "installer", "installers", "tool", "tools", "utility", "utilities", "plugin", "plugins", "portable"],
            ["软件", "应用", "安装包", "工具", "插件", "实用工具"]),
        new("terminal", ConceptFamily.Tech, 0, Shape.Terminal, ["tabler-terminal", "tabler-command", "tabler-settings"],
            ["terminal", "consola", "cli", "config", "configuracion", "dotfiles", "ajustes"],
            ["terminal", "shell", "cli", "config", "configs", "dotfiles", "settings"],
            ["终端", "命令行", "配置", "设置"]),
        new("archive", ConceptFamily.Tech, 2, Shape.Zipper, ["archive", "tabler-archive", "tabler-file-zip"],
            ["archivo", "archivos", "archivado", "legado", "baul", "comprimido", "zip"],
            ["archive", "archives", "archived", "legacy", "storage", "attic", "zip"],
            ["归档", "存档区", "旧文件", "压缩包", "封存"]),
        new("cloud", ConceptFamily.Tech, 3, Shape.CloudDock, ["cloud", "tabler-cloud", "tabler-upload"],
            ["nube", "drive", "onedrive", "dropbox", "icloud", "compartido", "compartidos"],
            ["cloud", "drive", "onedrive", "dropbox", "icloud", "shared", "sync"],
            ["云盘", "网盘", "云端", "共享", "同步盘"]),
        new("favorites", ConceptFamily.Tech, 4, Shape.Prism, ["star", "tabler-star", "tabler-crown"],
            ["favorito", "favoritos", "destacado", "destacados", "esencial", "fijado"],
            ["favorite", "favorites", "favourite", "favourites", "starred", "pinned", "essential", "essentials", "vip"],
            ["收藏", "常用", "星标", "置顶", "精选"]),
        new("temp", ConceptFamily.Tech, 5, null, ["tabler-hourglass", "tabler-trash", "tabler-filter"],
            ["temporal", "temporales", "temp", "tmp", "borrador rapido", "basura", "papelera", "descarte", "sandbox", "scratch"],
            ["temp", "tmp", "temporary", "scratch", "sandbox", "staging", "trash", "junk", "wip", "unsorted"],
            ["临时", "缓存", "杂项", "待整理", "回收站", "垃圾"]),
        new("tools", ConceptFamily.Tech, 1, Shape.Toolbox, ["tools", "tabler-tools", "tabler-hammer"],
            ["reparacion", "mantenimiento", "bricolaje", "taller", "mecanica", "ferreteria"],
            ["repair", "maintenance", "workshop", "fix", "hardware tools", "toolbox"],
            ["维修", "检修", "工具箱"]),
    ];
}
