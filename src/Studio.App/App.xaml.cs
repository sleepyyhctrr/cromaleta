using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.Core;
using Studio.Updates;
using System.IO;
using Microsoft.Win32;
using Studio.App.Platform;

namespace Studio.App;

public partial class App : Application, System.ComponentModel.INotifyPropertyChanged
{
    public App() => Motion.Register();

    // Studio.QA can exercise older presentation policies without spoofing the OS or
    // changing the build reported to the updater, file engine or feedback tools.
    internal int PlatformBuild { get; init; } = Environment.OSVersion.Version.Build;
    internal static int WindowsBuild => (Current as App)?.PlatformBuild ?? Environment.OSVersion.Version.Build;

    // Keep the full artwork in Settings and draw a scalable mark in the title bar.
    internal static DrawingImage CompactLogo => field ??= (DrawingImage)LoadComponent(
        new Uri("/Cromaleta;component/BrandCompact.xaml", UriKind.Relative));

    internal static BitmapFrame Logo => field ??= new IconBitmapDecoder(
        new Uri("pack://application:,,,/Cromaleta;component/Brand.ico"),
        BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth)!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var store = VersionStore.Local;
            if (e.Args is ["--remove-updates"] && File.Exists(Path.Combine(Installation.Root, "Uninstall.exe")))
            {
                try { store.RemoveUpdates(); Shutdown(0); }
                catch { Shutdown(1); }
                return;
            }
            bool fallback = false;
            try
            {
                if (store.Forward(e.Args, false) is int status) { Shutdown(status); return; }
            }
            catch { fallback = true; }
            bool smoke = e.Args is ["--smoke-test"];
            if (smoke) RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            var studio = new Workspace(smoke ? new Journal(Directory.CreateTempSubdirectory("Cromaleta-package-").FullName) : new Journal());
            Motion.Mode = studio.Prefs.MotionMode;
            Theme(studio.Prefs.Theme);
            if (!smoke && e.Args is ["--new", var newParent])
            {
                var creator = new NewFolderWindow(studio, newParent, null, (parent, design) =>
                {
                    studio.Edit(design, false);
                    var full = new MainWindow(studio);
                    MainWindow = full;
                    full.Show();
                    full.StartUpdates();
                    full.OpenNewStyledFolder(parent);
                });
                MainWindow = creator;
                DispatcherUnhandledException += (_, args) =>
                {
                    studio.Engine.History.Log(args.Exception);
                    MessageBox.Show(studio.Language.Text(args.Exception.Message), "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Warning);
                    args.Handled = true;
                };
                creator.Show();
                return;
            }
            if (!smoke && e.Args is ["--quick", var quickFolder])
            {
                QuickWindow? quick = null;
                quick = new QuickWindow(studio, quickFolder, path =>
                {
                    var full = new MainWindow(studio);
                    MainWindow = full;
                    full.Show();
                    full.StartUpdates();
                    full.AddFolders([path]);
                });
                MainWindow = quick;
                DispatcherUnhandledException += (_, args) =>
                {
                    studio.Engine.History.Log(args.Exception);
                    MessageBox.Show(studio.Language.Text(args.Exception.Message), "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Warning);
                    args.Handled = true;
                };
                quick.Show();
                return;
            }
            var view = new MainWindow(studio);
            MainWindow = view;
            DispatcherUnhandledException += (_, args) =>
            {
                studio.Engine.History.Log(args.Exception);
                view.Alert(studio.Language.Text(args.Exception.Message), true);
                args.Handled = true;
            };
            if (smoke)
            {
                view.Left = -3600; view.Top = 30; view.WindowStartupLocation = WindowStartupLocation.Manual;
                view.ShowInTaskbar = false; view.ShowActivated = false;
                view.ContentRendered += (_, _) => Shutdown(view.Content != null && view.ActualWidth > 0 ? 0 : 1);
                view.Show();
                return;
            }
            view.Show();
            if (fallback) view.Alert(studio.Tr("No se pudo abrir la actualización. Se inició la versión base.", "Update unavailable. Started the base version."), true);
            if (e.Args is ["--updated"]) view.Alert(studio.Tr("Versión activa · ", "Version active · ") + UpdateChecker.CurrentVersion);
            else if (e.Args.Length > 0) view.AddFolders(e.Args);
            view.StartUpdates();
            SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (studio.Prefs.Theme == 0 && WantsDark(0) != Dark)
                {
                    Theme(0);
                    view.RefreshAll();
                }
            });
        }
        catch (Exception ex) { if (e.Args is not ["--smoke-test"]) MessageBox.Show(ex.Message, "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Error); Shutdown(1); }
    }

    public static bool Dark { get; private set; }
    public static int CurrentTheme { get; private set; }
    private static ResourceDictionary? themeResources;
    private static Color? LastChroma;
    private static bool LastLiveChroma = true;
    private static int LastChromaTheme = -1;
    // Code-created controls take a snapshot. Only the XAML slider and checkbox templates
    // observe the live accent. Replacing four application resources invalidates every window.
    private static Brush accent = Brushes.Transparent, ring = Brushes.Transparent,
        tint = Brushes.Transparent, glow = Brushes.Transparent;
    public Brush LiveAccent => accent;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    internal static Brush BrushFor(string key) => key switch
    {
        "ChromaAccent" => accent,
        "ChromaRing" => ring,
        "ChromaTint" => tint,
        "ChromaAura" => glow,
        _ => key.StartsWith('#') ? Studio.Art.Painter.Solid(Studio.Art.ColorsEx.Parse(key)) : (Brush)Current.Resources[key]
    };

    private static bool WantsDark(int theme) => theme switch
    {
        1 or 4 or 5 => true,
        2 or 3 => false,
        _ => (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) as int? ?? 0) == 0
    };

    public static void Theme(int theme)
    {
        CurrentTheme = Math.Clamp(theme, 0, 5);
        Dark = WantsDark(CurrentTheme);
        int resolved = CurrentTheme == 0 ? (Dark ? 1 : 2) : CurrentTheme;
        // 1: Carbón (obsidian craft), 2: Alabastro (Kintsugi light), 3: Arena Nirela, 4: Noche Índigo, 5: Bosque
        string[] names = ["Canvas", "Panel", "Rail", "Card", "Field", "Line", "Text", "Muted", "Accent", "Primary", "Tint", "Hover", "Danger", "Good", "Grid", "Quiet", "CtaBg", "CtaFg", "ActivePill"];
        string[] palette = resolved switch
        {
            // Carbón · pure obsidian craft with whisper-subtle tonal hierarchy
            1 => ["#0D0D0F", "#121215", "#141417", "#18181C", "#1C1C21", "#26262C", "#F5F5F7", "#9B9BA4", "#A994FF", "#7B5CE6", "#1F1D2B", "#14FFFFFF", "#FF9A9E", "#62DFB4", "#27272E", "#6C6C75", "#F5F5F7", "#0D0D0F", "#0D0D0F"],
            // Alabastro · Kintsugi pure paper & diffused shadows
            2 => ["#FFFFFF", "#FBFCFE", "#F6F7FA", "#F4F6FA", "#F2F4F8", "#E4E7EF", "#111318", "#5E6573", "#4F46E5", "#111318", "#EDF0F8", "#10111318", "#B82944", "#0C7B5C", "#E2E5EE", "#8A91A0", "#111318", "#FFFFFF", "#FFFFFF"],
            // Arena Nirela · warm editorial studio paper
            3 => ["#FAF8F4", "#F6F2EB", "#F2EDE4", "#EFEAE0", "#ECE6DA", "#E1D9CC", "#1E1914", "#6B6053", "#8E5734", "#1E1914", "#EAE1D4", "#101E1914", "#B6323B", "#1A7656", "#DDD5C8", "#968A7C", "#1E1914", "#FAF8F4", "#FAF8F4"],
            // Noche Índigo · deep studio twilight
            4 => ["#0B0D18", "#101322", "#121526", "#161A2E", "#1B2037", "#282E4A", "#F2F4FF", "#8E97B8", "#9CA6FF", "#6C72F0", "#1E2342", "#14C4D0FF", "#FFA1A8", "#65E0BA", "#282E4A", "#606888", "#F2F4FF", "#0B0D18", "#0B0D18"],
            // Bosque · serene botanical dark
            _ => ["#0B120E", "#0F1913", "#111C15", "#15231A", "#19291F", "#253A2D", "#EFF8F2", "#88A492", "#6CE0A4", "#2CA56D", "#172E22", "#14C3F0D6", "#FFA2A2", "#6CE0A4", "#24382B", "#5B7565", "#EFF8F2", "#0B120E", "#0B120E"]
        };
        // Publish the palette in a single resource invalidation, with no partially applied theme.
        var resources = new ResourceDictionary { ["IconTypeface"] = UiFonts.Icons };
        for (int i = 0; i < names.Length; i++)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(palette[i]));
            brush.Freeze();
            resources[names[i]] = brush;
        }
        var merged = Current.Resources.MergedDictionaries;
        int index = themeResources == null ? -1 : merged.IndexOf(themeResources);
        if (index < 0) merged.Add(resources);
        else merged[index] = resources;
        themeResources = resources;
        LastChromaTheme = -1;
        UpdateChroma(LastChroma, LastLiveChroma);
    }

    public static void UpdateChroma(Color? source, bool live)
    {
        if (LastChromaTheme == CurrentTheme && LastChroma == source && LastLiveChroma == live) return;
        LastChromaTheme = CurrentTheme;
        LastChroma = source;
        LastLiveChroma = live;
        var baseAccent = ((SolidColorBrush)Current.Resources["Accent"]).Color;
        var raw = live && source is { } c ? c : baseAccent;
        var (h, s, l) = Studio.Art.ColorsEx.Hsl(raw);
        // Guarantee crisp legibility in both dark and light themes
        double clampedL = Dark ? Math.Clamp(l, 0.58, 0.78) : Math.Clamp(l, 0.30, 0.48);
        double clampedS = live && source.HasValue ? Math.Clamp(s, 0.42, 0.85) : s;
        var readable = live && source.HasValue ? Studio.Art.ColorsEx.FromHsl(h, clampedS, clampedL) : baseAccent;

        var oldAccent = accent;
        accent = Studio.Art.Painter.Solid(readable);
        ring = Studio.Art.Painter.Solid(Color.FromArgb(live ? (byte)155 : (byte)110, readable.R, readable.G, readable.B));
        tint = Studio.Art.Painter.Solid(Color.FromArgb(Dark ? (byte)28 : (byte)22, readable.R, readable.G, readable.B));
        var aura = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.46),
            GradientOrigin = new Point(0.5, 0.46),
            RadiusX = 0.56,
            RadiusY = 0.56
        };
        byte coreAlpha = live ? (Dark ? (byte)76 : (byte)54) : (byte)0;
        byte midAlpha = live ? (Dark ? (byte)22 : (byte)16) : (byte)0;
        aura.GradientStops.Add(new GradientStop(Color.FromArgb(coreAlpha, raw.R, raw.G, raw.B), 0));
        aura.GradientStops.Add(new GradientStop(Color.FromArgb(midAlpha, raw.R, raw.G, raw.B), 0.55));
        aura.GradientStops.Add(new GradientStop(Color.FromArgb(0, raw.R, raw.G, raw.B), 1));
        aura.Freeze();

        glow = aura;
        if (accent != oldAccent && Current is App app)
            app.PropertyChanged?.Invoke(app, new(nameof(LiveAccent)));
    }
}
