using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Studio.App;
using Studio.Art;
using Studio.Core;

internal static class Perf
{
    // One JSON line per sample. No time thresholds in tests, compare identical operations on the same host.
    internal static void Run(Workspace vm, MainWindow window, Func<TextBox> searchBox, string root, double ready, Action<int> wait,
        Func<string, Button> find)
    {
        if (ready <= 0) throw new InvalidOperationException("No ContentRendered event");
        using var process = Process.GetCurrentProcess();
        void Memory(string name)
        {
            process.Refresh();
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                name, working = process.WorkingSet64, peak = process.PeakWorkingSet64,
                privateBytes = process.PrivateMemorySize64, managed = GC.GetTotalMemory(false), handles = process.HandleCount
            }));
        }
        void Time(string name, Action action)
        {
            var cpu = process.TotalProcessorTime;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            action();
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            double cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds;
            Console.WriteLine(JsonSerializer.Serialize(new { name, ms, bytes, cpuMs }));
        }
        void Sample(string name, Action action, int count = 5)
        {
            action();
            for (int i = 0; i < count; i++) Time(name, action);
        }

        Console.WriteLine(JsonSerializer.Serialize(new { name = "firstFrame", ms = ready, designs = Catalog.All.Count,
            tier = RenderCapability.Tier >> 16, mode = RenderOptions.ProcessRenderMode.ToString() }));
        wait(1000);
        Time("idle", () => wait(2000));
        Memory("rest");

        void Switch(string name, string label)
        {
            var button = find(label);
            Time(name, () =>
            {
                button.RaiseEvent(new System.Windows.RoutedEventArgs(Button.ClickEvent));
                window.UpdateLayout();
                window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            });
        }
        // Measure the first visit before the long file and editing samples, then repeat
        // the same route with warm templates and thumbnails. Leave the studio on Surface.
        for (int i = 0; i <= 5; i++)
        {
            Switch(i == 0 ? "studioFirst" : "studio", "Estudio de diseño");
            Switch(i == 0 ? "shapesFirst" : "shapesRepeat", "Silueta");
            Switch(i == 0 ? "layersFirst" : "layers", "Capas");
            Switch(i == 0 ? "surfaceFirst" : "surface", "Superficie");
            Switch(i == 0 ? "galleryFirst" : "galleryReturn", "Biblioteca");
        }
        Memory("afterEditor");
        wait(350);

        var chosen = new[] { "Fotos", "Jardín", "Proyectos", "Música", "Aurora" }
            .Select(name => Catalog.All.Single(d => d.Name == name)).ToArray();
        Sample("select5", () =>
        {
            foreach (var design in chosen) { vm.Edit(design); window.UpdateLayout(); }
        });
        Sample("accent5", () =>
        {
            foreach (var d in chosen) { window.RefreshPreviewLight(ColorsEx.Parse(d.Color)); window.UpdateLayout(); }
        });
        Memory("browsing");
        var design = vm.Current;
        int angle = 0;
        Sample("edit10New", () =>
        {
            for (int i = 0; i < 10; i++) { vm.Edit(design with { Angle = ++angle }); window.UpdateLayout(); }
        });
        Sample("thumbHits", () =>
        {
            foreach (var d in Catalog.All) Painter.Draw(d, 128);
        });
        Sample("icoHit", () => Painter.Ico(design));
        Sample("icoNew", () => Painter.Ico(design with { Angle = ++angle }));
        var folder = Directory.CreateDirectory(Path.Combine(root, "plan"));
        for (int i = 0; i < 100; i++) folder.CreateSubdirectory(i.ToString());
        Sample("plan101", () =>
        {
            var plan = vm.Engine.Plan([folder.FullName], true);
            if (plan.Count != 101 || plan.Any(t => t.Error != null)) throw new IOException("Incomplete plan");
        });
        var history = new Journal(Path.Combine(root, "history"));
        for (int i = 0; i < 1000; i++)
        {
            var id = Guid.NewGuid();
            var e = new Entry(id, id, DateTimeOffset.UtcNow, folder.FullName, "test", 0, 0, null,
                DesktopIni.WithIcon(null, $"cm-{id:N}.ico"), "hash", "sample", Phase.Restored);
            File.WriteAllBytes(Path.Combine(history.Root, $"{id:N}.json"), JsonSerializer.SerializeToUtf8Bytes(e));
        }
        static void Read(Journal journal)
        {
            if (journal.List().Count != 1000) throw new IOException("Incomplete journal");
        }
        Sample("historyFirst", () => Read(new Journal(history.Root)), 3);
        Sample("historyHot", () => Read(history));
        var icon = Painter.Ico(design);
        var jobs = folder.EnumerateDirectories().Take(20).Select(d => new Job(d.FullName, "test", icon)).ToArray();
        var entries = new Entry[jobs.Length];
        int missing = 0;
        void Count(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs args)
        {
            if (args.Exception is FileNotFoundException or DirectoryNotFoundException) Interlocked.Increment(ref missing);
        }
        // Count misses separately, outside the measured batch.
        AppDomain.CurrentDomain.FirstChanceException += Count;
        Entry probe;
        try { probe = vm.Engine.Apply(jobs[0]); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= Count; }
        vm.Engine.Undo(probe.Id);
        Console.WriteLine(JsonSerializer.Serialize(new { name = "applyProbe", missing }));
        Time("apply20", () => { for (int i = 0; i < jobs.Length; i++) entries[i] = vm.Engine.Apply(jobs[i]); });
        Time("undo20", () => { foreach (var e in entries) vm.Engine.Undo(e.Id); });
        if (jobs.Any(j => Directory.EnumerateFileSystemEntries(j.Folder).Any())) throw new IOException("Incomplete undo");
        Memory("loaded");
        var contents = folder.CreateSubdirectory("samples").FullName;
        for (int i = 0; i < 500; i++) File.WriteAllBytes(Path.Combine(contents, $"img-{i:D4}.jpg"), []);
        File.WriteAllText(Path.Combine(contents, "package.json"), "{}");
        var rules = new[] { "mp4", "mov", "mp3", "wav", "doc", "docx", "pdf", "xlsx", "psd", "ai", "png", "jpg" }
            .Select((string ext, int i) => new Rule(MatchKind.Content, ext, Catalog.All[i])).ToArray();
        Sample("rules12", () =>
        {
            if (Rule.FirstStyle(rules, contents, 0) != rules[^1].Style) throw new InvalidDataException("Rule precedence");
        });
        Sample("projects", () =>
        {
            if (!Rule.DetectProjects(contents).SetEquals(["node"])) throw new InvalidDataException("Project detection");
        });
        // Exercise the native pixel buffers held by the preview cache. GC runs only in the QA process.
        for (int i = 0; i < 48; i++) Painter.Draw(design with { Angle = i }, 512);
        wait(150);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Memory("largePreviews");
        Sample("themePair", () =>
        {
            foreach (var theme in new[] { 2, 1 })
            {
                vm.Prefs.Theme = theme;
                App.Theme(theme);
                window.RefreshAll();
                window.UpdateLayout();
                window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            }
        }, 3);
        // Run the long typing burst last. Its duration must not determine how much time
        // tiered compilation has had before measuring selection, editing or navigation.
        var search = searchBox();
        string[] queries = ["f", "fo", "fot", "fotos", "fot", "fo", "f", ""];
        void Search(bool drain)
        {
            foreach (var query in queries)
            {
                search.Text = query;
                window.UpdateLayout();
                if (drain) window.Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            }
        }
        Sample("search8Idle", () => Search(true), 3);
        Sample("search8", () => Search(false));
        Memory("afterSearch");
    }
}
