using System.Text;
using System.Windows.Media;
using Studio.Lumen;

namespace Studio.Art;

public enum OutfitReason
{
    AlreadyDressed,
    RecognizedName,
    Series,
    Project,
    ContentType,
    NoClue
}

/// <summary>Lightweight, already-read content summary for a folder (aligned with Rule.Category and Rule.DetectProjects).</summary>
public sealed record FolderHint(
    string? Category = null,
    IReadOnlyCollection<string>? Projects = null,
    IReadOnlyCollection<string>? DominantExtensions = null);

/// <summary>Description of one folder to dress. No filesystem access occurs inside Outfit.</summary>
public sealed record FolderInput(
    string Name,
    string RelativePath,
    int Depth = 0,
    FolderHint? Hint = null,
    Design? Existing = null);

public sealed record OutfitOptions(
    int Variant = 0,
    bool ReplaceExisting = false,
    IReadOnlyDictionary<string, int>? FolderVariants = null);

public sealed record OutfitProposal(
    string RelativePath,
    Design Design,
    OutfitReason Reason,
    string Detail,
    double Confidence,
    bool Changed);

/// <summary>
/// A cohesive visual family: base silhouette, optional tactile object mode, material, 8 semantic-family hues in OKLCH
/// (Work, Money, Creative, Home, Knowledge, Travel, Health, Tech), dedicated series hue, lighting, and expressive sticker styling.
/// </summary>
public sealed record FolderStyle(
    string Id,
    Shape Shape,
    Matter? Matter,
    Finish Finish,
    Texture Texture,
    bool Paper,
    double Lightness,
    double Chroma,
    double[] Hues,
    double SeriesHue,
    double GradientDrop,
    double GradientAngle,
    double Shadow,
    double Light,
    double Edge,
    Lamp Lamp,
    Placement StickerPlacement,
    double StickerInkLightness,
    double StickerInkChroma,
    double StickerHueOffset,
    bool UsePhysicalObjects = false,
    Shape[]? AlternateShapes = null)
{
    /// <summary>
    /// Six built-in sober, distinct folder families.
    /// Hues are indexed by <see cref="ConceptFamily"/>:
    /// [0]=Work, [1]=Money, [2]=Creative, [3]=Home, [4]=Knowledge, [5]=Travel, [6]=Health, [7]=Tech.
    /// </summary>
    public static readonly IReadOnlyList<FolderStyle> All =
    [
        // 1. Objetos (Cromaleta signature): tactile physical models from Catalog unified by one crisp studio palette;
        //    concepts without a dedicated physical model use a clean Soft folder with a vibrant die-cut sticker.
        new(
            Id: "objetos",
            Shape: Shape.Soft,
            Matter: Studio.Lumen.Matter.Satin,
            Finish: Finish.Satin,
            Texture: Texture.Smooth,
            Paper: false,
            Lightness: 0.66,
            Chroma: 0.112,
            // Work=cobalt, Money=emerald, Creative=violet-rose, Home=terracotta-amber, Knowledge=indigo, Travel=teal-sky, Health=coral-red, Tech=olive-gold
            Hues: [248, 152, 326, 46, 286, 198, 12, 96],
            SeriesHue: 78,
            GradientDrop: 0.13,
            GradientAngle: 120,
            Shadow: 0.42,
            Light: 0.64,
            Edge: 4.0,
            Lamp: new Lamp(-0.46, -0.66),
            StickerPlacement: new Placement(X: 0, Y: 8, Scale: 0.94, Angle: -6),
            StickerInkLightness: 0.52,
            StickerInkChroma: 0.17,
            StickerHueOffset: 155,
            UsePhysicalObjects: true,
            AlternateShapes: [Shape.Soft, Shape.Classic, Shape.Folio]),

        // 2. Archivo (Editorial Stationery Paper): clean warm-mineral paper, peeking white sheet, large colorful die-cut stickers.
        new(
            Id: "archivo",
            Shape: Shape.Classic,
            Matter: Studio.Lumen.Matter.Paper,
            Finish: Finish.Matte,
            Texture: Texture.Grain,
            Paper: true,
            Lightness: 0.72,
            Chroma: 0.088,
            // Work=ochre, Money=sage-green, Creative=berry-plum, Home=terracotta, Knowledge=denim-indigo, Travel=cerulean, Health=coral-red, Tech=slate-teal
            Hues: [86, 144, 316, 46, 266, 214, 10, 182],
            SeriesHue: 94,
            GradientDrop: 0.11,
            GradientAngle: 122,
            Shadow: 0.38,
            Light: 0.46,
            Edge: 3.6,
            Lamp: new Lamp(-0.42, -0.68),
            StickerPlacement: new Placement(X: 0, Y: 10, Scale: 0.94, Angle: -6),
            StickerInkLightness: 0.52,
            StickerInkChroma: 0.17,
            StickerHueOffset: 145,
            AlternateShapes: [Shape.Classic, Shape.Soft, Shape.Folio]),

        // 3. Cristal (Architectural Frosted Glass): luminous mineral glass on Windows 11 Native silhouette, bold floating stickers.
        new(
            Id: "cristal",
            Shape: Shape.Native,
            Matter: Studio.Lumen.Matter.Glass,
            Finish: Finish.Glass,
            Texture: Texture.Smooth,
            Paper: false,
            Lightness: 0.76,
            Chroma: 0.102,
            // Work=sapphire, Money=jade-mint, Creative=amethyst, Home=warm-apricot, Knowledge=periwinkle, Travel=glacier-cyan, Health=rose-quartz, Tech=sage-olive
            Hues: [242, 154, 318, 52, 280, 196, 12, 102],
            SeriesHue: 224,
            GradientDrop: 0.12,
            GradientAngle: 116,
            Shadow: 0.36,
            Light: 0.74,
            Edge: 4.4,
            Lamp: new Lamp(-0.46, -0.66),
            StickerPlacement: new Placement(X: -4, Y: 10, Scale: 0.94, Angle: -5),
            StickerInkLightness: 0.51,
            StickerInkChroma: 0.18,
            StickerHueOffset: 160,
            AlternateShapes: [Shape.Native, Shape.Soft, Shape.Card]),

        // 4. Porcelana (Glazed Ceramic Minimal): crisp museum celadon & kiln glazes on Card silhouette, jewel-toned stickers.
        new(
            Id: "porcelana",
            Shape: Shape.Card,
            Matter: Studio.Lumen.Matter.Porcelain,
            Finish: Finish.Satin,
            Texture: Texture.Smooth,
            Paper: false,
            Lightness: 0.81,
            Chroma: 0.068,
            // Work=powder-blue, Money=celadon, Creative=orchid-lilac, Home=warm-sand, Knowledge=wisteria, Travel=aqua-mist, Health=blush-coral, Tech=pistachio-sage
            Hues: [236, 152, 322, 58, 280, 196, 14, 106],
            SeriesHue: 172,
            GradientDrop: 0.11,
            GradientAngle: 120,
            Shadow: 0.36,
            Light: 0.68,
            Edge: 3.4,
            Lamp: new Lamp(-0.38, -0.74),
            StickerPlacement: new Placement(X: 0, Y: 6, Scale: 0.84, Angle: -4),
            StickerInkLightness: 0.52,
            StickerInkChroma: 0.17,
            StickerHueOffset: 150,
            AlternateShapes: [Shape.Card, Shape.Minimal, Shape.Soft]),

        // 5. Cuero (Stitched Atelier Leather): rich heritage leather (cognac, racing green, oxblood, navy) with luminous contrasting stickers.
        new(
            Id: "cuero",
            Shape: Shape.Soft,
            Matter: Studio.Lumen.Matter.Leather,
            Finish: Finish.Satin,
            Texture: Texture.Leather,
            Paper: false,
            Lightness: 0.50,
            Chroma: 0.092,
            // Work=cognac, Money=racing-green, Creative=plum-wine, Home=saddle-amber, Knowledge=navy, Travel=deep-teal, Health=oxblood, Tech=slate-blue
            Hues: [46, 148, 326, 86, 262, 196, 10, 228],
            SeriesHue: 36,
            GradientDrop: 0.10,
            GradientAngle: 126,
            Shadow: 0.48,
            Light: 0.54,
            Edge: 3.8,
            Lamp: new Lamp(-0.56, -0.52),
            StickerPlacement: new Placement(X: 0, Y: 8, Scale: 0.90, Angle: -5),
            StickerInkLightness: 0.52,
            StickerInkChroma: 0.17,
            StickerHueOffset: 155,
            AlternateShapes: [Shape.Soft, Shape.Classic, Shape.Folio]),

        // 6. Madera (Crafted Timber Cabinet): warm sunlit oak, cedar, walnut & pine stains on Folio silhouette, expressive stickers.
        new(
            Id: "madera",
            Shape: Shape.Folio,
            Matter: Studio.Lumen.Matter.Wood,
            Finish: Finish.Matte,
            Texture: Texture.Wood,
            Paper: false,
            Lightness: 0.62,
            Chroma: 0.090,
            // Work=honey-oak, Money=moss-pine, Creative=mahogany-rose, Home=warm-cedar, Knowledge=walnut-indigo, Travel=fjord-teal, Health=redwood, Tech=slate-spruce
            Hues: [68, 144, 336, 38, 264, 198, 6, 228],
            SeriesHue: 58,
            GradientDrop: 0.12,
            GradientAngle: 125,
            Shadow: 0.44,
            Light: 0.52,
            Edge: 3.8,
            Lamp: new Lamp(-0.52, -0.60),
            StickerPlacement: new Placement(X: -20, Y: 14, Scale: 0.84, Angle: -7),
            StickerInkLightness: 0.50,
            StickerInkChroma: 0.17,
            StickerHueOffset: 150,
            AlternateShapes: [Shape.Folio, Shape.Classic, Shape.Binder]),
    ];

    public static bool TryById(string id, out FolderStyle? style)
    {
        if (!string.IsNullOrWhiteSpace(id))
            foreach (var candidate in All)
                if (candidate.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) { style = candidate; return true; }
        style = null;
        return false;
    }

    public static FolderStyle ById(string id) =>
        TryById(id, out var style) ? style! : throw new ArgumentOutOfRangeException(nameof(id));

    internal (string Color, string End, double Hue) PaletteAt(double hue, double lightnessOffset = 0, double chromaScale = 1.0)
    {
        double h = ((hue % 360) + 360) % 360;
        double lTop = Math.Clamp(Lightness + lightnessOffset, 0.28, 0.85);
        double lEnd = Math.Clamp(lTop - GradientDrop, 0.14, 0.77);
        double c = Math.Clamp(Chroma * chromaScale, 0.02, 0.16);
        double cEnd = Math.Min(c * 1.06, 0.17);
        return (Oklch.Hex(lTop, c, h), Oklch.Hex(lEnd, cEnd, (h + 4) % 360), h);
    }

    // Curated editorial sticker inks: rich, legible over white die-cut vinyl borders, never flat black or washed-out grey.
    private static readonly string[] EditorialStickerInks =
    [
        "#C83E4D", // crimson
        "#2B5FC2", // cobalt
        "#1E8A5B", // emerald
        "#C7771A", // amber
        "#8B3EA8", // plum
        "#0F7E8A", // teal
        "#D95238", // coral
        "#4349B8", // indigo
    ];

    internal string StickerInkFor(double bodyHue, int familyIndex, int memberIndex)
    {
        // Pick a rich editorial ink deterministically by family/member that contrasts clearly in hue with the folder body.
        int start = ((familyIndex * 3 + memberIndex * 2 + (int)Math.Round(StickerHueOffset / 45.0)) % EditorialStickerInks.Length + EditorialStickerInks.Length) % EditorialStickerInks.Length;
        for (int i = 0; i < EditorialStickerInks.Length; i++)
        {
            string candidate = EditorialStickerInks[(start + i) % EditorialStickerInks.Length];
            double h = Oklch.Of(ColorsEx.Parse(candidate)).H;
            double diff = Math.Abs(((h - bodyHue) % 360 + 360) % 360);
            if (diff > 180) diff = 360 - diff;
            if (diff >= 65) return candidate;
        }
        return EditorialStickerInks[start];
    }

    internal string TextInkFor(string topHex, string endHex, double hue)
    {
        var ground = ColorsEx.Mix(ColorsEx.Parse(topHex), ColorsEx.Parse(endHex), 0.5);
        double h = ((hue % 360) + 360) % 360;
        var dark = Oklch.Rgb(0.18, Math.Min(Chroma * 0.35, 0.03), h);
        var light = Oklch.Rgb(0.97, Math.Min(Chroma * 0.18, 0.015), h);
        return Oklch.Contrast(ground, dark) >= Oklch.Contrast(ground, light)
            ? ColorsEx.Hex(dark)
            : ColorsEx.Hex(light);
    }
}

