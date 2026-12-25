using System.IO;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

internal enum PieceState
{
    /// <summary>It has the plain icon of Windows.</summary>
    Free,
    /// <summary>It wears a design of ours that can be drawn again.</summary>
    Ours,
    /// <summary>It has an icon that nobody here can draw again. It is left alone.</summary>
    Strange,
    /// <summary>It cannot be changed, and the target says why.</summary>
    Blocked
}

internal sealed record WardrobePiece(Target Target, FolderInput Input, PieceState State)
{
    internal string Name => Input.Name;
    internal Design? Own => Input.Existing;
}

/// <summary>What would be put on a folder. Without a design it stays as it is.</summary>
internal sealed record Fitting(WardrobePiece Piece, Design? Design, OutfitReason Reason);

/// <summary>Two proposals that draw the same are the same, although each one has its own lists.</summary>
internal sealed class SameDesign : IEqualityComparer<Design>
{
    internal static readonly SameDesign Instance = new();
    public bool Equals(Design? a, Design? b) => ReferenceEquals(a, b) || a != null && b != null
        && a.Positions.AsSpan().SequenceEqual(b.Positions) && a.Order.AsSpan().SequenceEqual(b.Order)
        && a.Stickers.AsSpan().SequenceEqual(b.Stickers) && a.Stamps.AsSpan().SequenceEqual(b.Stamps)
        && a with { Positions = b.Positions, Order = b.Order, Stickers = b.Stickers, Stamps = b.Stamps } == b;
    public int GetHashCode(Design d) => HashCode.Combine(d.Shape, d.Matter, d.Color, d.End, d.Symbol, d.SymbolInk, d.Label, d.Positions[0]);
}

/// <summary>Dresses all the folders of a place at once and undresses them. Reading and proposing write nothing.</summary>
internal static class Wardrobe
{
    internal const int Limit = 400;

    /// <summary>The folders inside another one, in the order of the Explorer. Only names, dates and kinds of file are looked at.</summary>
    internal static (IReadOnlyList<WardrobePiece> Pieces, bool More) Read(Workspace vm, string root, int depth, CancellationToken token)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var found = new List<(string Path, int Depth)>();
        bool more = false;
        string[] Inside(string folder)
        {
            string[] inside = [.. Directory.EnumerateDirectories(folder).Where(f => { token.ThrowIfCancellationRequested(); return Seen(f); })];
            Array.Sort(inside, ByName);
            // What a tool builds inside a project comes and goes. Outside a project those are names like any other.
            return inside.Any(f => Built.Contains(Path.GetFileName(f))) && IsProject(folder) ? [.. inside.Where(f => !Built.Contains(Path.GetFileName(f)))] : inside;
        }
        // The ones at hand go first: those inside only take the room that is left.
        string[] first = Inside(root);
        more = first.Length > Limit;
        int room = Limit - Math.Min(first.Length, Limit);
        foreach (string f in first.Take(Limit))
        {
            token.ThrowIfCancellationRequested();
            found.Add((f, 0));
            // Once it is full and known to be cut, the rest need not be opened.
            if (depth < 2 || (room == 0 && more)) continue;
            string[] second;
            try { second = Inside(f); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            more |= second.Length > room;
            foreach (string s in second.Take(room)) { found.Add((s, 1)); room--; }
        }
        var worn = FolderLooks.Worn(vm, token);
        var targets = vm.Engine.Plan(found.Select(f => f.Path), false, token).ToDictionary(t => t.Folder, StringComparer.OrdinalIgnoreCase);
        var pieces = new List<WardrobePiece>();
        foreach (var (path, at) in found)
        {
            token.ThrowIfCancellationRequested();
            if (!targets.TryGetValue(path, out var target)) continue;
            Design? own = null;
            var state = target.Error != null ? PieceState.Blocked : PieceState.Free;
            if (state == PieceState.Free && target.HasIcon)
            {
                if (worn.TryGetValue(path, out var known)) (target, own) = (known.Target, known.Own);
                state = own == null ? PieceState.Strange : PieceState.Ours;
            }
            // What came from the Internet is for its owner to look at, one by one.
            if (state == PieceState.Free && target.FromInternet) state = PieceState.Strange;
            pieces.Add(new(target, new(Path.GetFileName(path), Path.GetRelativePath(root, path), at, state == PieceState.Free ? HintOf(path) : null, own), state));
        }
        return (pieces, more);
    }

