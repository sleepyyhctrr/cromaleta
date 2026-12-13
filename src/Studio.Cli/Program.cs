using Studio.Art;
using Studio.Core;
using Studio.Updates;
using System.IO;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Text.Json;
using System.Text;

namespace Studio.Cli;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            if (VersionStore.Local.Forward(args, true) is int exit) return exit;
            if (args is ["--version"]) { Console.WriteLine(UpdateChecker.CurrentVersion); return 0; }
            if (args is ["verify"]) return Verify();
            if (args is ["list"])
            {
                foreach (var style in Catalog.All) Console.WriteLine($"{style.Symbol,-15} {style.Name} / {style.English}");
                return 0;
            }
            if (args is ["symbols"])
            {
                foreach (var (id, names) in Catalog.Names) Console.WriteLine($"{id,-28} {names.Es} / {names.En}");
                return 0;
            }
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
            if (args.Length == 0 || args[0] == "--help")
            {
                Console.WriteLine("""
                cromactl list | symbols | verify | history | export <id> <new.png|new.ico>
                cromactl plan <absolute-folder>... [--recursive]
                cromactl apply <id> <absolute-folder>... [--recursive] [--yes]
                cromactl cover <absolute-folder>... [--recursive] [--yes]
                cromactl undo <operation-guid> --yes
                """);
                return 0;
            }
            var engine = new Engine(new Journal());
            if (args is ["history"])
            {
                foreach (var entry in engine.History.List())
                    Console.WriteLine($"{entry.Time:u} {entry.Id} {entry.State} {entry.Style} {entry.Folder}");
                return 0;
            }
            if (args is ["undo", var guid, "--yes"]) { engine.Undo(Guid.Parse(guid)); return 0; }
            bool apply = args[0] == "apply";
            bool cover = args[0] == "cover";
            if ((!apply && !cover && args[0] != "plan") || args.Length < (apply ? 3 : 2)) throw new ArgumentException("--help");
            using var cancel = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
            var targets = engine.Plan(args.Skip(apply ? 2 : 1).Where(a => a is not ("--recursive" or "--yes")), args.Contains("--recursive"), cancel.Token);
            if (cover)
            {
                if (targets.Count == 0 || targets.Any(t => t.Error != null))
                {
                    foreach (var t in targets) Console.WriteLine($"{t.Error ?? "OK"}  {t.Folder}");
                    return 2;
                }
                var matches = CoverScanner.Scan(targets.Select(t => t.Folder), Catalog.All[0], true, cancel.Token);
                foreach (var m in matches) Console.WriteLine($"COVER  {Path.GetFileName(m.SourceFile)}  ->  {m.Folder}");
                if (matches.Count == 0) { Console.WriteLine("No covers found"); return 0; }
                if (!args.Contains("--yes")) { Console.WriteLine("Preview only"); return 0; }
                var byFolder = targets.ToDictionary(t => t.Folder, StringComparer.OrdinalIgnoreCase);
                var coverJobs = matches.Select(m => new Job(m.Folder, m.Style.Name, Painter.Ico(m.Style), byFolder[m.Folder].Revision, Symbol: "")).ToList();
                var coverResults = engine.ApplyAsync(coverJobs, null, cancel.Token).GetAwaiter().GetResult();
                foreach (var r in coverResults) Console.WriteLine($"{r.Record?.Id.ToString() ?? r.Error}  {r.Folder}");
                return coverResults.Count == coverJobs.Count && coverResults.All(r => r.Error == null) ? 0 : 2;
            }
            foreach (var t in targets) Console.WriteLine($"{t.Error ?? (t.HasIni ? "INI" : "OK")}  {t.Folder}");
            if (targets.Count == 0 || targets.Any(t => t.Error != null)) return 2;
            if (!apply || !args.Contains("--yes")) { Console.WriteLine("Preview only"); return 0; }
            var designToApply = Find(args[1]);
            var icon = Painter.Ico(designToApply);
            var results = engine.ApplyAsync(targets.Select(t => new Job(t.Folder, designToApply.Symbol, icon, t.Revision, Symbol: designToApply.Symbol)).ToList(), null, cancel.Token).GetAwaiter().GetResult();
            foreach (var r in results) Console.WriteLine($"{r.Record?.Id.ToString() ?? r.Error}  {r.Folder}");
            return results.Count == targets.Count && results.All(r => r.Error == null) ? 0 : 2;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }

    private static Design Find(string key) => Catalog.All.FirstOrDefault(d => d.Symbol == key)
        ?? (Catalog.Names.TryGetValue(key, out var names)
            ? new Design { Symbol = key, Name = names.Es, English = names.En, Shape = Shape.Native, Paper = false }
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
