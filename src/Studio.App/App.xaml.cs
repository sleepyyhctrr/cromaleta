using System.Windows.Interop;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.App.Platform;
using Studio.Core;
using Studio.Updates;
using System.IO;
using Microsoft.Win32;

namespace Studio.App;

public partial class App : Application
{
    public App()
    {
        // The Explorer menu works without a window: it is answered before WPF loads any resource.
#if !AVALONIA
        var args = Environment.GetCommandLineArgs()[1..];
        if (System.Reflection.Assembly.GetEntryAssembly() == typeof(App).Assembly && MenuCommand.Handles(args))
            Environment.Exit(MenuCommand.Start(args));
#endif
        Motion.Register();
    }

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
#if !AVALONIA
            if (e.Args is ["--remove-updates"] && File.Exists(Path.Combine(Installation.Root, "Uninstall.exe")))
            {
                // Before the program goes, so does its menu. A failure here must not stop the uninstall.
                try
                {
                    var history = new Journal();
                    try { MenuStore.Uninstall(Registry.CurrentUser, history, Path.Combine(Installation.Root, "Cromaleta.exe")); }
                    catch (Exception ex) { history.Log(ex); }
                }
                catch { }
                try { store.RemoveUpdates(); Shutdown(0); }
                catch { Shutdown(1); }
                return;
            }
#endif
            bool fallback = false;
            try
            {
                if (store.Forward(e.Args, false) is int status) { Shutdown(status); return; }
            }
            catch { fallback = true; }
            // The startup probe may point the smoke test at a copied real library.
            bool smoke = e.Args is ["--smoke-test"] or ["--smoke-test", _];
            // The package test opens every page, because a file missing from the package only shows when a page needs it.
            bool pages = e.Args is ["--page-test"];
            smoke |= pages;
            string? smokeJournal = e.Args is ["--smoke-test", var journal] && Path.IsPathRooted(journal) ? journal : null;
            if (smoke) RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            var studio = new Workspace(smoke ? new Journal(smokeJournal ?? Directory.CreateTempSubdirectory("Cromaleta-package-").FullName) : new Journal());
            Motion.Mode = studio.Prefs.MotionMode;
            Theme(studio.Prefs.Theme, studio.Prefs.Accent);
            if (!smoke)
            {
                SingleInstance.MarkRunning();
#if !AVALONIA
                MenuSync.Attach(this, studio);
#endif
            }
            if (!smoke && e.Args is ["--new", var newParent])
            {
                var creator = new NewFolderWindow(studio, FromExplorer(newParent), null, (parent, design) =>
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
                    MessageBox.Show(studio.Language.Friendly(args.Exception), "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Warning);
                    args.Handled = true;
                };
                creator.Show();
                VersionStore.ConfirmStartup();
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
                    MessageBox.Show(studio.Language.Friendly(args.Exception), "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Warning);
                    args.Handled = true;
                };
                quick.Show();
                VersionStore.ConfirmStartup();
                return;
            }
            // After an update the previous window is still closing, so give it a moment.
            if (!smoke && !SingleInstance.Acquire(e.Args is ["--updated"] ? 8000 : 0) &&
                e.Args is not ["--updated"] && SingleInstance.Forward(e.Args))
            {
                VersionStore.ConfirmStartup();
                Shutdown(0);
                return;
            }
            var view = new MainWindow(studio);
            MainWindow = view;
            if (pages)
            {
                DispatcherUnhandledException += (_, args) =>
                {
                    Console.Error.WriteLine(args.Exception);
                    Environment.Exit(view.PageTestCode);
                };
            }
            DispatcherUnhandledException += (_, args) =>
            {
                studio.Engine.History.Log(args.Exception);
                view.Alert(studio.Language.Friendly(args.Exception), true);
                args.Handled = true;
            };
            if (smoke)
            {
                view.Left = -3600; view.Top = 30; view.WindowStartupLocation = WindowStartupLocation.Manual;
                view.ShowInTaskbar = false; view.ShowActivated = false;
                if (pages) view.ContentRendered += async (_, _) => { await view.OpenEveryPage(); Shutdown(0); };
                else view.ContentRendered += (_, _) =>
                {
                    bool healthy = view.Content != null && view.ActualWidth > 0;
                    Shutdown(!healthy ? 1 : smokeJournal != null && studio.RecoveryMessage != null ? VersionStore.UnreadableLibrary : 0);
                };
                view.Show();
                return;
            }
            view.Show();
            VersionStore.ConfirmStartup();
            // Folders from later launches arrive on the relay pipe: add them to this
            // window and bring it to the front.
            SingleInstance.Serve(folders => Dispatcher.BeginInvoke(() =>
            {
                if (folders.Length > 0) view.AddFolders(folders);
                if (view.WindowState == WindowState.Minimized) view.WindowState = WindowState.Normal;
                view.Activate();
            }));
            if (fallback) view.Alert(studio.Tr("No se pudo abrir la actualización. Se inició la versión base.", "Update unavailable. Started the base version."), true);
            if (e.Args is ["--updated"]) view.Alert(studio.Tr("Versión activa · ", "Version active · ") + UpdateChecker.CurrentVersion);
            else if (e.Args.Length > 0) view.AddFolders(e.Args);
            view.StartUpdates();
            if (!OperatingSystem.IsWindows()) _ = System.Threading.Tasks.Task.Run(studio.Engine.RefreshDesktop);
            SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (studio.Prefs.Theme == 0 && WantsDark(0) != Dark)
                {
                    Theme(0);
                    view.RefreshAll();
                }
            });
        }
        catch (Exception ex) { if (e.Args is not (["--smoke-test"] or ["--smoke-test", _] or ["--page-test"])) MessageBox.Show(Localization.DefaultFor(System.Globalization.CultureInfo.CurrentUICulture).Friendly(ex), "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Error); Shutdown(1); }
    }

    /// <summary>On a drive Explorer passes "D:\", and Windows reads its last two characters as an escaped quote: it arrives as D:".</summary>
    internal static string FromExplorer(string folder) => folder is [_, ':', '"'] ? folder[..2] + "\\" : folder;

    public static bool Dark { get; private set; }
    public static int CurrentTheme { get; private set; }
    public static int CurrentAccent { get; private set; }
    static ResourceDictionary? themeResources;

    internal static Brush BrushFor(string key) => key.StartsWith('#')
        ? Studio.Art.Painter.Solid(Studio.Art.ColorsEx.Parse(key))
        : (Brush)Current.FindResource(key);

    private static bool WantsDark(int theme) => theme switch
    {
        1 or 4 or 5 => true,
        2 or 3 => false,
        _ => Desktop.PrefersDark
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