/// <summary>Proposes cohesive, deterministic designs for a folder tree without touching the filesystem.</summary>
public static class Outfit
{
    public static OutfitProposal Dress(FolderInput folder, FolderStyle style, int variant = 0, bool replaceExisting = false)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(style);
        if (variant < 0) throw new ArgumentOutOfRangeException(nameof(variant));

        if (folder.Existing != null && !replaceExisting)
        {
            return new OutfitProposal(
                RelativePath: folder.RelativePath,
                Design: folder.Existing,
                Reason: OutfitReason.AlreadyDressed,
                Detail: "",
                Confidence: 1.0,
                Changed: false);
        }

        var analysis = OutfitWords.Analyze(folder.Name);
        OutfitReason reason;
        string detail;
        double confidence;
        FolderConcept? concept = analysis.Concept;

        if (analysis.IsSensitive)
        {
            // Sensitive topics always stay clean (NoClue), never falling back to series, project, or content hints.
            reason = OutfitReason.NoClue;
            detail = "";
            confidence = 0.0;
        }
        else if (concept != null)
        {
            reason = OutfitReason.RecognizedName;
            detail = concept.Id;
            confidence = analysis.Confidence;
        }
        else if (analysis.Series.Kind is SeriesKind.Year or SeriesKind.Month)
        {
            reason = OutfitReason.Series;
            detail = analysis.Series.Kind == SeriesKind.Year
                ? $"year:{analysis.Series.Year}"
                : $"month:{analysis.Series.Month:D2}";
            confidence = analysis.Confidence;
        }
        else if (OutfitWords.MatchProject(folder.Hint?.Projects) is { } projConcept)
        {
            concept = projConcept;
            reason = OutfitReason.Project;
            detail = folder.Hint!.Projects!.First(p => !string.IsNullOrWhiteSpace(p)).Trim().ToLowerInvariant();
            confidence = 0.85;
        }
        else if (OutfitWords.MatchContent(folder.Hint) is { Concept: { } contentConcept, Detail: var contentDetail })
        {
            concept = contentConcept;
            reason = OutfitReason.ContentType;
            detail = contentDetail;
            confidence = 0.72;
        }
        else if (analysis.Series.Kind == SeriesKind.Numbered)
        {
            reason = OutfitReason.Series;
            detail = $"seq:{analysis.Series.Number:D2}";
            confidence = analysis.Confidence;
        }
        else
        {
            reason = OutfitReason.NoClue;
            detail = "";
            confidence = 0.0;
        }