    static readonly HashSet<string> Built = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "dist", "build", "out", "target", "vendor", "packages" };
    static bool IsProject(string folder)
    {
        try { return Rule.DetectProjects(folder).Count > 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
    // One that goes away while it is looked at is simply not there.
    static bool Seen(string folder)
    {
        try { return !Engine.SkipInside(folder) && (File.GetAttributes(folder) & (FileAttributes.ReparsePoint | FileAttributes.Offline)) == 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    static FolderHint? HintOf(string folder)
    {
        try
        {
            string kind = Rule.Category(folder);
            return new(IsMostly(folder, kind) ? kind : null, Rule.DetectProjects(folder));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    // One text among a hundred drawings does not make a folder of documents, nor does «Manufacturing» make one of invoices.
    static bool IsMostly(string folder, string kind)
    {
        string name = Path.GetFileName(folder);
        if (kind == "finance" && !name.Contains("manufactur", StringComparison.OrdinalIgnoreCase)
            && (name.Contains("factur", StringComparison.OrdinalIgnoreCase) || name.Contains("invoice", StringComparison.OrdinalIgnoreCase))) return true;
        string[] own = kind switch
        {
            "photos" => [".jpg", ".jpeg", ".png", ".heic", ".raw"],
            "docs" => [".md", ".pdf", ".txt", ".docx"],
            "video" => [".mp4", ".avi", ".mkv", ".mov"],
            "music" => [".mp3", ".flac", ".wav"],
            "finance" => [".xlsx", ".ods"],
            "code" => [".cs", ".py", ".js", ".cpp"],
            _ => []
        };
        if (own.Length == 0) return true;
        int all = 0, mine = 0;
        // The hidden ones, like desktop.ini, are of the system.
        foreach (string file in Directory.EnumerateFiles(folder, "*", new EnumerationOptions { IgnoreInaccessible = false }).Take(2000))
        {
            all++;
            if (own.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) mine++;
        }
        // Without files it was the name that said it.
        return mine * 2 >= all;
    }

    // As the Explorer does: 2 goes before 10.
    static readonly Comparison<string> ByName = (a, b) => StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b));
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int StrCmpLogicalW(string a, string b);

    /// <summary>The bare folders get a design. The ones that their owner has dressed keep it or, if it is asked for, are made of the new style and keep
    /// their shape, their stickers, their words and their pictures.</summary>
    internal static IReadOnlyList<Fitting> Propose(IReadOnlyList<WardrobePiece> pieces, FolderStyle style, IReadOnlyDictionary<string, int>? variants = null, bool restyle = false, IReadOnlySet<string>? without = null)
    {
        var made = new List<Fitting>(pieces.Count);
        foreach (var piece in pieces)
        {
            Design? design = null;
            var reason = OutfitReason.AlreadyDressed;
            if (without?.Contains(piece.Input.RelativePath) != true)
            {
                if (piece.State == PieceState.Free)
                {
                    var given = Outfit.Dress(piece.Input, style, variants?.GetValueOrDefault(piece.Input.RelativePath) ?? 0);
                    (design, reason) = (given.Design, given.Reason);
                }
                else if (piece.State == PieceState.Ours && restyle && Restyle.To(piece.Own!, style) is { Changed: true } made2) design = made2.Design;
            }
            made.Add(new(piece, design, reason));
        }
        return made;
    }

    /// <summary>The name people see. The identifier of a style is only ours.</summary>
    internal static string StyleName(UiLanguage language, string id) => id switch
    {
        "objetos" => language.Tr("Objetos", "Objects", "物件"),
        "archivo" => language.Tr("Archivo", "Archive", "档案"),
        "cristal" => language.Tr("Cristal", "Glass", "玻璃"),
        "porcelana" => language.Tr("Porcelana", "Porcelain", "瓷器"),
        "cuero" => language.Tr("Cuero", "Leather", "皮革"),
        "madera" => language.Tr("Madera", "Wood", "木纹"),
        _ => id
    };

    /// <summary>Everything that is put together can be taken off together.</summary>
    internal static async Task<(Guid Batch, IReadOnlyList<Outcome> Done)> Put(Workspace vm, IEnumerable<Fitting> fittings, IProgress<ProgressInfo>? progress, CancellationToken token)
    {
        var batch = Guid.NewGuid();
        var wanted = fittings.Where(f => f.Design != null).ToArray();
        // First everything is drawn, and only then is anything written.
        var jobs = await Task.Run(() =>
        {
            var icons = new System.Collections.Concurrent.ConcurrentDictionary<Design, Lazy<byte[]>>(SameDesign.Instance);
            return wanted.AsParallel().AsOrdered().WithCancellation(token).WithDegreeOfParallelism(Math.Max(2, Environment.ProcessorCount / 2)).Select(f =>
            {
                var (t, design) = (f.Piece.Target, f.Design!);
                byte[] icon = icons.GetOrAdd(design, d => new(() => vm.Looks.Icon(d))).Value;
                return new Job(t.Folder, design.Collection == "Outfit" ? StyleName(vm.Language, design.Name) : vm.Language.Title(design), icon, t.Revision, t.ManagedId, design.Positions[0].Visible ? design.Symbol : "");
            }).ToArray();
        }, token);
        return (batch, await vm.Engine.ApplyAsync(jobs, progress, token, batch));
    }

    /// <summary>It says which ones could not go back, and why.</summary>
    internal static IReadOnlyList<(string Folder, string Error)> TakeOff(Workspace vm, Guid batch, CancellationToken token = default)
    {
        var errors = new List<(string, string)>();
        foreach (var entry in vm.Engine.History.List().Where(e => e.Batch == batch && e.State != Phase.Restored).OrderByDescending(e => e.Time))
        {
            if (token.IsCancellationRequested) break;
            try { vm.Engine.Undo(entry.Id); }
            catch (Exception ex) { vm.Engine.History.Log(ex); errors.Add((entry.Folder, ex.Message)); }
        }
        return errors;
    }
}
