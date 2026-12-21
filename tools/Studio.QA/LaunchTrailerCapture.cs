using Studio.App;
using Studio.Art;
using Studio.Core;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

/// <summary>
/// Captures fresh 60 fps real-WPF clips for the Cromaleta 1.0.0 trailer:
/// demo (library -> design -> colour wheel -> folders/review/apply),
/// history undo, palette distribution over a folder tree, and stills.
/// </summary>
internal static class LaunchTrailerCapture
{
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    sealed record FrameInfo(double t, string f);
    sealed record TimelineEvent(double t, string type, double x = 0, double y = 0, double x2 = 0, double y2 = 0, double dur = 0, string? name = null);
    sealed class ClipData
    {
        public string clip { get; set; } = "";
        public string lang { get; set; } = "es";
        public int width { get; set; }
        public int height { get; set; }
        public int logicalWidth { get; set; }
        public int logicalHeight { get; set; }
        public double fps { get; set; }
        public double duration { get; set; }
        public List<FrameInfo> frames { get; set; } = [];
        public List<TimelineEvent> events { get; set; } = [];
    }

    sealed class Recorder
    {
        sealed record FrameItem(int Index, double T, BitmapSource Bmp);
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public uint biSize; public int biWidth; public int biHeight; public ushort biPlanes; public ushort biBitCount;
            public uint biCompression; public uint biSizeImage; public int biXPelsPerMeter; public int biYPelsPerMeter;
            public uint biClrUsed; public uint biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public uint bmiColors; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage, out IntPtr bits, IntPtr hSection, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        readonly Func<FrameworkElement> visual;
        readonly Window? window;
        readonly string captureRoot;
        readonly double fps;
        readonly bool printMode = Environment.GetEnvironmentVariable("LT_PRINT") == "1";
        DispatcherTimer? timer;
        readonly Stopwatch clock = new();
        BlockingCollection<FrameItem>? queue;
        Task? writer;
        ClipData? data;
        double lastCapture;
        long renderTicks;
        IntPtr hwnd;
        Thread? captureThread;
        volatile bool captureRunning;
        readonly List<FrameInfo> frames = [];
        string clipDir = "";
        public Recorder(string captureRoot, Func<FrameworkElement> visual, Window? window, double fps = 60)
        {
            this.captureRoot = captureRoot; this.visual = visual; this.window = window; this.fps = fps;
        }
        public double Now => clock.Elapsed.TotalMilliseconds;
        void StartWriters()
        {
            int workers = Math.Clamp(Environment.ProcessorCount / 2, 2, 4);
            queue = new BlockingCollection<FrameItem>(workers * 90);
            var workersList = Enumerable.Range(0, workers).Select(_ => Task.Run(() =>
            {
                foreach (var item in queue.GetConsumingEnumerable())
                {
                    var path = Path.Combine(clipDir, "frames", $"f_{item.Index:D5}.jpg");
                    using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
                    var enc = new JpegBitmapEncoder { QualityLevel = 90 };
                    enc.Frames.Add(BitmapFrame.Create(item.Bmp));
                    enc.Save(fs);
                }
            })).ToArray();
            writer = Task.WhenAll(workersList);
        }
        public void Begin(string clip)
        {
            clipDir = Path.Combine(captureRoot, "capture", clip);
            if (Path.Exists(clipDir)) throw new IOException("Choose a fresh capture directory");
            Directory.CreateDirectory(Path.Combine(clipDir, "frames"));
            data = new ClipData { clip = clip, lang = En ? "en" : "es", fps = fps };
            frames.Clear();
            StartWriters();
            lastCapture = -1000;
            renderTicks = 0;
            if (printMode)
            {
                var vis = visual();
                hwnd = new WindowInteropHelper(window!).Handle;
                data.logicalWidth = (int)Math.Round(vis.ActualWidth); data.logicalHeight = (int)Math.Round(vis.ActualHeight);
                data.width = data.logicalWidth; data.height = data.logicalHeight;
                if (GetWindowRect(hwnd, out var rect))
                {
                    int pw = rect.Right - rect.Left, ph = rect.Bottom - rect.Top;
                    if (pw > 0 && ph > 0) { data.width = pw; data.height = ph; }
                }
                Console.WriteLine($"clip {clip} print target {data.width}x{data.height} (logical {data.logicalWidth}x{data.logicalHeight})");
                clock.Restart();
                captureRunning = true;
                captureThread = new Thread(() => CapturePrintLoop(data.width, data.height)) { IsBackground = true };
                captureThread.Start();
            }
            else
            {
                clock.Restart();
                timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(4) };
                timer.Tick += Tick;
                timer.Start();
            }
        }
        void CapturePrintLoop(int w, int h)
        {
            var bmi = new BITMAPINFO { bmiHeader = new BITMAPINFOHEADER { biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32, biCompression = 0 } };
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr dib = CreateDIBSection(memDc, ref bmi, 0, out IntPtr bits, IntPtr.Zero, 0);
            IntPtr old = SelectObject(memDc, dib);
            int stride = w * 4;
            double next = 0;
            int fails = 0;
            try
            {
                while (captureRunning)
                {
                    double t = clock.Elapsed.TotalMilliseconds;
                    if (t < next) { Thread.Sleep(1); continue; }
                    next = Math.Max(next + 1000.0 / fps, t);
                    if (!PrintWindow(hwnd, memDc, 2)) { fails++; continue; }
                    long r0 = Stopwatch.GetTimestamp();
                    var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, bits, stride * h, stride);
                    bmp.Freeze();
                    renderTicks += Stopwatch.GetTimestamp() - r0;
                    int idx = frames.Count;
                    frames.Add(new FrameInfo(t, $"frames/f_{idx:D5}.jpg"));
                    queue!.Add(new FrameItem(idx, t, bmp));
                }
            }
            catch (Exception ex) { Console.Error.WriteLine("PrintWindow capture error: " + ex.Message); }
            finally
            {
                SelectObject(memDc, old); DeleteObject(dib); DeleteDC(memDc); ReleaseDC(IntPtr.Zero, screenDc);
                if (fails > 0) Console.Error.WriteLine($"PrintWindow failures: {fails}");
            }
        }
        void Tick(object? sender, EventArgs e)
        {
            if (data == null || queue == null) return;
            double t = clock.Elapsed.TotalMilliseconds;
            if (t - lastCapture < 1000.0 / fps) return;
            var vis = visual();
            int w = (int)Math.Round(vis.ActualWidth), h = (int)Math.Round(vis.ActualHeight);
            if (w < 8 || h < 8) return;
            if (data.width == 0) { data.width = w; data.height = h; data.logicalWidth = w; data.logicalHeight = h; }
            if (w != data.logicalWidth || h != data.logicalHeight) return;
            lastCapture = t;
            long r0 = Stopwatch.GetTimestamp();
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(vis);
            bmp.Freeze();
            renderTicks += Stopwatch.GetTimestamp() - r0;
            int idx = frames.Count;
            frames.Add(new FrameInfo(t, $"frames/f_{idx:D5}.jpg"));
            queue.Add(new FrameItem(idx, t, bmp));
        }
        public void End()
        {
            if (data == null) return;
            if (printMode)
            {
                captureRunning = false;
                captureThread?.Join();
                captureThread = null;
                clock.Stop();
            }
            else
            {
                timer?.Stop();
                if (timer != null) timer.Tick -= Tick;
                timer = null;
                clock.Stop();
            }
            data.duration = clock.Elapsed.TotalMilliseconds;
            data.frames = [.. frames];
            queue?.CompleteAdding();
            try { writer?.Wait(); } catch { }
            queue?.Dispose();
            queue = null; writer = null;
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = false });
            File.WriteAllText(Path.Combine(clipDir, "timeline.json"), json);
            double avgRender = frames.Count == 0 ? 0 : renderTicks * 1000.0 / Stopwatch.Frequency / frames.Count;
            Console.WriteLine($"clip {data.clip}: {frames.Count} frames, {data.duration / 1000.0:F1}s, {data.events.Count} events, render avg {avgRender:F1} ms, {(frames.Count / Math.Max(0.001, data.duration / 1000.0)):F1} fps captured");
            renderTicks = 0;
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
    static string Label(Button b) => AutomationProperties.GetName(b) is string s && s.Length > 0 ? s : b.Content as string ?? string.Join(" ", Descendants<TextBlock>(b).Select(t => t.Text));
    static bool En => string.Equals(Environment.GetEnvironmentVariable("LT_LANG"), "en", StringComparison.OrdinalIgnoreCase);
    static string L(string es, string en) => En ? en : es;

    sealed class Session : IDisposable
    {
        public readonly MainWindow Window;
        public readonly Workspace Vm;
        public readonly Recorder Rec;
        public readonly FrameworkElement Root;
        readonly string stillDir;
        public Session(string stateDir, string captureRoot, string? stillDir)
        {
            Vm = new Workspace(new Journal(Path.Combine(stateDir, "state")));
            Vm.Prefs.WorkspaceLayout = 0; Vm.Prefs.StartAtHome = Vm.Prefs.StudioFloating = false; Vm.Prefs.Accent = 0;
            Vm.Prefs.Language = En ? UiLanguage.English : UiLanguage.Spanish; Vm.Prefs.Theme = 1; Vm.Prefs.Welcomed = true; Vm.Prefs.AutoUpdates = false;
            App.Theme(1);
            bool onScreen = Environment.GetEnvironmentVariable("LT_ONSCREEN") == "1";
            Window = new MainWindow(Vm)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = onScreen ? 0 : -3800, Top = onScreen ? 0 : 30, Width = 1600, Height = 900,
                ShowInTaskbar = false, ShowActivated = false, Topmost = onScreen
            };
            Window.Show();
            Root = (FrameworkElement)Window.Content;
            this.stillDir = stillDir ?? Path.Combine(captureRoot, "stills");
            Directory.CreateDirectory(this.stillDir);
            Rec = new Recorder(captureRoot, () => Root, Window, 60);
            Pump(550);
        }
        public void Pump(int ms = 120)
        {
            if (ms <= 0) return;
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
            timer.Start(); Dispatcher.PushFrame(frame);
            Window.UpdateLayout();
        }
        public void Until(Func<bool> ready, int timeoutMs = 15000)
        {
            var sw = Stopwatch.StartNew();
            while (!ready() && sw.ElapsedMilliseconds < timeoutMs) Pump(90);
            if (!ready()) throw new TimeoutException("capture condition timed out");
        }
        public IEnumerable<Button> Buttons() => Descendants<Button>(Root).Where(b => b.IsVisible && b.IsEnabled);
        public Button FindButton(string label) => Buttons().LastOrDefault(b => Label(b) == label)
            ?? throw new InvalidOperationException($"button '{label}' | " + string.Join(" / ", Buttons().Select(Label).Take(80)));
        public IEnumerable<CheckBox> Checks() => Descendants<CheckBox>(Root).Where(c => c.IsVisible);
        public Point CenterOf(FrameworkElement el)
        {
            var p = el.TranslatePoint(new Point(el.ActualWidth / 2, el.ActualHeight / 2), Root);
            return p;
        }
        public void MoveTo(FrameworkElement el, int dur = 360)
        {
            el.BringIntoView(); Pump(35);
            var p = CenterOf(el);
            Rec.Move(p.X, p.Y, dur); Pump(dur);
        }
        public void ClickElement(FrameworkElement el, Action act, int moveMs = 340, int postMs = 240)
        {
            MoveTo(el, moveMs);
            var p = CenterOf(el);
            Rec.Click(p.X, p.Y);
            act();
            Pump(postMs);
        }
        public void ClickButton(string label, int moveMs = 340, int postMs = 260)
        {
            var b = FindButton(label);
            ClickElement(b, () => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), moveMs, postMs);
        }
        public void Mark(string name) => Rec.Mark(name);
        public void DragSlider(Slider slider, double from, double to, int durationMs = 1300)
        {
            slider.BringIntoView(); Pump(40);
            double min = slider.Minimum, max = slider.Maximum;
            var origin = slider.TranslatePoint(new Point(0, 0), Root);
            double w = Math.Max(10, slider.ActualWidth - 16);
            Point P(double v) => new(origin.X + 8 + w * Math.Clamp((v - min) / (max - min), 0, 1), origin.Y + slider.ActualHeight / 2);
            var p0 = P(from); var p1 = P(to);
            Rec.Move(p0.X, p0.Y, 360); Pump(360);
            Rec.Drag(p0.X, p0.Y, p1.X, p1.Y, durationMs);
            int steps = Math.Max(18, durationMs / 26);
            double start = slider.Value;
            for (int i = 1; i <= steps; i++)
            {
                double t = i / (double)steps;
                double ease = t < .5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
                slider.Value = Math.Round(start + (to - start) * ease);
                Pump(Math.Max(1, durationMs / steps));
            }
            Pump(160);
        }
        public void Snap(string name)
        {
            Pump(120);
            var bitmap = new RenderTargetBitmap((int)Math.Round(Root.ActualWidth), (int)Math.Round(Root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(Root);
            File.WriteAllBytes(Path.Combine(stillDir, name + ".png"), Painter.Png(bitmap));
            Console.WriteLine("still " + name);
        }
        // Popup rows live in a separate WPF presentation source; drive the real control without recording the popup window.
        public Button FindChoiceButton(string caption) => Buttons().FirstOrDefault(b => Label(b) == caption || AutomationProperties.GetName(b) == caption)
            ?? throw new InvalidOperationException("choice " + caption + " | " + string.Join(" / ", Buttons().Select(Label).Take(80)));
        public void PickChoice(string caption, string option)
        {
            var btn = FindChoiceButton(caption);
            btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(220);
            Button? row = null;
            foreach (var item in PresentationSource.CurrentSources)
            {
                if (item is not PresentationSource source) continue;
                if (source.RootVisual is not DependencyObject root) continue;
                row = Descendants<Button>(root).FirstOrDefault(b => Label(b) == option);
                if (row != null) break;
            }
            if (row == null) throw new InvalidOperationException("popup option " + option);
            row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(260);
        }
        public void Close() { try { Window.Close(); } catch { } }
        public void Dispose() => Close();
    }

    static List<string> CreateFolders(string parent, params string[] names)
    {
        Directory.CreateDirectory(parent);
        var list = new List<string>();
        foreach (var n in names) list.Add(Directory.CreateDirectory(Path.Combine(parent, n)).FullName);
        return list;
    }

    static string[] DemoSubfolders => En
        ? ["Invoices 2026", "Payroll", "Taxes", "Savings"]
        : ["Facturas 2026", "Nóminas", "Impuestos", "Ahorros"];

    static void DemoSession(string captureRoot, string stateRoot, string demoRoot)
    {
        var folders = CreateFolders(demoRoot, DemoSubfolders);
        using var s = new Session(Path.Combine(stateRoot, "demo"), captureRoot, Path.Combine(captureRoot, "stills"));
        s.Window.AddFolders(folders);
        s.Pump(350);
        s.ClickButton(L("Biblioteca", "Library"), 250, 350);
        s.Pump(250);
        s.Rec.Begin("demo");
        s.Pump(420); s.Mark("start"); s.Pump(300);

        // Search for the tactile Finance design and select it.
        var search = Descendants<TextBox>(s.Root).First(t => t.IsVisible && t.ToolTip?.ToString() == L("Buscar diseños", "Search designs"));
        s.ClickElement(search, () => { search.Focus(); search.SelectAll(); }, 320, 160);
        string designName = L("Finanzas", "Finance");
        foreach (char ch in designName) { search.Text += ch; s.Pump(42); }
        s.Pump(330); s.Mark("searched");
        var tile = s.Buttons().FirstOrDefault(b => Label(b) == designName) ?? throw new InvalidOperationException(designName + " tile");
        s.ClickElement(tile, () => tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), 290, 620);
        s.Mark("designPicked"); s.Pump(350);

        // Design studio and the live colour wheel.
        s.ClickButton(L("Estudio de diseño", "Design studio"), 300, 620);
        s.Mark("studio");
        s.ClickButton(L("Rueda y paletas", "Wheel & palettes"), 300, 560);
        s.Mark("wheelOpen");
        var hue = Descendants<Slider>(s.Root).First(sl => sl.IsVisible && AutomationProperties.GetAutomationId(sl) != "InspectorHue" && AutomationProperties.GetName(sl) == L("Tono", "Hue"));
        s.DragSlider(hue, hue.Value, 36, 1500);
        s.Mark("hueChanged"); s.Pump(260);
        s.ClickButton(L("Usar color", "Use color"), 280, 650);
        s.Mark("colorApplied"); s.Pump(320);

        // Folders, per-destination review and apply.
        s.ClickButton(L("Mis carpetas", "My folders"), 300, 540);
        s.Mark("folders");
        s.ClickButton(L("Aplicar cambios", "Apply changes"), 300, 240);
        string apply4 = L("Aplicar a 4", "Apply to 4");
        s.Until(() => s.Buttons().Any(b => Label(b) == apply4));
        s.Pump(720); s.Mark("review"); s.Pump(260);
        s.Snap("review-demo");
        s.ClickButton(apply4, 300, 240);
        s.Until(() => s.Vm.Engine.History.List().Count(e => e.State == Phase.Applied) >= 4);
        s.Pump(820); s.Mark("applied"); s.Pump(900);
        s.Mark("end"); s.Pump(300);
        s.Rec.End();

        // History undo clip (the applied batch from the demo is still active).
        s.Pump(300);
        s.Snap("history-applied");
        s.Rec.Begin("history");
        s.Pump(420); s.Mark("start"); s.Pump(300);
        s.ClickButton(L("Revertir último lote (4)", "Undo last batch (4)"), 330, 520);
        s.Mark("confirm"); s.Pump(360);
        s.ClickButton(L("Restaurar", "Restore"), 300, 300);
        s.Until(() => s.Vm.Engine.History.List().Count(e => e.State == Phase.Applied) == 0);
        s.Pump(700); s.Mark("restored"); s.Pump(900);
        s.Mark("end"); s.Pump(260);
        s.Rec.End();
        s.Snap("history-restored");
        s.Close();
    }

    static void WowSession(string captureRoot, string stateRoot, string demoRoot)
    {
        var names = En
            ? new[] { "Web", "App", "Brand", "Photos", "Videos", "Copy", "Quotes", "Clients", "Ideas", "Design", "Campaigns", "Social",
                "Manuals", "Templates", "Reports", "Invoices", "Contracts", "Archive", "Events", "Product", "Sales", "Support", "Legal", "Marketing" }
            : new[] { "Web", "App", "Marca", "Fotos", "Vídeos", "Textos", "Presupuestos", "Clientes", "Ideas", "Diseño", "Campañas", "Redes",
                "Manuales", "Plantillas", "Informes", "Facturas", "Contratos", "Archivo", "Eventos", "Producto", "Ventas", "Soporte", "Legal", "Marketing" };
        var root = Directory.CreateDirectory(Path.Combine(demoRoot, L("Proyectos 2026", "Projects 2026"))).FullName;
        foreach (var n in names) Directory.CreateDirectory(Path.Combine(root, n));
        using var s = new Session(Path.Combine(stateRoot, "wow"), captureRoot, Path.Combine(captureRoot, "stills"));
        s.Vm.Edit(Catalog.All.First(d => d.English == "Finance"));
        s.Window.AddFolders([root]);
        s.Pump(350);
        s.Rec.Begin("wow");
        s.Pump(420); s.Mark("start"); s.Pump(300);

        var include = s.Checks().FirstOrDefault(c => c.Content as string == L("Incluir subcarpetas", "Include subfolders")) ?? throw new InvalidOperationException("Include subfolders checkbox");
        s.ClickElement(include, () => { include.IsChecked = true; include.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent)); }, 320, 420);
        if (!s.Vm.Recursive) throw new InvalidOperationException("Recursive not enabled");
        s.Mark("recursiveOn");

        s.ClickButton(L("Rueda y paletas", "Wheel & palettes"), 300, 520);
        s.Mark("paletteOpen");
        // Pick a vivid tetradic palette with six colours through the real popup controls.
        s.PickChoice(L("Análoga", "Analogous"), L("Tetrádica", "Tetradic"));
        s.PickChoice(L("Número de colores", "Color count"), "6");
        s.Mark("harmonyPicked"); s.Pump(220);
        s.ClickButton(L("Generar", "Generate"), 270, 560);
        s.Mark("paletteReady"); s.Pump(300);
        s.Snap("palette-modal");
        s.ClickButton(L("Repartir entre carpetas…", "Distribute across folders…"), 300, 250);
        string apply25 = L("Aplicar a 25", "Apply to 25");
        s.Until(() => s.Buttons().Any(b => Label(b) == apply25));
        s.Pump(820); s.Mark("review"); s.Pump(280);
        s.Snap("review-wow");
        s.ClickButton(apply25, 280, 260);
        s.Until(() => s.Vm.Engine.History.List().Count(e => e.State == Phase.Applied) >= 25);
        s.Pump(900); s.Mark("applied"); s.Pump(1100);
        s.Mark("end"); s.Pump(300);
        s.Rec.End();
        s.Snap("wow-history");
        s.Close();
    }

    static void StillSessions(string captureRoot, string stateRoot)
    {
        using var s = new Session(Path.Combine(stateRoot, "stills"), captureRoot, Path.Combine(captureRoot, "stills"));
        s.ClickButton(L("Ajustes", "Settings"), 220, 480);
        s.Snap(Environment.GetEnvironmentVariable("LT_SETTINGS_NAME") ?? "settings-dark");
        s.ClickButton(L("Biblioteca", "Library"), 220, 520);
        s.Snap("library-dark");
        s.Close();
    }

    public static int Run(string outDir, string demoRoot)
    {
        if (Environment.GetEnvironmentVariable("LT_DPI_UNAWARE") == "1")
            SetThreadDpiAwarenessContext(new IntPtr(-1));
        if (Environment.GetEnvironmentVariable("LT_GPU") != "1")
            RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new App { Hosted = true }; app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var captureRoot = Path.GetFullPath(outDir);
        Directory.CreateDirectory(captureRoot);
        var stateRoot = Directory.CreateTempSubdirectory("Cromaleta-LT-").FullName;
        MediaSession.CreateDemoDirectory(demoRoot);
        var sw = Stopwatch.StartNew();
        try
        {
            if (Environment.GetEnvironmentVariable("LT_STILLS_ONLY") == "1")
            {
                StillSessions(captureRoot, stateRoot);
                return 0;
            }
            DemoSession(captureRoot, stateRoot, demoRoot);
            Console.WriteLine($"demo+history done at {sw.ElapsedMilliseconds} ms");
            WowSession(captureRoot, stateRoot, Path.Combine(demoRoot, "Batch"));
            Console.WriteLine($"wow done at {sw.ElapsedMilliseconds} ms");
            StillSessions(captureRoot, stateRoot);
            Console.WriteLine($"capture done in {sw.ElapsedMilliseconds} ms -> {captureRoot}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("CAPTURE FAILURE: " + ex);
            return 1;
        }
        finally
        {
            app.Shutdown();
            try { Directory.Delete(stateRoot, true); } catch { }
        }
    }
}
