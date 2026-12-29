using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Studio.App.Platform;

internal enum MenuConflict { Foreign, Duplicate }
internal sealed class MenuConflictException(MenuConflict conflict) : Exception(conflict.ToString())
{
    internal MenuConflict Conflict { get; } = conflict;
}

internal static class Desktop
{
    internal static Avalonia.RelativePoint Middle => Avalonia.RelativePoint.Center;
    internal static Avalonia.RelativePoint Origin(double x, double y) => new(x, y, Avalonia.RelativeUnit.Relative);
    internal static bool UsingKeyboard => Keyboard.UsingKeyboard;
    internal static DispatcherTimer Timer(TimeSpan interval, DispatcherPriority priority, EventHandler tick, Dispatcher dispatcher) => new(interval, priority, dispatcher, tick);
    internal static void ControlForeground(FrameworkElement element, System.Windows.Media.Brush ink)
    {
        if (element is Avalonia.Controls.Primitives.TemplatedControl control) control.Foreground = ink;
    }
    internal static int CompareFolderNames(string a, string b) =>
        System.Globalization.CultureInfo.CurrentCulture.CompareInfo.Compare(a, b, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering);
    internal static System.Windows.Media.Imaging.BitmapSource ReadFolderIcon(string folder) => Studio.Art.ShellIcon.Read(folder);
    internal const ModifierKeys SystemModifier = ModifierKeys.Meta;
    internal static KeyCode PressedKey(KeyEventArgs e) => e.Key;
    internal static bool PrefersDark => SystemParameters.PrefersDark;
    // An AppImage runs from a temporary mount. Entries must point to the file the user keeps.
    static string Program => Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } image && File.Exists(image) ? image : Environment.ProcessPath!;
    static FileManagerMenu Menu
    {
        get
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new(home, Studio.Core.Journal.LocalData, Program, OperatingSystem.IsMacOS(), Directory.Exists("/opt/cromaleta/extensions") && Program.StartsWith("/opt/cromaleta/", StringComparison.Ordinal));
        }
    }
    internal static bool MenuEnabled => Menu.Enabled;
    internal static void SetMenu(bool enable, Workspace vm)
    {
        var menu = Menu;
        if (!enable) { menu.Remove(); return; }
        if (menu.Enabled) throw new MenuConflictException(MenuConflict.Duplicate);
        menu.Install(vm.Language.Text("Cromaleta · Quick Paint"), vm.Language.Tr("Nueva carpeta con Cromaleta", "New folder with Cromaleta"));
    }

    static void Run(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program) { UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        Process.Start(start)?.Dispose();
    }
    static string Opener => OperatingSystem.IsMacOS() ? "/usr/bin/open" : "xdg-open";
    internal static void Open(string target) => Run(Opener, target);
    internal static async Task<IDataObject?> ReadClipboard(Avalonia.Controls.TopLevel window)
    {
        if (window.Clipboard is not { } board) return null;
        using var data = await board.TryGetDataAsync();
        if (data == null) return null;
        var files = DataObject.LocalPaths(await Avalonia.Input.AsyncDataTransferExtensions.TryGetFilesAsync(data));
        if (files is { Length: > 0 }) return new ClipboardItem(DataFormats.FileDrop, files);
        using var picture = await Avalonia.Input.AsyncDataTransferExtensions.TryGetBitmapAsync(data);
        if (picture == null) return null;
        var stream = new MemoryStream();
        picture.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        stream.Position = 0;
        return new ClipboardItem("PNG", stream);
    }

    sealed class ClipboardItem(string format, object data) : IDataObject
    {
        public bool GetDataPresent(string requested) => requested == format;
        public object? GetData(string requested) => GetDataPresent(requested) ? data : null;
    }

    internal static void Announce(FrameworkElement element, string words)
    {
        AutomationProperties.SetName(element, words);
        Appearance.Announce(element);
    }

    internal static void Copy(string text) => Clipboard.SetText(text);
    internal static void Reveal(string folder)
    {
        if (OperatingSystem.IsMacOS()) { Run(Opener, "-R", folder); return; }
        // The freedesktop interface selects the folder. Any manager without it still opens the parent.
        try
        {
            var start = new ProcessStartInfo("dbus-send") { UseShellExecute = false, RedirectStandardError = true };
            foreach (var a in new[] { "--session", "--print-reply", "--reply-timeout=3000", "--dest=org.freedesktop.FileManager1", "/org/freedesktop/FileManager1",
                "org.freedesktop.FileManager1.ShowItems", "array:string:" + new Uri(folder).AbsoluteUri.Replace(",", "%2C"), "string:" }) start.ArgumentList.Add(a);
            start.RedirectStandardOutput = true;
            using var call = Process.Start(start);
            if (call != null && call.WaitForExit(3500) && call.ExitCode == 0) return;
        }
        catch (System.ComponentModel.Win32Exception) { }
        Run(Opener, Path.GetDirectoryName(folder) ?? folder);
    }
}
