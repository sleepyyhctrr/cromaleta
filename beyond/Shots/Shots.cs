using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
#if !SKIA_SHOTS
using System.Windows.Controls;
#endif
using Studio.App;
using Studio.Art;
using Studio.Core;

// The same tour of the interface in both toolkits. Always on a temporary profile.
internal static partial class Shots
{
    static object? Call(object target, string method, params object?[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(target, args);
    static T Field<T>(object target, string field) =>
        (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;

    static void WaitFor(Func<bool> ready)
    {
        long end = Environment.TickCount64 + 10000;
        while (!ready() && Environment.TickCount64 < end) Pump(20);
        if (!ready()) throw new TimeoutException("The page did not settle.");
    }

    static IEnumerable<Button> Buttons(object node)
    {
        if (node is Button button && button.IsVisible && button.IsEnabled) yield return button;
        foreach (var child in Children(node))
            foreach (var nested in Buttons(child)) yield return nested;
    }

    static void Tour(string folder, string filter, UiLanguage language = UiLanguage.Spanish)
    {
        Directory.CreateDirectory(folder);
        var profile = Directory.CreateTempSubdirectory("Cromaleta-shots-");
        try
        {
            foreach (var (look, layout, theme, floating) in new[] { ("atelier", 1, 1, true), ("light", 1, 2, false), ("obsidian", 2, 4, true), ("orbit", 3, 3, false) })
            {
                if (filter.Length > 0 && !look.Contains(filter, StringComparison.Ordinal)) continue;
                var space = new Workspace(new Journal(Path.Combine(profile.FullName, look)));
                space.Prefs.Language = language;
                space.Prefs.WorkspaceLayout = layout;
                space.Prefs.Theme = theme;
                space.Prefs.Accent = 6;
                space.Prefs.MotionMode = 2;
                space.Prefs.StudioFloating = floating;
                space.Prefs.AutoUpdates = false;
                space.Prefs.Welcomed = true;
                space.Prefs.Presets.AddRange(Catalog.All.Take(3));
                Motion.Mode = 2;
                App.Theme(theme, 6);
                var window = new MainWindow(space) { Width = 1376, Height = 876 };
                Open(window);
                try { Capture(window, space, Path.Combine(profile.FullName, look + "-folders"), folder, look, layout); }
                finally { window.Close(); }
            }
        }
        finally { profile.Delete(true); }
    }

    static void Capture(MainWindow window, Workspace space, string work, string folder, string look, int layout)
    {
        void Shot(string name)
        {
            Console.WriteLine($"{look}-{name}");
            Save(window, Path.Combine(folder, $"{look}-{name}.png"));
            if (Environment.GetEnvironmentVariable("TREE") != null)
                Tree((FrameworkElement)window.Content!, Path.Combine(folder, $"{look}-{name}.txt"));
        }

        string[] paths = [.. new[] { "Fotos", "Documents", "Music", "Projects", "Work", "Travel" }.Select(name => Directory.CreateDirectory(Path.Combine(work, name)).FullName)];
        for (int i = 0; i < paths.Length; i++)
        {
            var file = Path.Combine(paths[i], "sample.txt");
            File.WriteAllText(file, "Cromaleta screenshot fixture");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddYears(-i));
        }

        window.AddFolders(paths);
        WaitFor(() => space.Checked.Count == paths.Length);
        foreach (int page in new[] { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10 })
        {
            window.Navigate(page);
            switch (page)
            {
                case 8: WaitFor(() => window.TimeReady); break;
                case 9: WaitFor(() => window.ImageReady); break;
                case 10:
                    var wardrobe = window.LoadWardrobe(work, resetOptions: true);
                    WaitFor(() => wardrobe.IsCompleted && window.WardrobeFullyRendered);
                    wardrobe.GetAwaiter().GetResult();
                    if (Field<IReadOnlyList<WardrobePiece>>(window, "wardrobePieces").Count != paths.Length)
                        throw new InvalidOperationException("The wardrobe did not load the sample folders.");
                    break;
            }
            Shot(page.ToString());
            if (page == 3)
            {
                for (int tool = 1; tool <= 7; tool++)
                {
                    if (tool == 6 && layout != 1) continue;
                    Call(window, "SelectTool", tool);
                    Shot($"3-tool{tool}");
                }
                var design = space.Current;
                var photo = window.TakePhotos([() => Painter.Png(Painter.Draw(design, 256))]);
                WaitFor(() => photo.IsCompleted);
                photo.GetAwaiter().GetResult();
                Shot("photo");
                space.Edit(design, false);
                Call(window, "SelectTool", 0);
            }
            if (page == 9)
            {
                window.ChooseWay(MainWindow.Way.Family);
                WaitFor(() => window.ImageReady);
                Shot("ideas-family");
                window.ChooseWay(MainWindow.Way.Rings);
                var rings = window.ReadRings(work);
                WaitFor(() => rings.IsCompleted && window.ImageReady);
                rings.GetAwaiter().GetResult();
                Shot("ideas-rings");
            }
        }

        window.Navigate(1);
        Call(window, "Apply", false, null);
        var overlay = Field<Border>(window, "overlay");
        WaitFor(() => overlay.IsVisible && !window.Working);
        WaitFor(() => Field<FolderPictures>(window, "pictures").Settled);
        Shot("review");
        Press(Buttons(overlay).Last());
        WaitFor(() => overlay.IsVisible && !window.Working && Buttons(overlay).Any(b => AutomationProperties.GetAutomationId(b) == "ResultTime"));
        WaitFor(() => Field<FolderPictures>(window, "pictures").Settled);
        Shot("result");
        Press(Buttons(overlay).Single(b => AutomationProperties.GetAutomationId(b) == "ResultTime"));
        WaitFor(() => window.TimeReady);
        Shot("time");
        Button FindAction(string id) => Buttons(window.Content!).Single(b => AutomationProperties.GetAutomationId(b) == id);
        Press(FindAction("TimeOrigin"));
        WaitFor(() => window.TimeReady);
        Press(FindAction("TimeGo"));
        Shot("time-confirm");
        Press(FindAction("TimeGo"));
        WaitFor(() => !window.Working && window.TimeReady);
        if (paths.Any(path => Directory.GetFileSystemEntries(path) is not [var file] ||
            Path.GetFileName(file) != "sample.txt" || File.ReadAllText(file) != "Cromaleta screenshot fixture"))
            throw new InvalidOperationException("The time machine did not restore the sample folders.");
        Shot("time-restored");
        Call(window, "Commands");
        Shot("commands");
    }
}
