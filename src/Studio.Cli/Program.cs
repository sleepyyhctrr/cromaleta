using Studio.Art;
using Studio.Core;
using Studio.Updates;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Studio.Cli;

internal static class Program
{
    // Tests redirect the journal to a temporary folder; the shipped CLI uses the user's data.
    internal static Func<string?>? JournalRoot;

    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        // The relaying process must not die on Ctrl+C: the versioned cromactl receives its own
        // signal, exits on its own, and its exit code is relayed unchanged.
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
        try { return Run(args, cancel.Token); }
        catch (OperationCanceledException) { Console.Error.WriteLine("Canceled."); return 1; }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }

    internal static int Run(string[] args, CancellationToken token = default)
    {
        if (VersionStore.Local.Forward(args, true) is int exit) return exit;
        if (args is ["--version"]) { Console.WriteLine(UpdateChecker.CurrentVersion); return 0; }
        if (args is [] or ["-h"] or ["help"] or ["--help"] or ["/?"]) { Help(); return 0; }
        bool json = args.Contains("--json");
        switch (args[0])
        {
            case "verify":
                if (RejectUnknown(args)) return 1;
                if (args.Length != 1) { Usage("verify takes no arguments."); return 1; }
                return Verify();
            case "list":
                if (RejectUnknown(args, "--json")) return 1;
                if (json)
                    Console.WriteLine("[" + string.Join(",", Catalog.All.Select(d =>
                        "{\"symbol\":" + J(d.Symbol) + ",\"name\":" + J(d.Name) + ",\"english\":" + J(d.English) + "}")) + "]");
                else foreach (var style in Catalog.All) Console.WriteLine($"{style.Symbol,-15} {style.Name} / {style.English}");
                return 0;
            case "symbols":
                if (RejectUnknown(args, "--json")) return 1;
                if (json)
                    Console.WriteLine("[" + string.Join(",", Catalog.Names.Keys.OrderBy(k => k, StringComparer.Ordinal).Select(k =>
                        "{\"id\":" + J(k) + ",\"es\":" + J(Catalog.Names[k].Es) + ",\"en\":" + J(Catalog.Names[k].En) + "}")) + "]");
                else foreach (var (id, names) in Catalog.Names) Console.WriteLine($"{id,-28} {names.Es} / {names.En}");
                return 0;
            case "export":
                if (RejectUnknown(args)) return 1;
                if (args is ["export", var key, var file])
                {
                    var design = Find(key);
                    var data = Path.GetExtension(file).ToLowerInvariant() switch
                    {
                        ".ico" => Painter.Ico(design),
                        ".png" => Painter.Png(Painter.Draw(design, 512)),
                        _ => throw new ArgumentException("PNG / ICO")
                    };
                    Journal.Atomic(file, data, false);
                    return 0;
                }
                Usage("export <id> <new.png|new.ico>"); return 1;
            case "history":
                if (RejectUnknown(args, "--json")) return 1;
                var entries = Engine().History.List();
                if (json)
                    Console.WriteLine("[" + string.Join(",", entries.Select(e =>
                        "{\"id\":\"" + e.Id + "\",\"time\":\"" + e.Time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") +
                        "\",\"state\":\"" + e.State + "\",\"style\":" + J(e.Style) + ",\"folder\":" + J(e.Folder) + "}")) + "]");
                else foreach (var entry in entries) Console.WriteLine($"{entry.Time:u} {entry.Id} {entry.State} {entry.Style} {entry.Folder}");
                return 0;
            case "undo":
                return Undo(args);
            case "plan" or "apply" or "cover":
                return Operate(args, json, token);
            default:
                Console.Error.WriteLine($"Unknown command '{args[0]}'. Run cromactl --help for usage.");
                return 1;
        }
    }

    static void Usage(string message) => Console.Error.WriteLine(message + " Run cromactl --help for usage.");

    // Unknown options are usage errors (exit 1); folders never start with "--".
    static bool RejectUnknown(string[] args, params string[] known)
    {
        string? bad = args.Skip(1).FirstOrDefault(a => a.StartsWith("--", StringComparison.Ordinal) && !known.Contains(a));
        if (bad == null) return false;
        Usage($"Unknown option {bad}.");
        return true;
    }

    static void Help()
    {
        Console.WriteLine("""
        cromactl list | symbols | verify | history | export <id> <new.png|new.ico>
        cromactl plan <absolute-folder>... [--recursive] [--json]
        cromactl apply <id> <absolute-folder>... [--recursive] [--yes | --dry-run] [--json]
        cromactl cover <absolute-folder>... [--recursive] [--yes | --dry-run] [--json]
        cromactl undo <operation-guid> [--yes]
        cromactl --version | -h | help | --help | /?

        An <id> can be followed by what the folder is made of, as in camera+leather:
        satin, glass, steel, leather, magma, wax, wood, porcelain or paper.

        Options:
          --json      one stable JSON document on stdout for list, symbols, history,
                      plan, apply and cover: the plan, or the results with --yes
          --recursive include subfolders
          --yes       apply without asking; --dry-run shows what would change
          --replace-untrusted
                      allow apply and cover on folders marked WEB, whose desktop.ini came
                      from the Internet and is ignored by Windows; undo restores it
        Exit codes: 0 ok · 1 usage or unexpected error · 2 operation failed
        """);
    }

    static Engine Engine() => new(new Journal(JournalRoot?.Invoke()));

    static int Undo(string[] args)
    {
        if (RejectUnknown(args, "--yes")) return 1;
        if (args.Length is not (2 or 3) || args.Length == 3 && args[2] != "--yes" || !Guid.TryParse(args[1], out var id))
        {
            Usage("undo <operation-guid> [--yes].");
            return 1;
        }
        var engine = Engine();
        var entry = engine.History.List().FirstOrDefault(e => e.Id == id);
        if (entry == null)
        {
            Console.Error.WriteLine($"Operation {args[1]} was not found in the local history.");
            return 2;
        }
        if (!args.Contains("--yes"))
        {
            Console.WriteLine($"{entry.Time:u} {entry.Id} {entry.State} {entry.Style} {entry.Folder}");
            Console.WriteLine("Preview only. Run again with --yes to undo this operation.");
            return 0;
        }
        try { engine.Undo(id); }
        catch (Exception ex) when (ex is not OperationCanceledException) { Console.Error.WriteLine(ex.Message); return 2; }
        Console.WriteLine($"Undone {entry.Id} {entry.Folder}");
        return 0;
    }

    static int Operate(string[] args, bool json, CancellationToken token)
    {
        bool apply = args[0] == "apply", cover = args[0] == "cover";
        if (RejectUnknown(args, "--recursive", "--yes", "--dry-run", "--json", "--replace-untrusted")) return 1;
        bool recursive = args.Contains("--recursive"), yes = args.Contains("--yes"), dry = args.Contains("--dry-run");
        if (yes && dry) { Usage("--yes and --dry-run cannot be combined."); return 1; }
        string[] folders = args.Skip(1).Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
        if (folders.Length == 0) { Usage(args[0] + " needs at least one absolute folder."); return 1; }
        if (apply && folders.Length < 2) { Usage("apply <id> <absolute-folder>..."); return 1; }
        // A wrong id is a usage error, also in a preview.
        var designToApply = apply ? Find(folders[0]) : null;
        var engine = Engine();
        var targets = engine.Plan(apply ? folders.Skip(1) : folders, recursive, token);
        // One JSON document per run: the plan, or the results when something is applied.
        bool ready = targets.Count > 0 && targets.All(t => t.Error == null);
        if (json && !(yes && ready && args[0] != "plan")) Console.WriteLine(Plan(targets));
        bool replace = args.Contains("--replace-untrusted");
        if (cover)
        {
            if (!json && (targets.Count == 0 || targets.Any(t => t.Error != null)))
            {
                foreach (var t in targets) Console.WriteLine($"{t.Error ?? "OK"}  {t.Folder}");
                return 2;
            }
            if (targets.Count == 0 || targets.Any(t => t.Error != null)) return 2;
            var matches = CoverScanner.Scan(targets.Select(t => t.Folder), Catalog.All[0], true, token);
            if (!json) foreach (var m in matches) Console.WriteLine($"COVER  {Path.GetFileName(m.SourceFile)}  ->  {m.Folder}");
            if (matches.Count == 0) { if (!json) Console.WriteLine("No covers found"); else if (yes) Console.WriteLine("[]"); return 0; }
            if (!yes)
            {
                if (!json) Console.WriteLine(dry ? "Dry run. Re-run with --yes to apply." : "Preview only");
                return 0;
            }
            var byFolder = targets.ToDictionary(t => t.Folder, StringComparer.OrdinalIgnoreCase);
            var coverJobs = matches.Select(m => new Job(m.Folder, m.Style.Name, Painter.Ico(m.Style), byFolder[m.Folder].Revision, Symbol: "", ReplaceUntrusted: replace)).ToList();
            var coverResults = engine.ApplyAsync(coverJobs, null, token).GetAwaiter().GetResult();
            if (json) Console.WriteLine(Outcomes(coverResults));
            else foreach (var r in coverResults) Console.WriteLine($"{r.Record?.Id.ToString() ?? r.Error}  {r.Folder}");
            return coverResults.Count == coverJobs.Count && coverResults.All(r => r.Error == null) ? 0 : 2;
        }
        if (!json) foreach (var t in targets) Console.WriteLine($"{t.Error ?? (t.FromInternet ? "WEB" : t.HasIni ? "INI" : "OK")}  {t.Folder}");
        if (targets.Count == 0 || targets.Any(t => t.Error != null)) return 2;
        if (designToApply == null || !yes)
        {
            if (!json) Console.WriteLine(apply
                ? (dry ? "Dry run. Re-run with --yes to apply." : "Preview only")
                : (dry ? "Dry run." : "Preview only"));
            return 0;
        }
        var icon = Painter.Ico(designToApply);
        var results = engine.ApplyAsync(targets.Select(t => new Job(t.Folder, designToApply.Symbol, icon, t.Revision, Symbol: designToApply.Symbol, ReplaceUntrusted: replace)).ToList(), null, token).GetAwaiter().GetResult();
        if (json) Console.WriteLine(Outcomes(results));
        else foreach (var r in results) Console.WriteLine($"{r.Record?.Id.ToString() ?? r.Error}  {r.Folder}");
        return results.Count == targets.Count && results.All(r => r.Error == null) ? 0 : 2;
    }

    // --json output is one document; the shapes are documented in --help and RELEASE.md.
    static string Plan(IReadOnlyList<Target> targets) =>
        "[" + string.Join(",", targets.Select(t => "{\"folder\":" + J(t.Folder) + ",\"status\":" +
            J(t.Error != null ? "error" : t.FromInternet ? "web" : t.HasIni ? "ini" : "ok") + (t.Error == null ? "" : ",\"error\":" + J(t.Error)) + "}")) + "]";

    static string Outcomes(List<Outcome> results) =>
        "[" + string.Join(",", results.Select(r => "{\"id\":" + (r.Record == null ? "null" : "\"" + r.Record.Id + "\"") +
            ",\"folder\":" + J(r.Folder) + (r.Error == null ? "" : ",\"error\":" + J(r.Error)) + "}")) + "]";

    static string J(string? value)
    {
        value ??= "";
        var builder = new StringBuilder("\"", value.Length + 8);
        foreach (var c in value) builder.Append(c switch
        {
            '"' or '\\' => "\\" + c,
            '\b' => "\\b", '\f' => "\\f", '\n' => "\\n", '\r' => "\\r", '\t' => "\\t",
            < ' ' => "\\u" + ((int)c).ToString("x4"),
            _ => c.ToString()
        });
        return builder.Append('"').ToString();
    }

    // "camera+leather" is the camera design made of leather.
    internal static Design Find(string key)
    {
        int plus = key.LastIndexOf('+');
        if (plus < 0) return FindDesign(key);
        var name = key[(plus + 1)..];
        return Enum.TryParse<Studio.Lumen.Matter>(name, true, out var matter) && Enum.IsDefined(matter) && !char.IsAsciiDigit(name[0])
            ? FindDesign(key[..plus]) with { Matter = matter }
            : throw new ArgumentException("Unknown matter / Materia desconocida: " + string.Join(", ", Enum.GetNames<Studio.Lumen.Matter>()).ToLowerInvariant());
    }

    private static Design FindDesign(string key) => Catalog.All.FirstOrDefault(d => d.Symbol == key)
        ?? (Catalog.Names.TryGetValue(key, out var names)
            ? StickerStack.Stuck(new Design { Symbol = key, Name = names.Es, English = names.En, Shape = Shape.Native, Paper = false })
            : throw new ArgumentException("Unknown symbol / Símbolo desconocido"));

    private static int Verify()
    {
        var temp = Directory.CreateTempSubdirectory("Cromaleta-QA-").FullName;
        Console.WriteLine(temp);
        var folder = Directory.CreateDirectory(Path.Combine(temp, "Órbita 雪")).FullName;
        var engine = new Engine(new Journal(Path.Combine(temp, "state")));
        var sw = Stopwatch.StartNew();
        var design = Catalog.All[0];
        var ico = Painter.Ico(design);
        Console.WriteLine($"ICO {ico.Length} bytes, {sw.ElapsedMilliseconds} ms (cold)");
        File.WriteAllBytes(Path.Combine(temp, "sample.ico"), ico);
        File.WriteAllBytes(Path.Combine(temp, "sample.png"), Painter.Png(Painter.Draw(design, 256)));
        byte[] Capture(string stage)
        {
            Thread.Sleep(650);
            var result = Painter.Png(ShellIcon.Read(folder));
            File.WriteAllBytes(Path.Combine(temp, stage + ".png"), result);
            return result;
        }
        var original = Capture("before");
        sw.Restart();
        var e = engine.Apply(new Job(folder, design.Name, ico));
        Console.WriteLine($"Apply {sw.ElapsedMilliseconds} ms");
        byte[] changed;
        try { changed = Capture("applied"); }
        finally { engine.Undo(e.Id); }
        var restored = Capture("restored");
        Console.WriteLine($"Shell changed: {!original.SequenceEqual(changed)}. Restored: {original.SequenceEqual(restored)}. Remaining files: {Directory.GetFiles(folder).Length}.");
        return !original.SequenceEqual(changed) && original.SequenceEqual(restored) && Directory.GetFiles(folder).Length == 0 ? 0 : 1;
    }
}