        // Semantic color: family hue + subtle within-family nuance; ordered progression for years/months/numbers.
        var (hue, lightnessOffset, chromaScale) = ChooseColor(folder, style, concept, analysis.Series, variant);
        var (topHex, endHex, resolvedHue) = style.PaletteAt(hue, lightnessOffset, chromaScale);
        string textInk = style.TextInkFor(topHex, endHex, resolvedHue);

        // Choose shape: in "Objetos" mode, use the concept's tactile physical model (or Calendar for years/months).
        bool usedPhysicalModel = false;
        Shape shape = style.Shape;
        if (style.UsePhysicalObjects)
        {
            if (concept?.PhysicalShape is { } physical)
            {
                shape = physical;
                usedPhysicalModel = true;
            }
            else if (analysis.Series.Kind is SeriesKind.Year or SeriesKind.Month)
            {
                shape = Shape.Calendar;
                usedPhysicalModel = true;
            }
        }
        else if (variant > 0 && style.AlternateShapes is { Length: > 1 } alts)
        {
            shape = alts[variant % alts.Length];
        }

        // Choose sticker symbol (NEVER a flat white symbol; NEVER invented for NoClue or plain numbered folders;
        // in "Objetos" mode, physical objects carry the meaning themselves, while concepts without a physical model get a vibrant sticker).
        string? stickerSymbol = usedPhysicalModel ? null : ChooseSymbol(concept, analysis.Series, variant);
        bool hasSticker = stickerSymbol != null;

