using Studio.App;
using Studio.Updates;
using Studio.Art;
using Studio.Core;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Text;

internal static partial class Program
{
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T match) yield return match;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var d in Descendants<T>(VisualTreeHelper.GetChild(root, i))) yield return d;
    }

    [STAThread]
    static int Main(string[] args)
    {
        long startTime = Stopwatch.GetTimestamp();
        Console.OutputEncoding = Encoding.UTF8;
        if (args is ["--media", var mediaOut, var mediaLang, var mediaRoot])
            return MediaSession.Run(mediaOut, mediaLang, mediaRoot);
        if (args is ["--launch-media", var launchOut, var launchRoot])
            return LaunchTrailerCapture.Run(launchOut, launchRoot);
        if (args is ["--update-cycle", var install, var archive, var tag])
        {
            UpdateScenario.Test(install, archive, tag).GetAwaiter().GetResult();
            return 0;
        }
        if (args is ["--check-release"] or ["--verify-release"])
        {
            var release = new UpdateChecker().CheckAsync().GetAwaiter().GetResult();
            Console.WriteLine($"Stable release {release.Tag} / {release.Asset?.Size} bytes / newer = {release.IsNewer}");
            if (args[0] == "--verify-release" && release.Asset != null)
            {
                new UpdateChecker().Download(release, Stream.Null, null, CancellationToken.None).GetAwaiter().GetResult();
                Console.WriteLine("Official package bytes verified in memory, no extraction");
            }
            return release.Asset == null ? 1 : 0;
        }
        if (Environment.GetEnvironmentVariable("CROMALETA_BENCH_GPU") != "1") RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        bool legacyUi = args is ["--verify-win10", "17763" or "19045"];
        if (args.FirstOrDefault() == "--verify-win10" && !legacyUi)
            throw new ArgumentException("--verify-win10 17763|19045");
        var app = new App { Hosted = true, PlatformBuild = legacyUi ? int.Parse(args[1]) : Environment.OSVersion.Version.Build };
        app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        // Keep all user data separate from a real installation.
        var temp = Directory.CreateTempSubdirectory("Cromaleta-UI-").FullName;
        var output = Path.GetFullPath("artifacts/qa");
        if (legacyUi) output = Path.Combine(output, $"policy-{app.PlatformBuild}");
        Directory.CreateDirectory(output);
        var state = Directory.CreateDirectory(Path.Combine(temp, "state")).FullName;
        bool fresh = args is ["--design-update"] or ["--design-update", "en" or "zh"] or ["--startup-atelier"];
        // Keep the existing Classic scenarios exercising the pre-1.2 library format.
        if (!fresh) File.WriteAllText(Path.Combine(state, "library.json"), "{}");
        var w = new Workspace(new Journal(state));
        w.Prefs.Language = args switch
        {
            ["--design-update", "en"] => UiLanguage.English,
            ["--design-update", "zh"] => UiLanguage.SimplifiedChinese,
            _ => UiLanguage.Spanish
        };
        if (!fresh) w.Prefs.Theme = 1;
        App.Theme(w.Prefs.Theme, w.Prefs.Accent);
        var sw = Stopwatch.StartNew();
        var window = new MainWindow(w)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -3800,
            Top = 30,
            Width = 1340,
            Height = 862,
            ShowInTaskbar = false,
            ShowActivated = false
        };
        double ready = 0;
        if (args is ["--perf"] or ["--startup-classic"] or ["--startup-atelier"])
            window.ContentRendered += (_, _) => { if (ready == 0) ready = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds; };
        window.Show();
        void Wait(int delay = 130)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delay) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
            timer.Start(); Dispatcher.PushFrame(frame);
            window.UpdateLayout();
        }
        IEnumerable<Button> Buttons() => Descendants<Button>(window).Where(b => b.IsVisible && b.IsEnabled);
        static string Label(Button b) => AutomationProperties.GetName(b) is string s && s.Length > 0 ? s : b.Content as string ?? string.Join(" ", Descendants<TextBlock>(b).Select(t => t.Text));
        void Click(string name)
        {
            var b = Buttons().LastOrDefault(b => Label(b) == name) ?? throw new InvalidOperationException(name + " | " + string.Join(" / ", Buttons().Select(Label).Take(45)));
            b.BringIntoView(); b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait(180);
        }
        // The result dialog appears after applying. It leads to History, where the change can be undone.
        void OpenResultHistory(string? capture = null)
        {
            Button? History() => Buttons().FirstOrDefault(x => AutomationProperties.GetAutomationId(x) == "ResultHistory");
            for (int i = 0; i < 100 && History() == null; i++) Wait(80);
            var link = History() ?? throw new InvalidOperationException("Missing result dialog");
            if (capture != null) Snapshot(capture);
            link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait(400);
        }
        void Snapshot(string file)
        {
            Wait();
            var visual = (FrameworkElement)window.Content;
            foreach (var picture in Descendants<Image>(visual).Where(p => p.IsVisible && p.Source == null))
            {
                var point = picture.TranslatePoint(new Point(), visual);
                if (point.Y >= 0 && point.Y < visual.ActualHeight && point.X >= 0 && point.X < visual.ActualWidth)
                    throw new InvalidOperationException($"Missing thumbnail at {point} ({file})");
            }
            var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            File.WriteAllBytes(Path.Combine(output, file + ".png"), Painter.Png(bitmap));
            Console.WriteLine(file);
        }
        try
        {
            Wait(300);
            if (app.Windows.Count != 1 || app.Windows[0] != window || App.CurrentAccent != w.Prefs.Accent)
                throw new InvalidOperationException("The UI harness must use only its isolated window and theme.");
            if (args is ["--startup-classic"] or ["--startup-atelier"])
            {
                if (ready <= 0) throw new Exception("No first frame");
                Console.WriteLine(FormattableString.Invariant($"{args[0]} {ready:F2} {Process.GetCurrentProcess().WorkingSet64}"));
                return 0;
            }
            if (fresh)
            {
                if (w.OfferDesignUpdate || w.Prefs.WorkspaceLayout != 1 || !w.Prefs.StartAtHome ||
                    !w.Prefs.StudioFloating || w.Prefs.Accent != 6 || w.Prefs.Theme != 1) throw new Exception("First run");
                var suffix = args.Length == 2 ? "-" + args[1] : "";
                window.ShowDesignUpdate();
                Snapshot("design-home" + suffix);
                Click(w.Language == UiLanguage.SimplifiedChinese ? "打开工作室" : w.Tr("Abrir estudio", "Open studio"));
                Wait(260); Snapshot("design-studio" + suffix);
                Click(w.Tr("Biblioteca", "Library")); Wait(300); Snapshot("design-library" + suffix);
                return 0;
            }
            if (args is ["--upgrade-keep"])
            {
                window.ShowDesignUpdate(); Wait(250);
                Click("Mantener mi interfaz");
                var saved = new Workspace(w.Engine.History);
                if (saved.OfferDesignUpdate || saved.Prefs.WorkspaceLayout != 0 || saved.Prefs.StartAtHome)
                    throw new Exception("Keep current layout");
                window.ShowDesignUpdate();
                if (Buttons().Any(b => Label(b) == "Explorar Atelier")) throw new Exception("Repeated upgrade offer");
                return 0;
            }
            if (args is ["--upgrade-ui"])
            {
                foreach (var (language, close) in new[] {
                    (UiLanguage.English, "Close"), (UiLanguage.SimplifiedChinese, "关闭"), (UiLanguage.Spanish, "") })
                {
                    w.Prefs.Language = language;
                    window.RefreshAll(); Wait(320);
                    window.ShowDesignUpdate(); Wait(250);
                    Snapshot("upgrade-" + language);
                    if (close != "") Click(close);
                }
                Click("Explorar Atelier");
                var saved = new Workspace(w.Engine.History);
                if (saved.OfferDesignUpdate || saved.Prefs.WorkspaceLayout != 1 || !saved.Prefs.StartAtHome)
                    throw new Exception("Upgrade choice");
                Wait(300); Snapshot("upgrade-home");
                return 0;
            }
            if (args is ["--atelier"])
            {
                VerifyAtelier(window, w, Click, Wait, Snapshot);
                return 0;
            }
            if (args is ["--verify-accent"])
            {
                VerifyAccent(window, w, temp, Click, Wait, Label, Snapshot);
                return 0;
            }
            if (legacyUi || args is ["--verify-ui"])
            {
                VerifyUi(window, w, Click, Wait, Label, Snapshot);
                if (legacyUi) VerifyClassicUi(window, w, temp, Click, Wait, Label, Snapshot);
                return 0;
            }
            if (args is ["--perf"])
            {
                Perf.Run(w, window, () => Descendants<TextBox>(window).First(), temp, ready, Wait,
                    name => Buttons().First(b => Label(b) == name));
                return 0;
            }
            Console.WriteLine($"Ready incl. 300 ms settle {sw.ElapsedMilliseconds} ms. Working set {Process.GetCurrentProcess().WorkingSet64 / 1048576d:N1} MiB");
            if(args is ["--bench"]){Bench.Run(w,window,Descendants<TextBox>(window).First(),temp);return 0;}
            if (args is ["--motion"])
            {
                Console.WriteLine($"System animations {SystemParameters.ClientAreaAnimation} · high contrast {SystemParameters.HighContrast}");
                if (Motion.Allowed(false, false) || Motion.Allowed(true, true) || !Motion.Allowed(true, false) ||
                    Motion.Allowed(true, true, 1) || !Motion.Allowed(false, false, 1) || Motion.Allowed(true, false, 2))
                    throw new Exception("Motion accessibility");
                Click("Ajustes"); Click("Fluidas");
                if (Motion.Enabled == SystemParameters.HighContrast || new Workspace(w.Engine.History).Prefs.MotionMode != 1)
                    throw new Exception("Fluid preference");
                Snapshot("motion-settings");
                Click("Biblioteca");
                var probe = Buttons().First(b => Label(b) == "Fotos");
                Motion.Enter(probe);
                if (Motion.Enabled && probe.RenderTransform is not TranslateTransform { HasAnimatedProperties: true })
                    throw new Exception("No transition");
                Wait(260);
                if (probe.Opacity != 1 || probe.RenderTransform.Value.OffsetY != 0) throw new Exception("Unsettled animation");
                var times = new List<double>();
                var watch = Stopwatch.StartNew();
                void Render(object? sender, EventArgs e) => times.Add(watch.Elapsed.TotalMilliseconds);
                var actions = new[] { "Fotos", "Jardín", "Proyectos", "Música", "Aurora" };
                var buttons = actions.Select(name => Buttons().First(b => Label(b) == name)).ToArray();
                var costs = new List<double>();
                CompositionTarget.Rendering += Render;
                var start = Process.GetCurrentProcess().TotalProcessorTime;
                try
                {
                    for (int i = 0; i < 15; i++)
                    {
                        var button = buttons[i % buttons.Length];
                        long at = Stopwatch.GetTimestamp();
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        window.UpdateLayout();
                        costs.Add(Stopwatch.GetElapsedTime(at).TotalMilliseconds);
                        Wait(70);
                    }
                }
                finally { CompositionTarget.Rendering -= Render; }
                var cpu = Process.GetCurrentProcess().TotalProcessorTime - start;
                Wait(280);
                if (w.Current != Catalog.All[0]) throw new Exception("Selection lag");
                Console.WriteLine($"Motion enabled = {Motion.Enabled} · 15 changes · median UI handling {costs.Order().ElementAt(7):F2} ms · CPU {cpu.TotalMilliseconds:F0} ms");
                if (times.Count > 1)
                {
                    var intervals = times.Zip(times.Skip(1), (a, b) => b - a).Order().ToArray();
                    Console.WriteLine($"WPF Rendering events {times.Count} · median interval {intervals[intervals.Length/2]:F2} ms · p95 {intervals[(int)(.95 * intervals.Length)]:F2} ms (off-screen)");
                }
                Click("Rueda y paletas");
                var sliders = Descendants<Slider>(window).Where(x => x.IsVisible).ToArray();
                for (int i = 0; i < 40; i++) sliders[^3].Value = i * 6;
                Wait(210);
                Click("Cancelar");
                if (Descendants<HueWheel>(window).Any()) throw new Exception("Dismissal");
                Snapshot("motion");
                Click("Ajustes"); Click("Reducidas");
                if (Motion.Enabled || new Workspace(w.Engine.History).Prefs.MotionMode != 2)
                    throw new Exception("Reduced preference");
                Click("Biblioteca"); Click("Rueda y paletas"); Click("Cancelar");
                if (Descendants<HueWheel>(window).Any()) throw new Exception("Reduced dismissal");
                return 0;
            }
            void Studio03()
            {
                TextBox Input(string name) => Descendants<TextBox>(window).Last(t => t.ToolTip?.ToString() == name && t.IsVisible);
                void Until(Func<bool> ready)
                {
                    var timer = Stopwatch.StartNew();
                    while (!ready() && timer.ElapsedMilliseconds < 10000) Wait(120);
                    if (!ready()) throw new TimeoutException("v0.3.0 UI");
                }
                using var feed = new System.Net.Http.HttpClient(new UpdateScenario.Feed("v9.0.0", [1, 2, 3], "Prueba local de una versión disponible."));
                window.Checker = new UpdateChecker(feed);
                var updateRoot = Directory.CreateDirectory(Path.Combine(temp, "update-ui")).FullName;
                File.WriteAllText(Path.Combine(updateRoot, "Cromaleta.distribution"), "cromaleta-win-x64-v1");
                window.Delivery = new VersionStore(updateRoot, window.Checker);
                Click("Ajustes"); Click("Fluidas"); Click("Buscar ahora"); Wait();
                Snapshot("updates-lab");
                if (!Buttons().Any(b => Label(b).Contains("v9.0.0"))) throw new Exception("Missing in-app update alert");
                var confirmUpdate = Buttons().Single(b => Label(b).StartsWith("Actualizar a v9.0.0"));
                confirmUpdate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait();
                Click("Cancelar");
                if (Directory.Exists(Path.Combine(updateRoot, Installation.Versions))) throw new Exception("Premature update");
                using var secondFeed = new System.Net.Http.HttpClient(new UpdateScenario.Feed("v0.3.0", [1, 2, 3]));
                window.Checker = new UpdateChecker(secondFeed);
                Click("Buscar ahora"); Wait(); Snapshot("updates");
                if (Buttons().Any(b => Label(b).Contains("v9.0.0"))) throw new Exception("Stale alert");
                Click("Biblioteca");
                Click("Rueda y paletas");
                Input("HEX").Text = "#4D65CF"; Click("Generar");
                Snapshot("wheel");
                Input("Nombre de la paleta").Text = "Costa";
                Click("Guardar paleta"); Click("Usar color");
                if (w.Current.Color != "#4D65CF" || w.Prefs.Palettes.Single().Colors.Length != 5) throw new Exception("Wheel");
                Click("Sticker"); Click("Más símbolos"); Snapshot("symbols");
                Input("Buscar símbolo").Text = "arbol"; Wait(); Click("Árbol"); Click("Color");
                if (w.Current.Symbol != "tabler-tree") throw new Exception("Bilingual symbol selection");
                Click("Estudio de diseño"); Click("Silueta"); Click("Windows 11"); Wait(1800);
                Snapshot("models");
                if (w.Current.Shape != Shape.Native || w.Current.Paper) throw new Exception("Native model");
                Click("Comparar y ver tamaños"); Snapshot("native"); Click("Cerrar");
                Click("Base limpia de un color");
                if (w.Current.Positions[0].Visible || w.Current.Paper || w.Current.Fill != Fill.Solid) throw new Exception("Clean model");
                Click("Deshacer · Ctrl Z");
                var image = Path.Combine(temp, "sample.svg");
                File.WriteAllText(image, """<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10" fill="#7788FF"/></svg>""");
                window.Import(image);
                Wait();
                Click("Guardar en mi biblioteca"); Input("Nombre del icono").Text = "Planeta";
                Click("Guardar"); Wait(3100); Snapshot("personal");
                File.Delete(image);
                var restored = new Workspace(new Journal(w.Engine.History.Root));
                if (restored.Prefs.Personal.Single().Image == null || restored.Prefs.Palettes.Single().Name != "Costa")
                    throw new Exception("Asset persistence");
                Click("Biblioteca"); Click("Fotos"); Click("Mis iconos"); Click("Opciones"); Click("Usar solo la imagen");
                if (w.Current.Image == null || w.Current.Symbol != "camera" || w.Current.Positions[0].Visible) throw new Exception("Reuse");
                Click("Biblioteca"); Click("Fotos");
                if (w.Current.Image != null || w.Current.Positions[0].Visible || w.Current.Shape != Shape.CameraLens) throw new Exception("Stale design after selecting library item");
                string root = Directory.CreateDirectory(Path.Combine(temp, "Colecciones")).FullName;
                var a = Directory.CreateDirectory(Path.Combine(root, "Discos")).FullName;
                var b = Directory.CreateDirectory(Path.Combine(root, "Portadas")).FullName;
                window.AddFolders([root]); Wait();
                Click("Explorar árbol");
                var branch = Buttons().Single(b => Label(b) == "Marcar o quitar rama" && b.DataContext is Branch node && node.Target.Folder == root);
                branch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait(); Snapshot("tree");
                Click("Usar selección");
                if (w.Checked.Count != 3 || w.Recursive) throw new Exception("Tree");
                var checkFolder = Descendants<CheckBox>(window).Single(c => AutomationProperties.GetName(c) == a);
                void ToggleFolder(bool value)
                {
                    checkFolder.IsChecked = value;
                    checkFolder.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                    Wait(165);
                    if (w.Checked.Contains(a) != value || !Buttons().Any(b => Label(b) == $"{w.Checked.Count} carpetas"))
                        throw new Exception("Stale selection counter");
                }
                ToggleFolder(false); ToggleFolder(true);
                Click("Fijar el diseño actual");
                var visibleFolders = Descendants<Image>(window).Where(x => x.Width == 42 && x.IsVisible).ToArray();
                var icons = visibleFolders.Select(x => x.Source).ToArray();
                if (icons.Length != 3) throw new Exception("Missing folder preview");
                w.Edit(Catalog.All[0]); Wait(180);
                if (visibleFolders.Where((x, i) => ReferenceEquals(x.Source, icons[i])).Count() != 1)
                    throw new Exception("Pinned and shared preview");
                w.Step(false); Wait(180); Click("Usar diseño general");
                Click("Rueda y paletas"); Click("Repartir entre carpetas…");
                if (Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any()) throw new Exception("Preview wrote data");
                Until(() => Buttons().Any(x => Label(x) == "Aplicar a 3"));
                Snapshot("review");
                if (Descendants<ListBox>(window).SelectMany(l => Descendants<Image>(l)).Count(x => x.Source != null) < 3)
                    throw new Exception("Missing in review");
                Click("Aplicar a 3"); OpenResultHistory(); Until(() => Buttons().Any(x => Label(x) == "Revertir último lote (3)"));
                var first = w.Engine.History.List().Where(e => e.State == Phase.Applied).ToArray();
                if (first.Select(e => e.IconHash).Distinct().Count() != 3) throw new Exception("Palette cycle");
                Click("Biblioteca"); Click("Jardín"); Click("Mis carpetas"); Click("Cambiar tema global"); Click("Revisar carpetas");
                if (w.Engine.History.List().Count(e => e.State == Phase.Applied) != 3) throw new Exception("Premature global write");
                Click("Aplicar a 3"); OpenResultHistory(); Until(() => Buttons().Any(x => Label(x) == "Revertir último lote (3)"));
                var second = w.Engine.History.List().Where(e => e.State == Phase.Applied).Take(3).ToArray();
                if (second.Any(e => e.Symbol != "" || !e.Style.Contains("Jard") || e.Batch == first[0].Batch)) throw new Exception("Global theme");
                for (int i = 1; i >= 0; i--)
                {
                    Click("Revertir último lote (3)"); Click("Restaurar");
                    Until(() => w.Engine.History.List().Count(e => e.State == Phase.Applied) == 3 * i);
                    Wait();
                    if (i == 1 && first.Any(e => !File.ReadAllBytes(Path.Combine(e.Folder, "desktop.ini")).SequenceEqual(e.After)))
                        throw new Exception("Restore after theme change");
                }
                if (Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any()) throw new Exception("Tree cleanup");
                Click("Reglas inteligentes"); Click("Añadir reglas sugeridas"); Click("Añadir reglas");
                Click("Mis carpetas"); Click("Vaciar selección");
                var big = Directory.CreateDirectory(Path.Combine(temp, "Escala"));
                for (int i = 0; i < 1000; i++) big.CreateSubdirectory(i.ToString("D4"));
                window.AddFolders([big.FullName]); Wait();
                var elapsed = Stopwatch.StartNew();
                Click("Explorar árbol");
                Until(() => Descendants<ListBox>(window).Any(l => l.Items.Count == 1001));
                var tree = Descendants<ListBox>(window).Single(l => l.Items.Count == 1001);
                int rows = Descendants<ListBoxItem>(tree).Count();
                if (rows is 0 or > 70) throw new Exception("Tree virtualization");
                Console.WriteLine($"Tree 1,001 · {rows} rows materialized, including 180 ms UI settle {elapsed.ElapsedMilliseconds} ms");
                Input("Filtrar carpetas").Text = "0998"; Wait();
                if (tree.Items.Count != 1) throw new Exception("Tree search");
                Click("Cancelar");
                if (w.Checked.Count != 1 || !w.Checked.Contains(big.FullName)) throw new Exception("Tree cancellation");
                if (w.Prefs.Rules.Count < 22) throw new Exception("Suggested rules");
                Click("Ajustes"); Click("Claro"); Click("English"); Click("Library"); Click("Wheel & palettes");
                window.Width = 1024; window.Height = 690; Wait(); Snapshot("wheel-en"); Click("Use color");
                Click("Sticker"); Click("More symbols"); Input("Search symbols").Text = "avion"; Wait(); Click("Plane"); Click("Color");
                Click("Design studio"); Click("Shape"); Click("Notebook"); Snapshot("models-en");
                Console.WriteLine("OK · wheel, assets, tree, palette, global batch, two undos, suggested rules, EN / ES");
            }
            if (args is ["--v03"]) { Studio03(); return 0; }
            void Launch100()
            {
                // v1.0.0 launch capture: a multi-folder batch plus one moved folder that keeps its
                // Undo button, because the history follows the folder identity.
                window.Width = 1340; window.Height = 862; Wait(160);
                var batchRoot = Directory.CreateDirectory(Path.Combine(temp, "Lote v1.0.0")).FullName;
                var specs = new (string Name, string Design)[]
                {
                    ("Proyectos 2026", "Projects"), ("Fotos del viaje", "Instant Photo"), ("Facturas 2026", "Invoices"),
                    ("Música", "Music"), ("Viajes", "Boarding Pass"), ("Código", "Code")
                };
                var batch = Guid.NewGuid();
                var created = new List<Entry>();
                foreach (var (name, designName) in specs)
                {
                    var dir = Directory.CreateDirectory(Path.Combine(batchRoot, name)).FullName;
                    var style = Catalog.All.Single(d => d.English == designName);
                    created.Add(w.Engine.Apply(new Job(dir, style.Title(false), Painter.Ico(style), Symbol: style.Symbol), batch));
                }
                var movedEntry = created[2];
                var movedPath = movedEntry.Folder + " (movida)";
                Directory.Move(movedEntry.Folder, movedPath);
                if (w.Engine.CanRestoreAtOriginalLocation(movedEntry)) throw new Exception("Moved folder not detected");

                Click("Settings"); Click("Español"); Click("AMOLED"); Click("Historial"); Wait(240);
                var texts = Descendants<TextBlock>(window).Where(t => t.IsVisible).Select(t => t.Text).ToArray();
                if (!texts.Any(t => t.Contains("carpeta movida", StringComparison.Ordinal)))
                    throw new Exception("Missing Spanish moved-folder status");
                if (!Buttons().Any(b => Label(b) == "Revertir último lote (6)"))
                    throw new Exception("Missing batch undo action");
                var restoreButtons = Buttons().Count(b => Label(b) == "Restaurar");
                if (restoreButtons != 6) throw new Exception($"Expected 6 restore buttons for the moved batch, got {restoreButtons}");
                Snapshot("history-moved");

                Click("Ajustes"); Click("Claro"); Click("English"); Click("History"); Wait(220);
                var enTexts = Descendants<TextBlock>(window).Where(t => t.IsVisible).Select(t => t.Text).ToArray();
                if (!enTexts.Any(t => t.Contains("folder moved", StringComparison.Ordinal)))
                    throw new Exception("Missing English moved-folder status");
                if (Buttons().Count(b => Label(b) == "Restore") != 6)
                    throw new Exception("English restore count mismatch");
                Snapshot("history-moved-en");

                // The moved folder is restored where it is now.
                foreach (var entry in created) w.Engine.Undo(entry.Id);
                if (Directory.EnumerateFiles(batchRoot, "*", SearchOption.AllDirectories).Any()) throw new Exception("Launch batch restore leftovers");
                Directory.Delete(batchRoot, true);
                Console.WriteLine("OK · v1.0.0 moved-folder history state and batch undo capture");
            }
            void CheckWelcome(string action, string history)
            {
                var hint = Descendants<TextBlock>(window).Single(t => t.IsVisible &&
                    t.Text.Contains(action, StringComparison.Ordinal) && t.Text.Contains(history, StringComparison.Ordinal));
                if (!Buttons().Any(b => b.IsVisible && Label(b) == action) ||
                    !Buttons().Any(b => b.IsVisible && Label(b) == history) ||
                    hint.ActualHeight + 1 < hint.DesiredSize.Height)
                    throw new InvalidOperationException("The first-run hint must fit and name visible controls.");
            }
            if (args is ["--store"])
            {
                window.Width = 1440; window.Height = 900; Wait();
                void CaptureListing(string lang, string photo, string wheel, string use, string symbols, string close,
                    string studio, string shape, string settings, string dark, string library, string compare)
                {
                    Click(photo); Wait(450); Snapshot(lang + "-library");
                    Click(wheel); Snapshot(lang + "-wheel"); Click(use);
                    Click(lang == "zh" ? "贴纸" : "Sticker");
                    Click(symbols); Wait(480); Snapshot(lang + "-symbols"); Click(close);
                    Click(lang == "zh" ? "颜色" : "Color");
                    Click(settings); Click(dark); Click(studio); Click(shape); Wait(900); Snapshot(lang + "-studio");
                    Click(compare); Snapshot(lang + "-sizes"); Click(close);
                    Click(library); Wait(450); Snapshot(lang + "-dark");
                }
                Click("Ajustes"); Click("Claro"); Click("Biblioteca");
                CaptureListing("es", "Fotos", "Rueda y paletas", "Usar color", "Más símbolos", "Cerrar",
                    "Estudio de diseño", "Silueta", "Ajustes", "AMOLED", "Biblioteca", "Comparar y ver tamaños");
                Click("Ajustes"); Click("Claro"); Click("English"); Click("Library");
                CaptureListing("en", "Photos", "Wheel & palettes", "Use color", "More symbols", "Close",
                    "Design studio", "Shape", "Settings", "AMOLED", "Library", "Compare and view sizes");
                Click("Settings"); Click("Light"); Click("简体中文"); Click("图标库");
                CaptureListing("zh", "照片", "色轮与调色板", "使用此颜色", "更多符号", "关闭",
                    "设计工作室", "造型", "设置", "AMOLED", "图标库", "查看并对比尺寸");
                return 0;
            }
            void CheckChinese()
            {
                LanguageChecks.Run();
                Click("Settings"); Click("简体中文"); Click("图标库");
                CheckWelcome("选择要应用的文件夹", "历史记录");
                if (new Workspace(w.Engine.History).Language != UiLanguage.SimplifiedChinese)
                    throw new InvalidOperationException("Chinese language preference was not saved.");
                var search = Descendants<TextBox>(window).Single(t => t.IsVisible && t.ToolTip as string == "搜索设计");
                search.Text = "计算器"; Wait();
                if (!Buttons().Any(b => Label(b) == "计算器") || Buttons().Any(b => Label(b) == "照片"))
                    throw new InvalidOperationException("Chinese gallery filter");
                search.Clear(); Wait();
                if (!Buttons().Any(b => Label(b) == "社区设计包")) throw new InvalidOperationException("Chinese community packs");
                Snapshot("library-zh");
                Click("贴纸"); Click("更多符号");
                var symbols = Descendants<TextBox>(window).Single(t => t.IsVisible && t.ToolTip as string == "搜索符号");
                symbols.Text = "相机"; Wait();
                if (!Buttons().Any(b => Label(b) == "相机")) throw new InvalidOperationException("Chinese symbol search");
                Click("关闭"); Click("颜色");
                Click("设置"); Click("AMOLED"); Click("图标库"); Snapshot("dark-zh");
                Click("设置"); Click("浅色"); Click("English"); Click("Library");
                if (new Workspace(w.Engine.History).Language != UiLanguage.English)
                    throw new InvalidOperationException("Switching back to English failed.");
            }
            if (args is ["--zh"])
            {
                Click("Ajustes"); Click("Claro"); Click("English"); Click("Library");
                CheckChinese();
                return 0;
            }
            Snapshot("library");
            CheckWelcome("Elegir carpeta para aplicar", "Historial");
            Console.WriteLine($"Private memory {Process.GetCurrentProcess().PrivateMemorySize64 / 1048576d:N1} MiB");
            Click("Fotos"); Snapshot("photo");
            Click("Jardín"); Snapshot("garden"); Click("Fotos");
            Click("Estudio de diseño"); Snapshot("editor");
            var angle = Descendants<Slider>(window).First();
            angle.Value = 164; Wait(); Snapshot("angle");
            if (w.Current.Angle != 164) throw new Exception("Angle");
            Click("Deshacer · Ctrl Z");
            if (w.Current.Angle != 75) throw new Exception("Edit undo");
            Click("Rehacer · Ctrl Y");
            Click("Cristal"); Snapshot("glass");
            Click("Silueta"); Click("Añadir forma al panel");
            if (w.Current.Stamps.Length != 1) throw new Exception("Shape");
            Click("Posterior"); Click("Añadir forma al panel");
            if (w.Current.Stamps.Length != 2 || !w.Current.Stamps[1].Rear) throw new Exception("Back panel");
            Click("Deshacer · Ctrl Z"); Click("Deshacer · Ctrl Z");
            Click("Capas"); Snapshot("layers");
            var x = Descendants<Slider>(window).First();
            x.Value = 40; Wait(); Snapshot("moved");
            if (w.Current.Positions[0].X != 40) throw new Exception("Layer position");
            Click("Biblioteca");
            Click("Lista"); Snapshot("list"); Click("Cuadrícula");
            Click("Fotos"); Click("Ajustes"); Click("Claro"); Click("Biblioteca"); Snapshot("light");
            Click("Ajustes"); Click("English"); Click("Library");
            window.Width = 1024; window.Height = 690; Wait(); Snapshot("small");
            CheckWelcome("Choose folder to apply", "History");
            CheckChinese();
            Click("Got it");
            if (!new Workspace(new Journal(w.Engine.History.Root)).Prefs.Welcomed ||
                Buttons().Any(b => Label(b) == "Got it"))
                throw new InvalidOperationException("Welcome dismissal was not saved.");
            window.Width = 1340; window.Height = 862;
            Click("Settings"); Click("Español"); Click("AMOLED"); Click("Biblioteca"); Click("Aurora");
            Click("Guardar preset · Ctrl S"); Click("Guardar");
            if (w.Prefs.Presets.Count != 1) throw new Exception("Save preset");
            Wait(3100);
            string target = Directory.CreateDirectory(Path.Combine(temp, "Órbita")).FullName;
            var before = Painter.Png(ShellIcon.Read(target));
            window.AddFolders([target]);
            Wait(); Click("Aplicar cambios"); Wait(400); Click("Aplicar a 1"); OpenResultHistory("result"); Wait(300);
            if (w.Engine.History.List().Single().State != Phase.Applied || Painter.Png(ShellIcon.Read(target)).SequenceEqual(before)) throw new Exception("Apply did not reach Explorer");
            Click("Restaurar"); Click("Restaurar"); Wait(900);
            if (w.Engine.History.List().Single().State != Phase.Restored || Directory.EnumerateFiles(target).Any() || !Painter.Png(ShellIcon.Read(target)).SequenceEqual(before)) throw new Exception("Restore mismatch");
            Console.WriteLine("OK · UI → shell → restore");
            Click("Reglas inteligentes");
            Descendants<TextBox>(window).First(t => t.ToolTip?.ToString() == "Valor").Text = "Órbita";
            Click("Añadir con diseño actual"); Click("Previsualizar reglas"); Wait(380); Click("Aplicar a 1"); OpenResultHistory(); Wait(300);
            if (w.Engine.History.List().First().State != Phase.Applied) throw new Exception("Rules");
            Click("Restaurar"); Click("Restaurar"); Wait(650);
            if (Directory.GetFiles(target).Length != 0) throw new Exception("Rule undo");
            var restored = new Workspace(new Journal(w.Engine.History.Root));
            if (restored.Prefs.Rules.Count != 1 || restored.Prefs.Presets.Count != 1) throw new Exception("Preferences");
            Console.WriteLine("OK · smart rules, presets, persistence");
            // Verify UpdateChecker SemVer & URL safety offline
            if (!UpdateChecker.IsNewerVersion("0.2.0", "v0.3.0") || UpdateChecker.IsNewerVersion("0.2.0", "v0.2.0") || UpdateChecker.IsNewerVersion("0.2.0", "v0.1.9"))
                throw new Exception("UpdateChecker semver");
            var parsed = UpdateChecker.ParseRelease("""{"tag_name":"v0.3.0","name":"Cromaleta 0.3.0","html_url":"https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.0","body":"Notes","draft":false,"prerelease":false,"assets":[]}""", "0.2.0");
            if (!parsed.IsNewer || parsed.Tag != "v0.3.0") throw new Exception("UpdateChecker parse");
            try
            {
                UpdateChecker.ParseRelease("""{"tag_name":"v0.3.0","html_url":"https://evil.example/release"}""", "0.2.0");
                throw new Exception("UpdateChecker accepted foreign URL");
            }
            catch (InvalidDataException) { }
            // Verify Explorer Simulator preview modal
            Click("Comparar y ver tamaños"); Snapshot("preview"); Click("Cerrar");
            // Verify Auto-covers + Quick Paint on a temp cover folder
            string coverDir = Directory.CreateDirectory(Path.Combine(temp, "Película")).FullName;
            File.WriteAllBytes(Path.Combine(coverDir, "cover.png"), Painter.Png(Painter.Draw(Catalog.All[2], 128)));
            var quick = new QuickWindow(w, coverDir, null, false) { Left = -3800, Top = 30, ShowInTaskbar = false, ShowActivated = false };
            quick.Show(); Wait(180);
            var qvis = (FrameworkElement)quick.Content;
            var qbmp = new RenderTargetBitmap((int)qvis.ActualWidth, (int)qvis.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            qbmp.Render(qvis);
            File.WriteAllBytes(Path.Combine(output, "quick.png"), Painter.Png(qbmp));
            quick.Close();
            // Verify NewFolderWindow (--new) visual capture
            var newWin = new NewFolderWindow(w, temp, null, null, false) { Left = -3800, Top = 30, ShowInTaskbar = false, ShowActivated = false };
            newWin.Show(); Wait(180);
            var nvis = (FrameworkElement)newWin.Content;
            var nbmp = new RenderTargetBitmap((int)nvis.ActualWidth, (int)nvis.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            nbmp.Render(nvis);
            File.WriteAllBytes(Path.Combine(output, "new-folder.png"), Painter.Png(nbmp));
            newWin.Close();
            Console.WriteLine("OK · Explorer simulator, Quick Paint, New Styled Folder, updater safety");
            var group = Directory.CreateDirectory(Path.Combine(temp, "Batch"));
            for (int i = 0; i < 50; i++) Directory.CreateDirectory(Path.Combine(group.FullName, i.ToString("D2")));
            var icon = Painter.Ico(Catalog.All[0]);
            var jobs = Directory.GetDirectories(group.FullName).Select(p => new Job(p, "Aurora", icon)).ToList();
            sw.Restart();
            var results = w.Engine.ApplyAsync(jobs, null, CancellationToken.None).GetAwaiter().GetResult();
            Console.WriteLine($"Apply {results.Count(r => r.Error == null)}/50 in {sw.ElapsedMilliseconds} ms (ICO precomputed)");
            sw.Restart();
            foreach (var r in results) w.Engine.Undo(r.Record!.Id);
            Console.WriteLine($"Undo 50 in {sw.ElapsedMilliseconds} ms");
            if (Directory.GetFiles(group.FullName, "*", SearchOption.AllDirectories).Length != 0) throw new Exception("Batch artifacts");
            Click("Mis carpetas"); Click("Vaciar selección"); Click("Biblioteca");
            // Verify v0.4 Studio Floating, Super Dock, and Studio Themes
            Click("Fotos · Polaroid");
            Click("Modo compacto (Studio Floating) · Ctrl B");
            if (!w.Prefs.StudioFloating) throw new Exception("StudioFloating toggle");
            Snapshot("floating");
            Click("Super Dock flotante");
            if (!w.Prefs.SuperDock) throw new Exception("SuperDock toggle");
            Snapshot("superdock");
            Click("Super Dock flotante");
            Click("Modo compacto (Studio Floating) · Ctrl B");
            Click("Ajustes"); Click("Arena Nirela"); Click("Biblioteca");
            if (w.Prefs.Theme != 3) throw new Exception("Arena theme");
            Snapshot("arena");
            Click("Ajustes"); Click("AMOLED"); Click("Biblioteca");
            Studio03();
            Launch100();
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Snapshot("failure"); return 1; }
        finally { window.Close(); app.Shutdown(); }
    }
}
