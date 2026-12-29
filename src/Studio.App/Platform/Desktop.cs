using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using Studio.Core;

namespace Studio.App.Platform;

// Everything the shared interface asks of the desktop. beyond/App/Platform has the Linux and macOS version.
internal static class Desktop
{
    internal static Point Middle => new(.5, .5);
    internal static Point Origin(double x, double y) => new(x, y);
    internal static bool UsingKeyboard => InputManager.Current.MostRecentInputDevice is KeyboardDevice;
    internal static DispatcherTimer Timer(TimeSpan interval, DispatcherPriority priority, EventHandler tick, Dispatcher dispatcher) => new(interval, priority, tick, dispatcher);
    internal static void ControlForeground(FrameworkElement element, System.Windows.Media.Brush ink)
    {
        if (element is System.Windows.Controls.Control control) control.Foreground = ink;
    }
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int StrCmpLogicalW(string a, string b);

    internal static int CompareFolderNames(string a, string b) => StrCmpLogicalW(a, b);
    internal static System.Windows.Media.Imaging.BitmapSource ReadFolderIcon(string folder) => Studio.Art.ShellIcon.ReadHighRes(folder);
    internal const ModifierKeys SystemModifier = ModifierKeys.Windows;
    internal static KeyCode PressedKey(KeyEventArgs e) => e.Key == KeyCode.System ? e.SystemKey : e.Key;
    internal static bool PrefersDark =>
        (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) as int? ?? 0) == 0;
    static string Executable => Path.Combine(Installation.Root, "Cromaleta.exe");
    internal static bool MenuEnabled => ContextMenu.State(Registry.CurrentUser, Executable) == MenuEntryState.Own;
    internal static void SetMenu(bool enable, Workspace vm)
    {
        if (enable) MenuStore.Enable(Registry.CurrentUser, vm.Engine.History, Executable, MenuSource.Of(vm));
        else MenuStore.Disable(Registry.CurrentUser, vm.Engine.History, Executable);
    }
    internal static void Open(string target) => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
    internal static void Copy(string text) => Clipboard.SetText(text);
    internal static void Reveal(string folder) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{folder}\"") { UseShellExecute = false })?.Dispose();
}