        Placement symbolPos = hasSticker
            ? NaturalStickerPlacement(style.StickerPlacement, folder.RelativePath, variant)
            : new Placement(Visible: false);

        string symbolKey = stickerSymbol ?? "spark";
        int familyIdx = concept != null ? (int)concept.Family : 0;
        int memberIdx = concept?.MemberIndex ?? 0;
        string? symbolInk = hasSticker ? style.StickerInkFor(resolvedHue, familyIdx, memberIdx + variant) : null;

        var design = new Design
        {
            Name = style.Id,
            English = style.Id,
            Collection = "Outfit",
            Shape = shape,
            Matter = style.Matter,
            Finish = style.Finish,
            Texture = style.Texture,
            Paper = style.Paper && shape <= Shape.Custom,
            Fill = Fill.Linear,
            Angle = style.GradientAngle,
            Color = topHex,
            End = endHex,
            Middle = null,
            Ink = textInk,
            GlyphStyle = GlyphStyle.Sticker,
            Symbol = symbolKey,
            SymbolInk = symbolInk,
            Effect = Embellish.Ink,
            Shadow = style.Shadow,
            Light = style.Light,
            Edge = style.Edge,
            Lamp = style.Lamp,
            Label = "",
            Badge = "",
            Stickers = [],
            Positions = [symbolPos, new(), new(), new()],
        }.Validate();

