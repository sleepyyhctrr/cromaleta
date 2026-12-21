using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.Core;
using Studio.Updates;
using System.IO;
using Microsoft.Win32;

namespace Studio.App;

public partial class App : Application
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

    // WPF queues startup from the constructor even when a host only pumps DispatcherFrame.
    // The local capture harness supplies its own isolated workspace and window.
    internal bool Hosted { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        if (Hosted) return;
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
            Theme(studio.Prefs.Theme, studio.Prefs.Accent);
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
            if (!fallback && e.Args is [] or ["--updated"]) view.ShowDesignUpdate();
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
    public static int CurrentAccent { get; private set; }
    static ResourceDictionary? themeResources;

    internal static Brush BrushFor(string key) => key.StartsWith('#')
        ? Studio.Art.Painter.Solid(Studio.Art.ColorsEx.Parse(key))
        : (Brush)Current.Resources[key];

    private static bool WantsDark(int theme) => theme switch
    {
        1 or 4 or 5 => true,
        2 or 3 => false,
        _ => (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) as int? ?? 0) == 0
    };

    public static void Theme(int theme, int accentIndex = -1)
    {
        CurrentTheme = Math.Clamp(theme, 0, 5);
        if (accentIndex >= 0) CurrentAccent = Appearance.NormalizeAccent(accentIndex);
        Dark = WantsDark(CurrentTheme);
        int resolved = CurrentTheme == 0 ? (Dark ? 1 : 2) : CurrentTheme;
        var resources = Appearance.Resources(resolved, CurrentAccent);
        var merged = Current.Resources.MergedDictionaries;
        int index = themeResources == null ? -1 : merged.IndexOf(themeResources);
        if (index < 0) merged.Add(resources);
        else merged[index] = resources;
        themeResources = resources;
    }
}
