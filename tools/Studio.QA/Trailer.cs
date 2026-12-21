using Studio.App;
using Studio.Art;
using Studio.Core;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

/// <summary>
/// Records real WPF interaction clips (frames + timeline events) and high-resolution stills
/// for the Cromaleta trailer and press screenshots. Everything runs off-screen against a
/// throw-away workspace; folders live under a clean demo root (e.g. a temporary subst drive).
/// </summary>
internal sealed class MediaSession
{
    sealed record FrameInfo(double t, string f);
    sealed record TimelineEvent(double t, string type, double x = 0, double y = 0, double x2 = 0, double y2 = 0, double dur = 0, string? name = null);
    sealed class ClipData
    {
        public string clip { get; set; } = "";
        public string lang { get; set; } = "";
        public int width { get; set; }
        public int height { get; set; }
        public double fps { get; set; }
        public double duration { get; set; }
        public List<FrameInfo> frames { get; set; } = [];
        public List<TimelineEvent> events { get; set; } = [];
    }

    sealed class Recorder
    {
        sealed record FrameItem(int Index, double T, BitmapSource Bmp);
        readonly Func<FrameworkElement> visual;
        readonly string captureRoot;
        readonly string lang;
        readonly double fps;
        DispatcherTimer? timer;
        readonly Stopwatch clock = new();
        BlockingCollection<FrameItem>? queue;
        Task? writer;
        ClipData? data;
        double lastCapture;
        readonly List<FrameInfo> frames = [];
        string clipDir = "";

        public Recorder(string captureRoot, string lang, Func<FrameworkElement> visual, double fps = 30)
        {
            this.captureRoot = captureRoot; this.lang = lang; this.visual = visual; this.fps = fps;
        }

        public FrameworkElement Visual => visual();
        public double Now => clock.Elapsed.TotalMilliseconds;
        public ClipData? Data => data;

        public void Begin(string clip)
        {
            clipDir = Path.Combine(captureRoot, "capture", lang, clip);
            if (Path.Exists(clipDir)) throw new IOException("Choose a fresh capture directory");
            Directory.CreateDirectory(Path.Combine(clipDir, "frames"));
            data = new ClipData { clip = clip, lang = lang, fps = fps };
            frames.Clear();
            queue = new BlockingCollection<FrameItem>(96);
            writer = Task.Run(() =>
            {
                foreach (var item in queue.GetConsumingEnumerable())
                {
                    var path = Path.Combine(clipDir, "frames", $"f_{item.Index:D5}.jpg");
                    using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
                    var enc = new JpegBitmapEncoder { QualityLevel = 95 };
                    enc.Frames.Add(BitmapFrame.Create(item.Bmp));
                    enc.Save(fs);
                }
            });
            lastCapture = -1000;
            clock.Restart();
            timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(8) };
            timer.Tick += Tick;
            timer.Start();
        }

        void Tick(object? sender, EventArgs e)
        {
            if (data == null || queue == null) return;
            double t = clock.Elapsed.TotalMilliseconds;
            if (t - lastCapture < 1000.0 / fps) return;
            lastCapture = t;
            var vis = visual();
            int w = (int)Math.Round(vis.ActualWidth), h = (int)Math.Round(vis.ActualHeight);
            if (w < 8 || h < 8) return;
            if (data.width == 0) { data.width = w; data.height = h; }
            if (w != data.width || h != data.height) return;
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(vis);
            bmp.Freeze();
            int idx = frames.Count;
            frames.Add(new FrameInfo(t, $"frames/f_{idx:D5}.jpg"));
            queue.Add(new FrameItem(idx, t, bmp));
        }

