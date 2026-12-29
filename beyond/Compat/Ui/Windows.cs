using Avalonia.VisualTree;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System.Reflection;
using System.Windows.Media.Imaging;
using Bitmap = Avalonia.Media.Imaging.Bitmap;

namespace System.Windows
{
    public enum WindowStyle { None, SingleBorderWindow }
    public enum ResizeMode { NoResize, CanMinimize, CanResize }

    public static class Modal
    {
        /// <summary>Waits for a task while the interface keeps working, as a WPF dialog does.</summary>
        public static T Wait<T>(Task<T> task)
        {
            if (!task.IsCompleted)
            {
                var frame = new DispatcherFrame();
                task.ContinueWith(_ => Dispatcher.UIThread.Post(() => frame.Continue = false), TaskScheduler.Default);
                Dispatcher.UIThread.PushFrame(frame);
            }
            return task.GetAwaiter().GetResult();
        }
    }

    public class Window : Avalonia.Controls.Window
    {
        const int Grip = 5;
        public Window()
        {
            Media.PixelText.Follow(this);
            Input.Mouse.Watch();
            Input.Keyboard.Watch(this);
            // WPF gives the keyboard to the window when nothing inside has it. Here the keys would go nowhere,
            // for example at startup or after the focused button is rebuilt.
            Focusable = true;
            FocusAdorner = null;
            LayoutUpdated += (_, _) => { if (IsActive && OpenedPopups.Count == 0 && FocusManager?.GetFocusedElement() == null) Focus(); };
            PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) StateChanged?.Invoke(this, EventArgs.Empty); };
            Opened += (_, _) =>
            {
                SourceInitialized?.Invoke(this, EventArgs.Empty);
                Dispatcher.UIThread.Post(() => ContentRendered?.Invoke(this, EventArgs.Empty), DispatcherPriority.ApplicationIdle);
            };
            AddHandler(PointerMovedEvent, (_, e) => ShowEdge(e), RoutingStrategies.Tunnel, true);
            AddHandler(PointerPressedEvent, (_, e) =>
            {
                if (!e.Properties.IsLeftButtonPressed || Edge(e.GetPosition(this)) is not { } edge) return;
                e.Handled = true;
                BeginResizeDrag(edge, e);
            }, RoutingStrategies.Tunnel);
        }
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Window);

        public event EventHandler? StateChanged, SourceInitialized, ContentRendered;
        internal bool CustomFrame
        {
            get;
            set { field = value; if (value) WindowDecorations = WindowDecorations.None; }
        }
        public WindowStyle WindowStyle { get; set { field = value; if (value == WindowStyle.None) CustomFrame = true; } } = WindowStyle.SingleBorderWindow;
        public ResizeMode ResizeMode { get; set { field = value; CanResize = value == ResizeMode.CanResize; } } = ResizeMode.CanResize;
        public bool AllowsTransparency
        {
            get;
            set { field = value; if (value) { TransparencyLevelHint = [WindowTransparencyLevel.Transparent]; CustomFrame = true; } }
        }
        public new Media.ImageSource? Icon
        {
            get;
            set
            {
                field = value;
                if (value is BitmapSource image) base.Icon = new WindowIcon(new MemoryStream(BitmapSource.ToPng(image)));
            }
        }
        public new Avalonia.Controls.Window? Owner { get; set; }
        public bool? DialogResult { get; set { field = value; Close(); } }
        // X11 reports a move later. Remember what was asked, so setting Left and then Top keeps both.
        PixelPoint? asked;
        PixelPoint Place { get => asked ?? Position; set { asked = value; Position = value; Dispatcher.UIThread.Post(() => asked = null, DispatcherPriority.Background); } }
        public double Left { get => Place.X / DesktopScaling; set => Place = Place.WithX((int)Math.Round(value * DesktopScaling)); }
        public double Top { get => Place.Y / DesktopScaling; set => Place = Place.WithY((int)Math.Round(value * DesktopScaling)); }

        // Bounds is updated after the children, but they already ask for the new size.
        public double ActualWidth => IsVisible ? ClientSize.Width : 0;
        public double ActualHeight => IsVisible ? ClientSize.Height : 0;
        public object FindResource(string key) => ElementExtensions.FindResource(this, key);

        public bool SnapsToDevicePixels { get => true; set { } }
        public bool AllowDrop { get => DragDrop.GetAllowDrop(this); set => DragDrop.SetAllowDrop(this, value); }
        public Hook<DragEventHandler> PreviewDragEnter { get => ElementExtensions.get_PreviewDragEnter(this); set { } }
        public Hook<DragEventHandler> PreviewDragLeave { get => ElementExtensions.get_PreviewDragLeave(this); set { } }
        public Hook<DragEventHandler> PreviewDragOver { get => ElementExtensions.get_PreviewDragOver(this); set { } }
        public Hook<DragEventHandler> Drop { get => ElementExtensions.get_Drop(this); set { } }
        public Hook<EventHandler<KeyEventArgs>> PreviewKeyDown { get => ElementExtensions.get_PreviewKeyDown(this); set { } }

        public new bool? ShowDialog()
        {
            var frame = new DispatcherFrame();
            Closed += (_, _) => frame.Continue = false;
            if (Owner is { IsVisible: true } owner) _ = ShowDialog(owner); else Show();
            Dispatcher.UIThread.PushFrame(frame);
            return DialogResult;
        }
        public void DragMove() { if (Input.Mouse.Pressed is { } e && WindowState != WindowState.FullScreen) BeginMoveDrag(e); }

        WindowEdge? Edge(Point p)
        {
            if (!CustomFrame || !CanResize || WindowState != WindowState.Normal || AllowsTransparency) return null;
            bool w = p.X < Grip, e = p.X >= ClientSize.Width - Grip, n = p.Y < Grip, s = p.Y >= ClientSize.Height - Grip;
            return (n, s, w, e) switch
            {
                (true, _, true, _) => WindowEdge.NorthWest, (true, _, _, true) => WindowEdge.NorthEast,
                (_, true, true, _) => WindowEdge.SouthWest, (_, true, _, true) => WindowEdge.SouthEast,
                (true, _, _, _) => WindowEdge.North, (_, true, _, _) => WindowEdge.South,
                (_, _, true, _) => WindowEdge.West, (_, _, _, true) => WindowEdge.East, _ => null
            };
        }
        WindowEdge? shown;
        void ShowEdge(PointerEventArgs e)
        {
            var edge = e.Pointer.Captured == null || shown != null ? Edge(e.GetPosition(this)) : null;
            if (edge == shown) return;
            shown = edge;
            Cursor = edge switch
            {
                null => null,
                WindowEdge.North or WindowEdge.South => new Cursor(StandardCursorType.SizeNorthSouth),
                WindowEdge.West or WindowEdge.East => new Cursor(StandardCursorType.SizeWestEast),
                WindowEdge.NorthWest => new Cursor(StandardCursorType.TopLeftCorner),
                WindowEdge.NorthEast => new Cursor(StandardCursorType.TopRightCorner),
                WindowEdge.SouthWest => new Cursor(StandardCursorType.BottomLeftCorner),
                _ => new Cursor(StandardCursorType.BottomRightCorner)
            };
        }
    }

    public sealed class StartupEventArgs(string[] args) : EventArgs { public string[] Args => args; }
    public sealed class DispatcherUnhandledExceptionEventArgs(Exception exception) : EventArgs
    {
        public Exception Exception => exception;
        public bool Handled { get; set; }
    }

    public abstract class Application : Avalonia.Application
    {
        public new static Application? Current => Avalonia.Application.Current as Application;
        IClassicDesktopStyleApplicationLifetime? Desktop => ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        public Avalonia.Controls.Window? MainWindow { get => Desktop?.MainWindow; set { if (Desktop is { } d) d.MainWindow = value; } }
        public Dispatcher Dispatcher => Dispatcher.UIThread;
        public event EventHandler<DispatcherUnhandledExceptionEventArgs>? DispatcherUnhandledException;

        static Application()
        {
            // WPF registers this scheme for embedded files.
            if (!UriParser.IsKnownScheme("pack")) UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
            ThumbExtensions.Register();
        }
        protected virtual void OnStartup(StartupEventArgs e) { }
        public void Shutdown(int code = 0) => Dispatcher.UIThread.Post(() => { if (Desktop is { } d) d.Shutdown(code); else Environment.Exit(code); }, DispatcherPriority.Send);
        public object FindResource(string key) => TryGetResource(key, null, out var value) && value != null ? value : throw new KeyNotFoundException(key);

        public override void OnFrameworkInitializationCompleted()
        {
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                var args = new DispatcherUnhandledExceptionEventArgs(e.Exception);
                DispatcherUnhandledException?.Invoke(this, args);
                e.Handled = args.Handled;
            };
            base.OnFrameworkInitializationCompleted();
            // Start once the loop is running, so a dialog can be shown and the exit code is kept.
            if (Desktop is { } desktop) Dispatcher.UIThread.Post(() => OnStartup(new StartupEventArgs(desktop.Args ?? [])), DispatcherPriority.Send);
        }

        /// <summary>Loads a drawing embedded in the application, by the last part of its address.</summary>
        public static object LoadComponent(Uri address)
        {
            using var stream = Embedded(address);
            return Media.DrawingImage.Load(stream);
        }
        internal static Stream Embedded(Uri address)
        {
            string name = address.OriginalString[(address.OriginalString.LastIndexOf('/') + 1)..];
            return Assembly.GetEntryAssembly()?.GetManifestResourceStream(name) ?? Avalonia.Application.Current?.GetType().Assembly.GetManifestResourceStream(name)
                ?? throw new FileNotFoundException(name);
        }
    }

    public static class SystemParameters
    {
        static Screen? Primary => (Application.Current?.MainWindow ?? Windows.FirstOrDefault())?.Screens is { } s ? s.Primary ?? s.All.FirstOrDefault() : null;
        static IEnumerable<Avalonia.Controls.Window> Windows => (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows ?? [];
        static Screens? probe;
        /// <summary>The usable part of the primary screen, in device-independent units.</summary>
        public static Rect WorkArea
        {
            get
            {
                var screen = Primary;
                if (screen == null) { probe ??= new Avalonia.Controls.Window().Screens; screen = probe.Primary ?? probe.All.FirstOrDefault(); }
                if (screen == null) return new Rect(0, 0, 1280, 800);
                var a = screen.WorkingArea;
                return new Rect(a.X / screen.Scaling, a.Y / screen.Scaling, a.Width / screen.Scaling, a.Height / screen.Scaling);
            }
        }
        static PlatformColorValues? Colors => Avalonia.Application.Current?.PlatformSettings?.GetColorValues();
        public static Color AccentColor => Colors is { } colors ? Color.FromArgb(colors.AccentColor1.A, colors.AccentColor1.R, colors.AccentColor1.G, colors.AccentColor1.B) : Color.FromUInt32(0xFF0078D4);
        public static bool HighContrast => Colors?.ContrastPreference == ColorContrastPreference.High;
        public static bool ClientAreaAnimation { get; set; } = true;
        public static double MinimumHorizontalDragDistance => 4;
        public static double MinimumVerticalDragDistance => 4;
        public static bool PrefersDark => Colors?.ThemeVariant != PlatformThemeVariant.Light;
        public static event EventHandler? Changed
        {
            add { if (Avalonia.Application.Current?.PlatformSettings is { } p) p.ColorValuesChanged += (_, _) => value?.Invoke(null, EventArgs.Empty); }
            remove { }
        }
    }

    // Other systems publish one contrast preference, not a palette. These are the standard pairs.
    public static class SystemColors
    {
        public static Color AccentColor => SystemParameters.AccentColor;
        static Color Pick(uint dark, uint light) => Color.FromUInt32(SystemParameters.PrefersDark ? dark : light);
        public static Color WindowColor => Pick(0xFF000000, 0xFFFFFFFF);
        public static Color WindowTextColor => Pick(0xFFFFFFFF, 0xFF000000);
        public static Color HighlightColor => Pick(0xFF1AEBFF, 0xFF37006E);
        public static Color HighlightTextColor => Pick(0xFF000000, 0xFFFFFFFF);
        public static Color GrayTextColor => Pick(0xFFC8C8C8, 0xFF3C3C3C);
        public static Color ControlColor => Pick(0xFF000000, 0xFFFFFFFF);
        public static Color ControlTextColor => Pick(0xFFFFFFFF, 0xFF000000);
    }

    public static class Clipboard
    {
        public static void SetText(string text)
        {
            var root = (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows.LastOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;
            if (root?.Clipboard is { } board) _ = Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(board, text);
        }
    }

    public enum MessageBoxButton { OK, YesNo }
    public enum MessageBoxImage { None, Warning, Error, Information, Question }
    public enum MessageBoxResult { None, OK, Yes, No }
    public static class MessageBox
    {
        public static MessageBoxResult Show(string text, string caption, MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None)
        {
            var result = buttons == MessageBoxButton.OK ? MessageBoxResult.OK : MessageBoxResult.No;
            var window = new Window
            {
                Title = caption, SizeToContent = SizeToContent.WidthAndHeight, CanResize = false, MinWidth = 300, MaxWidth = 520,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, FontFamily = new Media.FontFamily("Cromaleta Sans"), FontSize = 13
            };
            if (Application.Current is { } app && app.TryGetResource("Panel", null, out var paper) && app.TryGetResource("Text", null, out var ink))
                (window.Background, window.Foreground) = (paper as Avalonia.Media.IBrush, ink as Avalonia.Media.IBrush);
            var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 18, 0, 0) };
            void Option(string label, MessageBoxResult value, bool primary)
            {
                var button = new Button { Content = label, IsDefault = primary, IsCancel = !primary || buttons == MessageBoxButton.OK, MinWidth = 80, HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center };
                button.Click += (_, _) => { result = value; window.Close(); };
                if (primary && Application.Current is { } app && app.TryGetResource("CtaBg", null, out var fill) && app.TryGetResource("CtaFg", null, out var label2))
                    (button.Background, button.Foreground) = (fill as Avalonia.Media.IBrush, label2 as Avalonia.Media.IBrush);
                row.Children.Add(button);
            }
            if (buttons == MessageBoxButton.OK) Option("OK", MessageBoxResult.OK, true);
            else { Option("Yes", MessageBoxResult.Yes, true); Option("No", MessageBoxResult.No, false); }
            window.Content = new StackPanel { Margin = new Thickness(22), Children = { new TextBlock { Text = text, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, row } };
            window.ShowDialog();
            return result;
        }
    }
}

