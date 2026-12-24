using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Studio.App;
using Studio.Art;
using Studio.Core;

internal static partial class Program
{
    // My folders shelf and before/after review, over temporary folders only.
    static void VerifyFolders(Workspace w, string output, Action<int> wait, string temp)
    {
        Motion.Mode = 2;
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Accent) = (1, true, false, true, 6);
        w.Prefs.Language = UiLanguage.Spanish;
        w.Prefs.Theme = 1;
        w.Prefs.Welcomed = true;
        MainWindow bench = null!;
        string? lockedIni = null;
        string? foreignDir = null;

        static void Need(bool ok, string msg) { if (!ok) throw new Exception(msg); }
        void Open(double width = 1340, double height = 862)
        {
            App.Theme(w.Prefs.Theme, w.Prefs.Accent);
            bench = new MainWindow(w)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -3800, Top = 30, Width = width, Height = height,
                ShowInTaskbar = false, ShowActivated = false
            };
            bench.Show(); wait(260);
        }
        void Page(int index)
        {
            bench.UpdateLayout();
            string name = bench.PageName(index);
            (Descendants<Button>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetName(b) == name)
                ?? throw new Exception("Not in rail: " + name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(120);
        }
        void Until(Func<bool> done, string what, int max = 800)
        {
            for (int i = 0; i < max && !done(); i++) wait(25);
            if (!done()) throw new TimeoutException(what);
        }
        void Rest() => Until(() => bench.FoldersSettled && !bench.Working, "folders settled");
        FrameworkElement? Seek(string id) { bench.UpdateLayout(); return Descendants<FrameworkElement>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == id); }
        IEnumerable<Button> VisibleButtons() => Descendants<Button>(bench).Where(b => b.IsVisible && b.IsEnabled);
        void PressId(string id)
        {
            Until(() => VisibleButtons().Any(b => AutomationProperties.GetAutomationId(b) == id), "button " + id);
            VisibleButtons().Last(b => AutomationProperties.GetAutomationId(b) == id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(120);
        }
        void PressLabel(string name)
        {
            Until(() => VisibleButtons().Any(b => AutomationProperties.GetName(b) == name || b.Content as string == name), "button " + name);
            VisibleButtons().Last(b => AutomationProperties.GetName(b) == name || b.Content as string == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(150);
        }
        Button? PopupButton(string id) => PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Select(s => s.RootVisual).Where(v => v != null && v != bench)
            .SelectMany(v => Descendants<Button>(v!)).FirstOrDefault(b => AutomationProperties.GetAutomationId(b) == id);
        void ClickMenu(string id)
        {
            PressId("FoldersMore");
            Until(() => PopupButton(id) != null, "menu item " + id);
            var item = PopupButton(id)!;
            Need(item.IsEnabled, "Menu item disabled: " + id);
            item.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            wait(150);
        }
        void Shot(string name) { Rest(); wait(120); ShotWindow(bench, output, "folders-" + name); }
        void CheckAccessibleNames()
        {
            foreach (var c in Descendants<Control>(bench).Where(c => c.IsVisible && c is Button or CheckBox or RadioButton or Slider))
                Need(!string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)) || c is CheckBox { Content: string { Length: > 0 } },
                    "No accessible name: " + AutomationProperties.GetAutomationId(c));
        }

        try
        {
            // 1. Empty state: understandable on its own with drop target and before/after preview.
            Open();
            Page(1);
            Rest();
            Need(Seek("FoldersPick") != null, "Missing FoldersPick on empty page");
            Need(Seek("FoldersAll") == null, "Selection bar must stay hidden when empty");
            CheckAccessibleNames();
            Shot("empty");

            // 2. Normal folders + duplicate folder names (twins).
            string rootA = Directory.CreateDirectory(Path.Combine(temp, "Trabajo")).FullName;
            string rootB = Directory.CreateDirectory(Path.Combine(temp, "Personal")).FullName;
            string[] names = ["Apuntes", "Casa", "Clientes", "Código", "Diseño", "Facturas", "Fotos", "Libros", "Música", "Proyectos"];
            string[] dirs = [.. names.Select(n => Directory.CreateDirectory(Path.Combine(rootA, n)).FullName)];
            string twinA = Directory.CreateDirectory(Path.Combine(rootA, "Notas")).FullName;
            string twinB = Directory.CreateDirectory(Path.Combine(rootB, "Notas")).FullName;
            bench.AddFolders([.. dirs, twinA, twinB]);
            Until(() => bench.FolderList != null && bench.FolderList.Seen.Count == 12, "12 folder tiles");
            Rest();
            Need(bench.FolderList!.Tagged, "Duplicate names must enable parent subtitles");
            var twinTiles = bench.FolderList.Seen.Where(t => t.Title.Text == "Notas").ToArray();
            Need(twinTiles.Length == 2 && twinTiles.All(t => t.Place.Visibility == Visibility.Visible && t.Place.Text.Length > 0),
                "Duplicate folder names must display parent subtitle");
            Need(twinTiles.Select(t => t.Place.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 2,
                "Twin subtitles must distinguish parents");

            // 3. Explorer selection: click, Ctrl+click, Shift+click, Ctrl+A, arrows, Space, type-ahead, marquee, Del.
            var shelf = bench.FolderList;
            shelf.Press(0, ModifierKeys.None);
            Need(w.Checked.Count == 1 && w.Checked.Contains(w.Folders[0]), "Single click selection");
            shelf.Press(2, ModifierKeys.Control);
            Need(w.Checked.Count == 2 && w.Checked.Contains(w.Folders[0]) && w.Checked.Contains(w.Folders[2]), "Ctrl+click selection");
            shelf.Press(5, ModifierKeys.Shift);
            Need(w.Checked.Count == 4 && Enumerable.Range(2, 4).All(i => w.Checked.Contains(w.Folders[i])), "Shift+click range");
            shelf.Strike(Key.A, ModifierKeys.Control);
            Need(w.Checked.Count == 12, "Ctrl+A must select all");
            shelf.Press(0, ModifierKeys.None);
            Need(shelf.Strike(Key.Right, ModifierKeys.None) && w.Checked.Count == 1 && w.Checked.Contains(w.Folders[1]), "Right arrow");
            Need(shelf.Strike(Key.Space, ModifierKeys.None) && w.Checked.Count == 0, "Space toggles off");
            Need(shelf.Strike(Key.Space, ModifierKeys.None) && w.Checked.Count == 1, "Space toggles on");
            shelf.Type("F", Environment.TickCount64);
            Need(w.Checked.Count == 1 && Path.GetFileName(w.Checked.Single()).StartsWith("F", StringComparison.OrdinalIgnoreCase), "Type-ahead");
            shelf.Encircle(new Rect(0, 0, 2000, 2000));
            Need(w.Checked.Count == 12, "Marquee encircle all");

            // Del removes selected folder from list without touching disk.
            shelf.Press(0, ModifierKeys.None);
            string removed = w.Folders[0];
            Need(shelf.Strike(Key.Delete, ModifierKeys.None), "Delete key handled");
            Need(w.Folders.Count == 11 && !w.Folders.Contains(removed) && Directory.Exists(removed), "Del removes from list only");
            bench.AddFolders([removed]);
            Until(() => w.Folders.Count == 12 && bench.FolderList!.Seen.Count == 12, "re-added folder");
            shelf = bench.FolderList!;

            // 4. Pin / unpin: pinned tile keeps its design while shared tiles follow w.Edit.
            int photosIdx = w.Folders.FindIndex(f => Path.GetFileName(f) == "Fotos");
            int viajesIdx = w.Folders.FindIndex(f => Path.GetFileName(f) == "Libros");
            w.Edit(Catalog.All.First(d => d.English == "Camera Lens" || d.Symbol == "camera"));
            wait(120);
            shelf.Press(photosIdx, ModifierKeys.None);
            PressId("FoldersPin");
            w.Edit(Catalog.All.First(d => d.English == "Briefcase" || d.Symbol == "brief"));
            wait(120);
            shelf.Press(viajesIdx, ModifierKeys.None);
            PressId("FoldersPin");
            w.Edit(Catalog.All.First(d => d.English == "Projects"));
            shelf.Strike(Key.A, ModifierKeys.Control);
            shelf.Press(0, ModifierKeys.Control);
            shelf.Press(4, ModifierKeys.Control);
            shelf.Press(9, ModifierKeys.Control);
            Rest(); wait(150);
            var seen = shelf.Seen;
            var beforeEdit = seen.Select(t => t.Now.Source).ToArray();
            int pinnedCount = seen.Count(t => t.Pin.Visibility == Visibility.Visible);
            Need(pinnedCount == 2, $"Expected 2 pinned tiles, got {pinnedCount}");
            w.Edit(Catalog.All.First(d => d.English == "Music"));
            Rest(); wait(150);
            int unchanged = seen.Where((t, i) => ReferenceEquals(t.Now.Source, beforeEdit[i])).Count();
            int sharedCount = seen.Count(t => t.Chosen && t.Pin.Visibility != Visibility.Visible);
            Need(unchanged == 12 - sharedCount, $"Expected {12 - sharedCount} unchanged tiles (unselected + pinned), got {unchanged}");
            w.Edit(Catalog.All.First(d => d.English == "Projects"));
            Rest(); wait(150);
            CheckAccessibleNames();
            Shot("dark");

            // Context menu via Apps key
            Need(shelf.Strike(Key.Apps, ModifierKeys.None), "Apps key opens context menu");
            Until(() => PopupButton("FoldersMenuPin") != null, "context menu item");
            var openPopup = PresentationSource.CurrentSources.Cast<PresentationSource>()
                .Select(s => s.RootVisual).OfType<FrameworkElement>().FirstOrDefault(v => v != bench && Descendants<Button>(v).Any(b => AutomationProperties.GetAutomationId(b) == "FoldersMenuPin"));
            Need(openPopup != null, "Context menu popup missing");
            openPopup!.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(openPopup)!, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            wait(120);

            // Narrow 960x640 dark
            bench.Width = 960; bench.Height = 640; wait(200);
            Shot("960");
            bench.Width = 1340; bench.Height = 862; wait(200);

            // 5. Before -> after Review modal with foreign icon, Internet desktop.ini, read-only blocked desktop.ini, and Git repo.
            string special = Directory.CreateDirectory(Path.Combine(temp, "Especiales")).FullName;
            string plain = Directory.CreateDirectory(Path.Combine(special, "Normal")).FullName;
            foreignDir = Directory.CreateDirectory(Path.Combine(special, "Ajena")).FullName;
            File.WriteAllBytes(Path.Combine(foreignDir, "other.ico"), Painter.Ico(Catalog.All[5]));
            File.WriteAllText(Path.Combine(foreignDir, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=other.ico,0\r\n");
            File.SetAttributes(foreignDir, FileAttributes.Directory | FileAttributes.ReadOnly);

            string webDir = Directory.CreateDirectory(Path.Combine(special, "Descargada")).FullName;
            string webIni = Path.Combine(webDir, "desktop.ini");
            File.WriteAllText(webIni, "[.ShellClassInfo]\r\nIconResource=\\\\server\\share\\x.dll,3\r\n");
            File.WriteAllText(webIni + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://example.invalid/a.zip\r\n");

            string lockedDir = Directory.CreateDirectory(Path.Combine(special, "Bloqueada")).FullName;
            lockedIni = Path.Combine(lockedDir, "desktop.ini");
            File.WriteAllText(lockedIni, "[.ShellClassInfo]\r\n");

            string gitRepo = Directory.CreateDirectory(Path.Combine(special, "Repo")).FullName;
            Directory.CreateDirectory(Path.Combine(gitRepo, ".git", "info"));

            ClickMenu("FoldersClear");
            bench.AddFolders([plain, foreignDir, webDir, lockedDir, gitRepo]);
            Until(() => bench.FolderList != null && bench.FolderList.Seen.Count == 5 && w.Checked.Count == 5, "5 special folders");
            // Make desktop.ini read-only after adding so Review must catch and explain the blocked folder.
            File.SetAttributes(lockedIni, FileAttributes.ReadOnly);
            Rest();
            PressLabel("Aplicar cambios");
            Until(() => Seek("PairSheet") != null, "Review PairSheet missing");
            Rest(); wait(150);
            var notices = Descendants<TextBlock>(bench).Where(t => t.IsVisible && AutomationProperties.GetAutomationId(t) == "Notice").Select(t => t.Text).ToArray();
            Need(notices.Any(n => n.Contains("Bloqueada")), "Missing blocked folder notice: " + string.Join(" | ", notices));
            Need(notices.Any(n => n.Contains("2 pierden el icono de otro programa") || n.Contains("Ajena")), "Missing foreign icon notice: " + string.Join(" | ", notices));
            Need(notices.Any(n => n.Contains("Descargada")), "Missing Internet desktop.ini notice: " + string.Join(" | ", notices));
            Need(notices.Any(n => n.Contains("Git")), "Missing Git notice: " + string.Join(" | ", notices));
            Need(Seek("ReviewKept") != null, "Missing backup notice");
            var pairSheet = Seek("PairSheet")!;
            Need(Descendants<Image>(pairSheet).Count(img => img.IsVisible && img.Source != null) >= 6, "Missing before/after images in review");
            Shot("review");

            // 6. Apply -> Result dialog -> Reset -> exact restore.
            PressLabel("Aplicar a 4");
            Until(() => Seek("ResultTime") != null, "Result dialog missing");
            Rest(); wait(150);
            Need(File.Exists(Path.Combine(plain, "desktop.ini")) && File.Exists(Path.Combine(gitRepo, "desktop.ini")), "Apply wrote desktop.ini");
            Need(!File.Exists(webIni + ":Zone.Identifier"), "Internet mark removed after confirmation");
            PressLabel("Cerrar");
            wait(160);

            ClickMenu("FoldersReset");
            Until(() => Seek("ResetWords") != null, "Reset confirmation missing");
            Rest();
            PressLabel("Restaurar");
            Until(() => Seek("ResetWords") == null && !bench.Working, "Reset finished");
            Need(!File.Exists(Path.Combine(plain, "desktop.ini")) && !File.Exists(Path.Combine(gitRepo, "desktop.ini")), "Plain/Git folders restored cleanly");

            // 7. 300-folder virtualization stress test.
            string root300 = Directory.CreateDirectory(Path.Combine(temp, "Trescientas")).FullName;
            string[] many = [.. Enumerable.Range(1, 300).Select(i => Directory.CreateDirectory(Path.Combine(root300, $"Carpeta {i:D3}")).FullName)];
            ClickMenu("FoldersClear");
            bench.AddFolders(many);
            Until(() => w.Folders.Count == 300 && bench.FolderList != null && bench.FolderList.Seen.Count > 0, "300 folders loaded");
            Rest(); wait(150);
            int seenCount = bench.FolderList!.Seen.Count;
            Need(seenCount < 60, $"Expected virtualized shelf (<60 tiles), got {seenCount}");
            bench.FolderList.Reveal(250);
            wait(150); Rest();
            Need(bench.FolderList.Seen.Any(t => t.Index >= 240), "Scrolling must materialize lower tiles");
            Need(bench.FolderList.Seen.Count < 60, $"Expected virtualized shelf after scroll (<60), got {bench.FolderList.Seen.Count}");
            Console.WriteLine($"OK · 300 folders virtualized ({seenCount} tiles materialized)");

            bench.Close();

            // 8. Light/ES, High Contrast/ES, English, and Simplified Chinese captures over the 12-folder shelf.
            foreach (var (lang, theme, contrast, tag) in new[]
            {
                (UiLanguage.Spanish, 2, false, "light"),
                (UiLanguage.Spanish, 1, true, "contrast"),
                (UiLanguage.English, 1, false, "en"),
                (UiLanguage.SimplifiedChinese, 1, false, "zh")
            })
            {
                w.Prefs.Language = lang;
                w.Prefs.Theme = theme;
                w.Folders.Clear(); w.Checked.Clear(); w.Assigned.Clear();
                Appearance.ForcedContrast = contrast ? true : null;
                Open();
                Page(1);
                bench.AddFolders([.. dirs, twinA, twinB]);
                Until(() => bench.FolderList != null && bench.FolderList.Seen.Count == 12, "12 tiles for " + tag);
                bench.FolderList!.Press(photosIdx, ModifierKeys.None);
                PressId("FoldersPin");
                bench.FolderList.Strike(Key.A, ModifierKeys.Control);
                bench.FolderList.Press(0, ModifierKeys.Control);
                bench.FolderList.Press(4, ModifierKeys.Control);
                Rest(); wait(150);
                CheckAccessibleNames();
                Shot(tag);
                bench.Close();
            }
            Console.WriteLine("OK · folders empty, twins, Explorer selection, pin/unpin, menu, review, apply, reset, 300 virtualization, themes & languages");
        }
        finally
        {
            Appearance.ForcedContrast = null;
            w.Prefs.Language = UiLanguage.Spanish;
            w.Prefs.Theme = 1;
            if (lockedIni != null && File.Exists(lockedIni)) File.SetAttributes(lockedIni, FileAttributes.Normal);
            if (foreignDir != null && Directory.Exists(foreignDir)) File.SetAttributes(foreignDir, FileAttributes.Directory);
            bench?.Close();
        }
    }
}