        return new OutfitProposal(
            RelativePath: folder.RelativePath,
            Design: design,
            Reason: reason,
            Detail: detail,
            Confidence: confidence,
            Changed: true);
    }

    public static IReadOnlyList<OutfitProposal> DressAll(
        IReadOnlyList<FolderInput> folders,
        FolderStyle style,
        OutfitOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(style);
        options ??= new OutfitOptions();

        var results = new OutfitProposal[folders.Count];
        for (int i = 0; i < folders.Count; i++)
        {
            var folder = folders[i];
            int v = options.Variant;
            if (options.FolderVariants != null && options.FolderVariants.TryGetValue(folder.RelativePath, out int custom))
                v = custom;
            results[i] = Dress(folder, style, v, options.ReplaceExisting);
        }
        return results;
    }

    /// <summary>Another deterministic proposal for a single folder.</summary>
    public static OutfitProposal Alternative(FolderInput folder, FolderStyle style, int variant, bool replaceExisting = true) =>
        Dress(folder, style, Math.Max(1, variant), replaceExisting);

    /// <summary>Another deterministic proposal for the entire set of folders.</summary>
    public static IReadOnlyList<OutfitProposal> NextAll(
        IReadOnlyList<FolderInput> folders,
        FolderStyle style,
        int variant,
        bool replaceExisting = false) =>
        DressAll(folders, style, new OutfitOptions(Variant: Math.Max(1, variant), ReplaceExisting: replaceExisting));

    private static (double Hue, double LightnessOffset, double ChromaScale) ChooseColor(
        FolderInput folder,
        FolderStyle style,
        FolderConcept? concept,
        SeriesMatch series,
        int variant)
    {
        var hues = style.Hues;
        int n = hues.Length;
        double variantHueShift = variant == 0 ? 0 : (variant * 43) % 360;

        // Ordered series for months (1..12): ONE base series hue that advances smoothly step-by-step (+5° per month + gentle lightness ramp).
        if (series.Kind == SeriesKind.Month)
        {
            double t = (series.Month - 1) / 11.0; // 0..1
            double h = style.SeriesHue + (series.Month - 1) * 5.0 + variantHueShift;
            double maxUp = Math.Min(0.07, 0.85 - style.Lightness);
            double lStep = maxUp - t * 0.15;
            return (h, lStep, 0.92 + 0.14 * t);
        }

        // Ordered series for years (e.g. 2020..2026): ONE base series hue advancing gradually year by year.
        if (series.Kind == SeriesKind.Year)
        {
            int pos = ((series.Year - 2020) % 8 + 8) % 8;
            double t = pos / 7.0;
            double h = style.SeriesHue + pos * 6.5 + variantHueShift;
            double maxUp = Math.Min(0.07, 0.85 - style.Lightness);
            double lStep = maxUp - t * 0.15;
            return (h, lStep, 0.92 + 0.14 * t);
        }

        // Numbered folders without a recognized concept: same gentle ordered progression.
        if (series.Kind == SeriesKind.Numbered && concept == null)
        {
            int pos = (series.Number - 1) % 8;
            double t = pos / 7.0;
            double h = style.SeriesHue + pos * 6.5 + variantHueShift;
            double maxUp = Math.Min(0.06, 0.85 - style.Lightness);
            double lStep = maxUp - t * 0.13;
            return (h, lStep, 0.90 + 0.12 * t);
        }

        // Recognized concept: semantic family hue + small deliberate nuance within the family so groups read clearly at a glance.
        if (concept != null)
        {
            int famIndex = ((int)concept.Family + variant * 2) % n;
            double baseHue = hues[famIndex];
            // Small within-family variation: +-11° hue and +-0.036 lightness so members look unmistakably related yet distinct.
            double[] memberHueOffsets = [0, -11, 11, -5.5, 5.5, 14];
            double[] memberLOffsets = [0, 0.036, -0.036, -0.022, 0.022, 0.045];
            int m = concept.MemberIndex % memberHueOffsets.Length;
            return (baseHue + memberHueOffsets[m], memberLOffsets[m], 1.0);
        }

        // No clue: calm neutral-tinted tone of the style (low chroma, deterministic from relative path).
        uint hash = StableHash(NormalizeKey(folder.RelativePath));
        int idx = (int)((hash + (uint)(variant * 3)) % (uint)n);
        return (hues[idx], 0.02, 0.42);
    }

    private static Placement NaturalStickerPlacement(Placement basePlacement, string relativePath, int variant)
    {
        // Subtle deterministic hand-placed tilt around the style's base angle (-3° to +3° variation, never 0° robotic).
        uint h = StableHash(NormalizeKey(relativePath));
        double jitter = ((int)((h + (uint)variant) % 5) - 2) * 1.6;
        double angle = basePlacement.Angle + jitter;
        if (Math.Abs(angle) < 1.5) angle = basePlacement.Angle < 0 ? -3.5 : 3.5;
        return basePlacement with { Angle = angle, Visible = true };
    }

    private static string? ChooseSymbol(FolderConcept? concept, SeriesMatch series, int variant)
    {
        if (concept != null && concept.Symbols.Length > 0)
            return concept.Symbols[variant % concept.Symbols.Length];

        if (series.Kind is SeriesKind.Year or SeriesKind.Month)
        {
            string[] seriesSymbols = ["tabler-calendar", "tabler-calendar-event", "tabler-clock"];
            return seriesSymbols[variant % seriesSymbols.Length];
        }

        return null;
    }

    private static string NormalizeKey(string text) =>
        (text ?? "").Trim().Replace('\\', '/').ToLowerInvariant();

    // Stable 32-bit FNV-1a hash (independent of .NET per-process string hash randomization).
    private static uint StableHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (byte b in Encoding.UTF8.GetBytes(text))
            {
                hash ^= b;
                hash *= 16777619u;
            }
            return hash;
        }
    }
}