        public void End()
        {
            if (data == null) return;
            timer?.Stop();
            if (timer != null) timer.Tick -= Tick;
            timer = null;
            clock.Stop();
            data.duration = clock.Elapsed.TotalMilliseconds;
            data.frames = [.. frames];
            queue?.CompleteAdding();
            try { writer?.Wait(); } catch { }
            queue?.Dispose();
            queue = null; writer = null;
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = false });
            File.WriteAllText(Path.Combine(clipDir, "timeline.json"), json);
            Console.WriteLine($"clip {data.clip}: {frames.Count} frames, {data.duration / 1000.0:F1}s, {data.events.Count} events");
            data = null;
        }

        public void Add(TimelineEvent ev) { data?.events.Add(ev); }
        public void Move(double x, double y, double dur) => Add(new TimelineEvent(Now, "move", x: x, y: y, dur: dur));
        public void Click(double x, double y) => Add(new TimelineEvent(Now, "click", x: x, y: y));
        public void Drag(double x, double y, double x2, double y2, double dur) => Add(new TimelineEvent(Now, "drag", x: x, y: y, x2: x2, y2: y2, dur: dur));
        public void Mark(string name, double x = 0, double y = 0) => Add(new TimelineEvent(Now, "mark", x: x, y: y, name: name));
    }

    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T match) yield return match;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var d in Descendants<T>(VisualTreeHelper.GetChild(root, i))) yield return d;
    }

    static IEnumerable<DependencyObject> Ancestors(DependencyObject node)
    {
        for (var p = VisualTreeHelper.GetParent(node); p != null; p = VisualTreeHelper.GetParent(p)) yield return p;
    }

    readonly string lang, captureRoot, stillDir;
    readonly bool en;
    readonly Window window;
    readonly Workspace vm;
    readonly Recorder rec;
    readonly List<string> marks = [];

    MediaSession(Window window, Workspace vm, string captureRoot, string lang)
    {
        this.window = window; this.vm = vm; this.lang = lang; this.en = lang == "en";
        this.captureRoot = captureRoot; this.stillDir = Path.Combine(captureRoot, "capture", lang, "stills");
        Directory.CreateDirectory(stillDir);
        rec = new Recorder(captureRoot, lang, () => (FrameworkElement)window.Content);
    }

    static string L(bool en, string es, string enText) => en ? enText : es;
    string Page(int index) => index switch
    {
        0 => en ? "Home" : "Inicio",
        1 => en ? "My folders" : "Mis carpetas",
        2 => en ? "Library" : "Biblioteca",
        3 => en ? "Design studio" : "Estudio de diseño",
        4 => "Presets",
        5 => en ? "Smart rules" : "Reglas inteligentes",
        6 => en ? "History" : "Historial",
        7 => en ? "Settings" : "Ajustes",
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
    void Pump(int ms = 120)
    {
        if (ms <= 0) return;
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start(); Dispatcher.PushFrame(frame);
        window.UpdateLayout();
    }
    void Until(Func<bool> ready, int timeoutMs = 15000)
    {
        var sw = Stopwatch.StartNew();
        while (!ready() && sw.ElapsedMilliseconds < timeoutMs) Pump(100);
        if (!ready()) throw new TimeoutException("media: condition timed out");
    }
    FrameworkElement Root => (FrameworkElement)window.Content;
    IEnumerable<Button> Buttons() => Descendants<Button>(Root).Where(b => b.IsVisible && b.IsEnabled);
    static string Label(Button b) => AutomationProperties.GetName(b) is string s && s.Length > 0 ? s : b.Content as string ?? string.Join(" ", Descendants<TextBlock>(b).Select(t => t.Text));
    Button FindButton(string label) => Buttons().LastOrDefault(b => Label(b) == label)
        ?? throw new InvalidOperationException($"button '{label}' | " + string.Join(" / ", Buttons().Select(Label).Take(60)));
    Point CenterOf(FrameworkElement el)
    {
        var root = Root;
        var p = el.TranslatePoint(new Point(el.ActualWidth / 2, el.ActualHeight / 2), root);
        return p;
    }
    void MoveCursorTo(FrameworkElement el, int dur = 380)
    {
        el.BringIntoView(); Pump(40);
        var p = CenterOf(el);
        rec.Move(p.X, p.Y, dur); Pump(dur);
    }
    void ClickElement(FrameworkElement el, Action act, int moveMs = 380, int postMs = 220)
    {
        MoveCursorTo(el, moveMs);
        var p = CenterOf(el);
        rec.Click(p.X, p.Y);
        act();
        Pump(postMs);
    }
    void ClickButton(string label, int moveMs = 380, int postMs = 220)
    {
        var b = FindButton(label);
        ClickElement(b, () => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), moveMs, postMs);
    }
    void Mark(string name)
    {
        marks.Add(name);
        rec.Mark(name);
    }
    private static string demoPath = "";

    internal static void CreateDemoDirectory(string directory)
    {
        demoPath = Path.GetFullPath(directory);
        if (!demoPath.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) || Path.Exists(demoPath))
            throw new IOException("Use a new demo folder under the temporary directory");
        Directory.CreateDirectory(demoPath);
    }

    // Only the rendered captions use a short path. All file operations use real disposable folders.
    private static void ShortenDemoPaths(FrameworkElement element)
    {
        foreach (var label in Descendants<TextBlock>(element).ToArray())
        {
            if (label.Text.Contains(demoPath, StringComparison.OrdinalIgnoreCase))
                label.Text = label.Text.Replace(demoPath, "…", StringComparison.OrdinalIgnoreCase);
        }
        element.UpdateLayout();
    }

    void Snap(string name)
    {
        Pump(140);
        var root = Root;
        ShortenDemoPaths(root);
        var bitmap = new RenderTargetBitmap((int)Math.Round(root.ActualWidth), (int)Math.Round(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        File.WriteAllBytes(Path.Combine(stillDir, name + ".png"), Painter.Png(bitmap));
        Console.WriteLine("still " + name);
    }
    static void SnapElement(FrameworkElement el, string file, double scale = 1.0)
    {
        ShortenDemoPaths(el);
        int w = (int)Math.Round(el.ActualWidth), h = (int)Math.Round(el.ActualHeight);
        RenderTargetBitmap bitmap;
        if (scale == 1.0)
        {
            bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(el);
        }
        else
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var brush = new VisualBrush(el) { Stretch = Stretch.Fill, Viewbox = new Rect(0, 0, w, h), ViewboxUnits = BrushMappingMode.Absolute };
                dc.DrawRectangle(brush, null, new Rect(0, 0, w, h));
            }
            bitmap = new RenderTargetBitmap((int)Math.Round(w * scale), (int)Math.Round(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(dv);
        }
        File.WriteAllBytes(file, Painter.Png(bitmap));
    }
    static Design DesignByEnglish(string english) => Catalog.All.First(d => d.English == english);
    static ScrollViewer GalleryScroll(FrameworkElement root)
    {
        var panel = Descendants<Panel>(root).First(p => p.Children.Count >= 60);
        return Ancestors(panel).OfType<ScrollViewer>().First();
    }
    void PrewarmGallery()
    {
        var scroll = GalleryScroll(Root);
        var max = scroll.ScrollableHeight;
        for (int i = 0; i <= 12; i++)
        {
            scroll.ScrollToVerticalOffset(max * i / 12.0);
            Pump(160);
        }
        scroll.ScrollToTop();
        Pump(300);
    }
    void ScrollGalleryToBottom(int durationMs = 2600, int steps = 64)
    {
        var scroll = GalleryScroll(Root);
        var max = scroll.ScrollableHeight;
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            double ease = t < .5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
            scroll.ScrollToVerticalOffset(max * ease);
            Pump(Math.Max(1, durationMs / steps));
        }
        Pump(200);
    }
    void Search(string text)
    {
        var box = Descendants<TextBox>(Root).First(t => t.IsVisible && t.ToolTip?.ToString() == L(en, "Buscar diseños", "Search designs"));
        ClickElement(box, () => { box.Focus(); box.SelectAll(); }, 340, 120);
        box.Text = text;
        Pump(420);
    }
    void ClearSearch()
    {
        var box = Descendants<TextBox>(Root).First(t => t.IsVisible && t.ToolTip?.ToString() == L(en, "Buscar diseños", "Search designs"));
        box.Text = "";
        Pump(300);
    }
    void DragSlider(Slider slider, double from, double to, double durationMs = 850)
    {
        double min = slider.Minimum, max = slider.Maximum;
        var origin = slider.TranslatePoint(new Point(0, 0), Root);
        double w = Math.Max(10, slider.ActualWidth - 16);
        Point P(double v) => new(origin.X + 8 + w * Math.Clamp((v - min) / (max - min), 0, 1), origin.Y + slider.ActualHeight / 2);
        var p0 = P(from); var p1 = P(to);
        rec.Move(p0.X, p0.Y, 380); Pump(380);
        rec.Drag(p0.X, p0.Y, p1.X, p1.Y, durationMs);
        int steps = Math.Max(12, (int)(durationMs / 34));
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            double ease = t < .5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
            slider.Value = Math.Round(from + (to - from) * ease);
            Pump(Math.Max(1, (int)(durationMs / steps)));
        }
        Pump(180);
    }

    public static int Run(string outDir, string lang, string demoRoot)
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new App { Hosted = true }; app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var captureRoot = Path.GetFullPath(outDir);
        var stateRoot = Directory.CreateTempSubdirectory("Cromaleta-Media-").FullName;
        MediaSession.CreateDemoDirectory(demoRoot);
        bool en = lang == "en";
        string Ls(string es, string enText) => en ? enText : es;

        var vm = new Workspace(new Journal(Path.Combine(stateRoot, "state")));
        vm.Prefs.WorkspaceLayout = 0; vm.Prefs.StartAtHome = vm.Prefs.StudioFloating = false; vm.Prefs.Accent = 0;
        vm.Prefs.Language = en ? UiLanguage.English : UiLanguage.Spanish; vm.Prefs.Theme = 1; vm.Prefs.Welcomed = true;
        App.Theme(1);
        var window = new MainWindow(vm)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -3800, Top = 30, Width = 1600, Height = 900,
            ShowInTaskbar = false, ShowActivated = false
        };
        window.Show();
        var s = new MediaSession(window, vm, captureRoot, lang);
        var sw = Stopwatch.StartNew();
        try
        {
            s.Pump(500);
            Console.WriteLine($"media {lang}: window {s.Root.ActualWidth}x{s.Root.ActualHeight} ready in {sw.ElapsedMilliseconds} ms");

            // ---- prepare a realistic staging folder set under the clean demo root ----
            // 1. One previously styled folder that has been moved, so History shows the grey manual-restore row.
            var movedName = Ls("Facturas 2026", "Invoices 2026");
            var movedDir = Directory.CreateDirectory(Path.Combine(demoRoot, movedName)).FullName;
            var billing = DesignByEnglish("Billing");
            vm.Engine.Apply(new Job(movedDir, billing.Title(en), Painter.Ico(billing), Symbol: billing.Symbol), Guid.NewGuid());
            Directory.Move(movedDir, movedDir + Ls(" (movida)", " (moved)"));

            // 2. Six live folders with distinct pinned designs for the batch demo.
            var specs = new (string Name, string Design)[]
            {
                (Ls("Proyectos 2026", "Projects 2026"), "Code"), (Ls("Fotos del viaje", "Trip photos"), "Instant Photo"), (Ls("Recetas", "Recipes"), "Kitchen"),
                (Ls("Apuntes", "Notes"), "Tasks"), (Ls("Música", "Music"), "Music"), (Ls("Viajes", "Travel"), "Boarding Pass")
            };
            var batchDirs = new List<string>();
            foreach (var (name, designName) in specs)
            {
                var dir = Directory.CreateDirectory(Path.Combine(demoRoot, name)).FullName;
                batchDirs.Add(dir);
                vm.Assigned[dir] = DesignByEnglish(designName);
            }
            window.AddFolders(batchDirs);
            s.Pump(450);
            s.ClickButton(Ls("Biblioteca", "Library"), 260, 520);
            s.Pump(500);
            s.PrewarmGallery();
            s.Pump(350);

            // ================= CLIP 1: library -> studio -> folders -> review -> history =================
            s.rec.Begin("app1");
            s.Pump(420);
            s.Mark("start");
            s.Pump(520);

            s.ScrollGalleryToBottom(2700, 68);
            s.Pump(420);
            s.Mark("libraryBottom");
            s.Pump(380);

            var autumn = DesignByEnglish("Holiday");
            s.ClickButton(autumn.Title(en), 520, 520);
            s.Pump(420);
            s.Mark("autumnSelected");
            s.Snap("19-library-new-collections");
            s.Pump(300);

            s.ClickButton(s.Page(3), 460, 640);
            s.Pump(450);
            s.Mark("studio");
            s.Pump(350);

            var angleLabel = Ls("Ángulo (°)", "Angle (°)");
            var angleSlider = Descendants<Slider>(s.Root).FirstOrDefault(x => x.IsVisible && AutomationProperties.GetName(x) == angleLabel)
                ?? throw new InvalidOperationException("angle slider missing");
            s.DragSlider(angleSlider, 75, 148, 900);
            s.Pump(260);
            s.Mark("angleChanged");
            s.Pump(260);

            s.ClickButton(Ls("Rueda y paletas", "Wheel & palettes"), 430, 540);
            s.Pump(380);
            s.Mark("paletteOpen");
            s.Pump(380);

            var hex = Descendants<TextBox>(s.Root).FirstOrDefault(t => t.IsVisible && t.ToolTip?.ToString() == "HEX")
                ?? throw new InvalidOperationException("HEX field missing");
            s.ClickElement(hex, () => { hex.Focus(); hex.SelectAll(); hex.Text = "#E8543F"; }, 420, 760);
            s.Mark("hexTyped");
            s.Pump(360);
            s.ClickButton(Ls("Usar color", "Use color"), 420, 580);
            s.Pump(380);
            s.Mark("paletteApplied");
            s.Pump(250);

            s.ClickButton(Ls("Cristal", "Glass"), 400, 520);
            s.Pump(320);
            s.Mark("finishGlass");
            s.Pump(260);

            s.ClickButton(s.Page(1), 460, 700);
            s.Pump(480);
            s.Mark("folders");
            s.Pump(480);

            var applyLabel = Ls("Aplicar cambios", "Apply changes");
            s.ClickButton(applyLabel, 430, 460);
            s.Until(() => s.Buttons().Any(b => Label(b) == Ls("Aplicar a 6", "Apply to 6")));
            s.Pump(360);
            s.Mark("review");
            s.Snap("07-review-changes");
            s.Pump(720);
            s.ClickButton(Ls("Aplicar a 6", "Apply to 6"), 380, 520);
            s.Until(() => vm.Engine.History.List().Count(e => e.State == Phase.Applied) >= 7);
            s.Pump(780);
            s.Mark("applied");
            s.Pump(320);

            s.ClickButton(s.Page(6), 460, 720);
            s.Pump(560);
            s.Mark("history");
            s.Pump(480);
            s.Snap("08-history-applied");
            s.Pump(360);

            var batchLabel = Ls("Revertir último lote (6)", "Undo last batch (6)");
            s.ClickButton(batchLabel, 460, 520);
            s.Pump(560);
            s.Mark("restoreConfirm");
            s.Pump(280);
            s.ClickButton(Ls("Restaurar", "Restore"), 350, 520);
            s.Until(() => vm.Engine.History.List().Count(e => e.State == Phase.Applied) == 1);
            s.Pump(720);
            s.Mark("restored");
            s.Snap("09-history-restored");
            s.Pump(520);
            // hold on the moved-folder grey row for a camera push-in
            s.Mark("movedHold");
            s.Pump(1500);
            s.Mark("end");
            s.Pump(320);
            s.rec.End();
            Console.WriteLine("clip app1 done at " + sw.ElapsedMilliseconds + " ms");

            // ================= CLIP 2: New styled folder dialog =================
            var newWin = new NewFolderWindow(vm, demoRoot, null, null, false)
            {
                Left = -3800, Top = 30, ShowInTaskbar = false, ShowActivated = false
            };
            newWin.Show();
            s.Pump(420);
            var dialogRec = new Recorder(captureRoot, lang, () => (FrameworkElement)newWin.Content);
            var dlg = (FrameworkElement)newWin.Content;
            IEnumerable<Button> DButtons() => Descendants<Button>(dlg).Where(b => b.IsVisible && b.IsEnabled);
            Button DButton(string label) => DButtons().LastOrDefault(b => Label(b) == label) ?? throw new InvalidOperationException("dialog button " + label + " | " + string.Join(" / ", DButtons().Select(Label)));
            Point DCenter(FrameworkElement el) => el.TranslatePoint(new Point(el.ActualWidth / 2, el.ActualHeight / 2), dlg);
            void DClick(FrameworkElement el, Action act, int moveMs = 360, int postMs = 260)
            {
                el.BringIntoView(); s.Pump(40);
                var p = DCenter(el); dialogRec.Move(p.X, p.Y, moveMs); s.Pump(moveMs);
                dialogRec.Click(p.X, p.Y);
                act(); s.Pump(postMs);
            }
            dialogRec.Begin("newfolder");
            s.Pump(420);
            dialogRec.Mark("start");
            s.Pump(520);
            var nameBox = Descendants<TextBox>(newWin).First(t => t.ToolTip?.ToString() == Ls("Nombre de la nueva carpeta", "New folder name"));
            var nameText = Ls("Ideas de otoño", "Autumn ideas");
            DClick(nameBox, () =>
            {
                nameBox.Focus(); nameBox.SelectAll(); nameBox.Text = "";
                for (int i = 1; i <= nameText.Length; i++)
                {
                    nameBox.Text = nameText[..i]; nameBox.CaretIndex = i;
                    s.Pump(54);
                }
            }, 360, 260);
            dialogRec.Mark("nameTyped");
            s.Pump(260);
            DClick(DButton(Ls("Táctiles", "Tactile")), () => DButton(Ls("Táctiles", "Tactile")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), 360, 420);
            var presetBtn = DButton(DesignByEnglish("Instant Photo").Title(en));
            DClick(presetBtn, () => presetBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), 420, 480);
            dialogRec.Mark("presetPicked");
            s.Pump(280);
            var amber = DButtons().FirstOrDefault(b => AutomationProperties.GetName(b) == "#F8B84D");
            if (amber != null) DClick(amber, () => amber.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), 360, 480);
            dialogRec.Mark("dialogStyled");
            s.Pump(360);
            SnapElement((FrameworkElement)newWin.Content, Path.Combine(s.stillDir, "11-new-folder.png"), 1.75);
            s.Pump(520);
            DClick(DButton(Ls("Crear carpeta", "Create folder")), () => DButton(Ls("Crear carpeta", "Create folder")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), 400, 950);
            dialogRec.Mark("created");
            s.Pump(300);
            dialogRec.End();
            try { newWin.Close(); } catch { }
            s.Pump(350);
            Console.WriteLine("clip newfolder done at " + sw.ElapsedMilliseconds + " ms");

            // ================= CLIP 3: themes, compact mode & Super Dock =================
            // The main window is still on History in Carbon dark; go home-ish first.
            s.rec.Begin("app2");
            s.Pump(360);
            s.Mark("start");
            s.Pump(420);
            s.ClickButton(s.Page(2), 440, 640);
            s.Pump(420);
            s.Mark("library");
            s.Pump(300);
            s.ClickButton(s.Page(7), 420, 640);
            s.Pump(420);
            s.Mark("settings");
            s.Pump(260);
            s.ClickButton(Ls("Arena Nirela", "Nirela Sand"), 430, 760);
            s.Pump(360);
            s.Mark("themeSand");
            s.Pump(300);
            s.ClickButton(s.Page(2), 420, 800);
            s.Pump(420);
            s.Mark("arenaLibrary");
            s.Pump(450);
            s.ClickButton(DesignByEnglish("Branches").Title(en), 480, 560);
            s.Pump(320);
            s.Mark("arenaTile");
            s.Pump(320);
            s.ClickButton(Ls("Modo compacto (Studio Floating) · Ctrl B", "Compact mode (Studio Floating) · Ctrl B"), 440, 720);
            s.Pump(420);
            s.Mark("floating");
            s.Pump(360);
            s.ClickButton(Ls("Super Dock flotante", "Floating Super Dock"), 440, 760);
            s.Pump(520);
            s.Mark("superdock");
            s.Pump(1100);
            s.Mark("end");
            s.Pump(320);
            s.rec.End();
            Console.WriteLine("clip app2 done at " + sw.ElapsedMilliseconds + " ms");

            // ================= STILLS PHASE (1600 x 1000) =================
            window.Width = 1600; window.Height = 1000;
            vm.Prefs.Language = en ? UiLanguage.English : UiLanguage.Spanish; vm.Prefs.Theme = 1; vm.Prefs.StudioFloating = false; vm.Prefs.SuperDock = false;
            vm.Save();
            App.Theme(1);
            window.RefreshAll();
            s.Pump(520);
            s.ClickButton(Ls("Biblioteca", "Library"), 250, 620);
            s.Pump(520);
            s.PrewarmGallery();
            var topDesign = DesignByEnglish("Branches");
            vm.Edit(topDesign);
            s.Pump(360);
            s.Snap("01-library-all");

            s.Search("study");
            s.ClickButton(DesignByEnglish("Calculator").Title(en), 280, 420);
            s.Snap("02-library-study");
            s.Search("seasonal");
            s.ClickButton(DesignByEnglish("Holiday").Title(en), 280, 420);
            s.Snap("03-library-seasonal");
            s.Search("creative");
            s.ClickButton(DesignByEnglish("Portfolio").Title(en), 280, 420);
            s.Snap("04-library-creative");

            // Design studio & wheel
            s.Search("seasonal");
            s.ClickButton(DesignByEnglish("Holiday").Title(en), 260, 420);
            s.ClickButton(s.Page(3), 300, 620);
            s.Pump(420);
            var a2 = Descendants<Slider>(s.Root).First(x => x.IsVisible && AutomationProperties.GetName(x) == angleLabel);
            a2.Value = 148;
            s.Pump(280);
            s.ClickButton(Ls("Rueda y paletas", "Wheel & palettes"), 300, 520);
            s.Pump(360);
            var hx = Descendants<TextBox>(s.Root).First(t => t.IsVisible && t.ToolTip?.ToString() == "HEX");
            hx.Focus(); hx.SelectAll(); hx.Text = "#E8543F";
            s.Pump(420);
            s.Snap("06-wheel-palettes");
            s.ClickButton(Ls("Usar color", "Use color"), 240, 480);
            s.Pump(320);
            s.ClickButton(Ls("Cristal", "Glass"), 260, 460);
            s.Pump(280);
            s.Snap("05-design-studio");

            // Compare modal
            s.ClickButton(Ls("Comparar y ver tamaños", "Compare and view sizes"), 300, 620);
            s.Pump(420);
            s.Snap("10-compare-sizes");
            s.ClickButton(Ls("Cerrar", "Close"), 260, 380);
            s.Pump(260);

            // Presets
            foreach (var dn in new[] { "Aurora", "Holiday", "Portfolio", "Kitchen", "Billing", "Instant Photo" })
            {
                var d = DesignByEnglish(dn);
                if (!vm.Prefs.Presets.Any(p => p.English == d.English)) vm.Prefs.Presets.Add(d);
            }
            vm.Save();
            s.ClickButton(s.Page(4), 300, 620);
            s.Pump(420);
            s.Snap("12-presets");

            // Smart rules
            s.ClickButton(s.Page(5), 300, 620);
            s.Pump(420);
            var addSuggested = s.Buttons().FirstOrDefault(b => Label(b) == Ls("Añadir reglas sugeridas", "Add suggested rules"));
            if (addSuggested != null)
            {
                addSuggested.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                s.Pump(460);
                var addRules = s.Buttons().FirstOrDefault(b => Label(b) == Ls("Añadir reglas", "Add rules"));
                if (addRules != null) { addRules.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); s.Pump(460); }
            }
            s.Snap("13-rules");

            // Settings
            s.ClickButton(s.Page(7), 300, 620);
            s.Pump(420);
            s.Snap("14-settings");

            // History after restore (includes moved grey row)
            s.ClickButton(s.Page(6), 300, 620);
            s.Pump(420);
            s.Snap("15-history-moved");

            // Arena theme library
            s.ClickButton(s.Page(7), 280, 520);
            s.ClickButton(Ls("Arena Nirela", "Nirela Sand"), 280, 560);
            s.ClickButton(s.Page(2), 280, 640);
            s.Pump(360);
            s.ClickButton(DesignByEnglish("Branches").Title(en), 320, 460);
            s.Snap("16-theme-arena");

            // Alabaster (light) theme library
            s.ClickButton(s.Page(7), 280, 520);
            s.ClickButton(Ls("Claro", "Light"), 280, 560);
            s.ClickButton(s.Page(2), 280, 640);
            s.Pump(360);
            s.ClickButton(DesignByEnglish("Instant Photo").Title(en), 320, 460);
            s.Snap("17-theme-light");

            // Dark floating + Super Dock
            s.ClickButton(s.Page(7), 280, 520);
            s.ClickButton("AMOLED", 280, 520);
            s.ClickButton(Ls("Modo compacto (Studio Floating) · Ctrl B", "Compact mode (Studio Floating) · Ctrl B"), 280, 460);
            s.ClickButton(Ls("Super Dock flotante", "Floating Super Dock"), 280, 560);
            s.ClickButton(s.Page(2), 280, 640);
            s.Pump(420);
            s.ClickButton(DesignByEnglish("Holiday").Title(en), 320, 460);
            s.Snap("18-floating-superdock-dark");

            Console.WriteLine($"media {lang}: done in {sw.ElapsedMilliseconds} ms, {s.marks.Count} marks, stills in {s.stillDir}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("MEDIA FAILURE: " + ex);
            try { if (s.rec.Data != null) s.rec.End(); } catch { }
            return 1;
        }
        finally
        {
            try { window.Close(); } catch { }
            app.Shutdown();
            try { Directory.Delete(stateRoot, true); } catch { }
        }
    }
}