namespace System.Windows.Shell
{
    // Avalonia draws no caption for this application. The window handles its own edges.
    public sealed class WindowChrome
    {
        public double CaptionHeight { get; set; }
        public Thickness GlassFrameThickness { get; set; }
        public Thickness ResizeBorderThickness { get; set; }
        public CornerRadius CornerRadius { get; set; }
        public bool UseAeroCaptionButtons { get; set; }
        public static void SetWindowChrome(Window window, WindowChrome chrome) => window.CustomFrame = true;
    }
}

namespace System.Windows.Media
{
    public enum BitmapScalingMode { Unspecified, HighQuality }
    public enum TextFormattingMode { Ideal, Display }
    public static class RenderOptions
    {
        public static Interop.RenderMode ProcessRenderMode { get; set; }
        public static void SetBitmapScalingMode(Visual target, BitmapScalingMode mode) =>
            Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(target, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
    }
    public static class TextOptions { public static void SetTextFormattingMode(Visual target, TextFormattingMode mode) { } }
    public readonly record struct DpiScale(double DpiScaleX, double DpiScaleY) { public double PixelsPerDip => DpiScaleY; }
    public static class VisualTreeHelper
    {
        public static Visual? GetParent(Visual element) => element.GetVisualParent();
        public static int GetChildrenCount(Visual element) => element.GetVisualChildren().Count();
        public static Visual GetChild(Visual element, int index) => element.GetVisualChildren().ElementAt(index);
        public static DpiScale GetDpi(Visual visual) { double s = TopLevel.GetTopLevel(visual)?.RenderScaling ?? 1; return new(s, s); }
    }
}
namespace System.Windows.Interop { public enum RenderMode { Default, SoftwareOnly } }

namespace Microsoft.Win32
{
    public abstract class CommonDialog
    {
        public string Title { get; set; } = "";
        protected static FilePickerFileType[] Types(string filter)
        {
            var parts = filter.Split('|');
            return [.. parts.Chunk(2).Where(p => p.Length == 2).Select(p => new FilePickerFileType(p[0]) { Patterns = p[1].Split(';') })];
        }
        protected static string[] Local(IEnumerable<IStorageItem> items) => [.. items.Select(i => i.TryGetLocalPath()).OfType<string>().Select(p => p.Length > 1 ? Path.TrimEndingDirectorySeparator(p) : p)];
        protected abstract Task<bool> Run(IStorageProvider provider);
        public bool? ShowDialog(Avalonia.Controls.Window? owner = null)
        {
            owner ??= System.Windows.Application.Current?.MainWindow;
            return owner != null && System.Windows.Modal.Wait(Run(owner.StorageProvider));
        }
    }
    public sealed class OpenFolderDialog : CommonDialog
    {
        public bool Multiselect { get; set; }
        public string InitialDirectory { get; set; } = "";
        public string[] FolderNames { get; private set; } = [];
        public string FolderName => FolderNames.FirstOrDefault() ?? "";
        protected override async Task<bool> Run(IStorageProvider provider)
        {
            // GTK can open on an empty Recent list in a fresh session. Start with browsable folders.
            var directory = InitialDirectory;
            if (string.IsNullOrEmpty(directory) && OperatingSystem.IsLinux())
                directory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var start = !string.IsNullOrEmpty(directory) ? await provider.TryGetFolderFromPathAsync(directory) : null;
            FolderNames = Local(await provider.OpenFolderPickerAsync(new() { Title = Title, AllowMultiple = Multiselect, SuggestedStartLocation = start }));
            return FolderNames.Length > 0;
        }
    }
    public sealed class OpenFileDialog : CommonDialog
    {
        public string Filter { get; set; } = "";
        public bool Multiselect { get; set; }
        public bool CheckFileExists { get; set; }
        public string[] FileNames { get; private set; } = [];
        public string FileName => FileNames.FirstOrDefault() ?? "";
        protected override async Task<bool> Run(IStorageProvider provider)
        {
            FileNames = Local(await provider.OpenFilePickerAsync(new() { Title = Title, AllowMultiple = Multiselect, FileTypeFilter = Types(Filter) }));
            return FileNames.Length > 0;
        }
    }
    public sealed class SaveFileDialog : CommonDialog
    {
        public int FilterIndex { get; set; } = 1;
        public string Filter { get; set; } = "";
        public string FileName { get; set; } = "";
        public string DefaultExt { get; set; } = "";
        public bool AddExtension { get; set; } = true;
        public bool OverwritePrompt { get; set; } = true;
        protected override async Task<bool> Run(IStorageProvider provider)
        {
            var types = Types(Filter);
            string extension = DefaultExt.Length > 0 ? DefaultExt.TrimStart('.') : types.FirstOrDefault()?.Patterns?.FirstOrDefault()?.TrimStart('*', '.') ?? "";
            var file = await provider.SaveFilePickerAsync(new() { Title = Title, SuggestedFileName = FileName, DefaultExtension = extension, FileTypeChoices = types, ShowOverwritePrompt = OverwritePrompt });
            if (file?.TryGetLocalPath() is not { } path) return false;
            var suffix = Path.GetExtension(path);
            int match = Array.FindIndex(types, type => type.Patterns?.Contains("*" + suffix, StringComparer.OrdinalIgnoreCase) == true);
            if (match >= 0) FilterIndex = match + 1;
            FileName = AddExtension && extension.Length > 0 && !Path.HasExtension(path) ? path + "." + extension : path;
            return true;
        }
    }
    public class UserPreferenceChangedEventArgs : EventArgs;
    public delegate void UserPreferenceChangedEventHandler(object? sender, UserPreferenceChangedEventArgs e);
    public static class SystemEvents
    {
        static bool wired;
        static UserPreferenceChangedEventHandler? handlers;
        public static event UserPreferenceChangedEventHandler? UserPreferenceChanged
        {
            add
            {
                handlers += value;
                if (wired) return;
                wired = true;
                System.Windows.SystemParameters.Changed += (_, _) => handlers?.Invoke(null, new());
            }
            remove => handlers -= value;
        }
    }
}
