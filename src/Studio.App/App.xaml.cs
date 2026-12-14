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
                    MessageBox.Show(args.Exception.Message, "Cromaleta", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                view.Alert(args.Exception.Message, true);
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
    private static bool WantsDark(int theme) => theme == 1 || theme == 0 &&
        (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) as int? ?? 0) == 0;

    public static void Theme(int theme)
    {
        Dark = WantsDark(theme);
        string[] names = ["Canvas", "Panel", "Rail", "Card", "Field", "Line", "Text", "Muted", "Accent", "Primary", "Tint", "Hover", "Danger", "Good", "Grid", "Quiet"];
        string[] palette = Dark
            ? ["#111219", "#181A23", "#161720", "#1B1D28", "#20222E", "#303240", "#F4F4FA", "#ACAFBF", "#B8A2FF", "#7552DA", "#30274B", "#12C1B8FF", "#FFA5A5", "#73E1BD", "#3D3B4D", "#878B9F"]
            : ["#F7F7FB", "#FFFFFF", "#F0F0F7", "#FFFFFF", "#F6F6FB", "#DFDFEB", "#1A1A2A", "#58596C", "#6341BB", "#6845CB", "#ECE7FF", "#13583BB4", "#AA2541", "#00765F", "#DAD8E8", "#6B6D80"];
        for (int i = 0; i < names.Length; i++)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(palette[i]));
            brush.Freeze();
            Current.Resources[names[i]] = brush;
        }
    }
}
