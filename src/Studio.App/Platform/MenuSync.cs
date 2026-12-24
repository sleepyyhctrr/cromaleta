using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Studio.Core;

namespace Studio.App.Platform;

/// <summary>Keeps the Explorer menu in step with the library while a window is open. Every change of
/// favorites, presets or language is a save of the library, so the library file is what is watched and read.</summary>
internal static class MenuSync
{
    internal static void Attach(Application app, Workspace vm)
    {
        if (Installation.IsPackaged) return;   // the Store edition has no classic menu
        var journal = vm.Engine.History;
        var exe = Path.Combine(Installation.Root, "Cromaleta.exe");
        // A library that could not be read leaves this window with the defaults. They are not what the person chose.
        if (vm.RecoveryMessage != null) return;
        void Update(MenuSource known)
        {
            try { MenuStore.Update(Registry.CurrentUser, journal, exe, MenuSource.Saved(journal) ?? known); }
            catch (Exception ex) { journal.Log(ex); }   // the menu is a convenience: it never takes a window down
        }
        void Start()
        {
            var source = MenuSource.Of(vm);
            // Not a background thread: closing the app must not cut a write to the registry in half.
            var thread = new Thread(() => Update(source));
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        var later = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        later.Tick += (_, _) => { later.Stop(); Start(); };
        FileSystemWatcher? watcher = null;
        try
        {
            watcher = new FileSystemWatcher(journal.Root, "library.json") { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite };
            void Changed(object sender, FileSystemEventArgs e) => app.Dispatcher.BeginInvoke(() => { later.Stop(); later.Start(); });
            watcher.Created += Changed;
            watcher.Changed += Changed;
            watcher.Renamed += (sender, e) => Changed(sender, e);
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException) { journal.Log(ex); }
        app.Exit += (_, _) =>
        {
            watcher?.Dispose();
            // A favorite marked just before closing still reaches the menu.
            if (!later.IsEnabled) return;
            later.Stop();
            Update(MenuSource.Of(vm));
        };
        Start();
    }
}
