using Studio.App;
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

internal static class Program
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
        Console.OutputEncoding = Encoding.UTF8;
        if (Environment.GetEnvironmentVariable("CROMALETA_BENCH_GPU") != "1") RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new App(); app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        // Keep all user data separate from a real installation.
        var temp = Directory.CreateTempSubdirectory("Cromaleta-UI-").FullName;
        var output = Path.GetFullPath("artifacts/qa");
        Directory.CreateDirectory(output);
        var w = new Workspace(new Journal(Path.Combine(temp, "state")));
        w.Prefs.English = false; w.Prefs.Theme = 1; App.Theme(1);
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
            Console.WriteLine($"Ready incl. 300 ms settle {sw.ElapsedMilliseconds} ms. Working set {Process.GetCurrentProcess().WorkingSet64 / 1048576d:N1} MiB");
            if(args is ["--bench"]){Bench.Run(w,window,Descendants<TextBox>(window).First(),temp);return 0;}
            Snapshot("library");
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
            window.Width = 1340; window.Height = 862;
            Click("Settings"); Click("Español"); Click("Oscuro"); Click("Biblioteca"); Click("Aurora");
            Click("Guardar preset · Ctrl S"); Click("Guardar");
            if (w.Prefs.Presets.Count != 1) throw new Exception("Save preset");
            Wait(3100);
            string target = Directory.CreateDirectory(Path.Combine(temp, "Órbita")).FullName;
            var before = Painter.Png(ShellIcon.Read(target));
            window.AddFolders([target]);
            Wait(); Click("Aplicar cambios"); Wait(400); Click("Aplicar a 1"); Wait(900);
            if (w.Engine.History.List().Single().State != Phase.Applied || Painter.Png(ShellIcon.Read(target)).SequenceEqual(before)) throw new Exception("Apply did not reach Explorer");
            Click("Restaurar"); Click("Restaurar"); Wait(900);
            if (w.Engine.History.List().Single().State != Phase.Restored || Directory.EnumerateFiles(target).Any() || !Painter.Png(ShellIcon.Read(target)).SequenceEqual(before)) throw new Exception("Restore mismatch");
            Console.WriteLine("OK · UI → shell → restore");
            Click("Reglas inteligentes");
            Descendants<TextBox>(window).First(t => t.ToolTip?.ToString() == "Valor").Text = "Órbita";
            Click("Añadir con diseño actual"); Click("Previsualizar reglas"); Wait(380); Click("Aplicar a 1"); Wait(700);
            if (w.Engine.History.List().First().State != Phase.Applied) throw new Exception("Rules");
            Click("Restaurar"); Click("Restaurar"); Wait(650);
            if (Directory.GetFiles(target).Length != 0) throw new Exception("Rule undo");
            var restored = new Workspace(new Journal(w.Engine.History.Root));
            if (restored.Prefs.Rules.Count != 1 || restored.Prefs.Presets.Count != 1) throw new Exception("Preferences");
            Console.WriteLine("OK · smart rules, presets, persistence");
            // Verify UpdateChecker SemVer & URL safety offline
            if (!UpdateChecker.IsNewerVersion("0.2.0", "v0.3.0") || UpdateChecker.IsNewerVersion("0.2.0", "v0.2.0") || UpdateChecker.IsNewerVersion("0.2.0", "v0.1.9"))
                throw new Exception("UpdateChecker semver");
            var parsed = UpdateChecker.ParseRelease("""{"tag_name":"v0.3.0","name":"Cromaleta 0.3.0","html_url":"https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.0","body":"Notes"}""", "sleepyyhctrr/cromaleta", "0.2.0");
            if (!parsed.IsNewer || parsed.Tag != "v0.3.0") throw new Exception("UpdateChecker parse");
            try
            {
                UpdateChecker.ParseRelease("""{"tag_name":"v0.3.0","html_url":"https://evil.example/release"}""", "sleepyyhctrr/cromaleta", "0.2.0");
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
            Console.WriteLine("OK · Explorer simulator, Quick Paint, updater safety");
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
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Snapshot("failure"); return 1; }
        finally { window.Close(); app.Shutdown(); }
    }
}
