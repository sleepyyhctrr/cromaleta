using System.Windows.Input;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

internal static partial class Program
{
    static void VerifyWardrobe(Workspace w, string output, Action<int> wait, string temp)
    {
        Motion.Mode = 2;
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Accent) = (1, true, false, true, 6);
        w.Prefs.Language = UiLanguage.Spanish;
        MainWindow bench = null!;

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
        void Until(Func<bool> done, string what, int max = 1200)
        {
            for (int i = 0; i < max && !done(); i++) wait(25);
            if (!done()) throw new TimeoutException(what);
        }
        FrameworkElement? Seek(string id) { bench.UpdateLayout(); return Descendants<FrameworkElement>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == id); }
        T Find<T>(string id) where T : FrameworkElement => Seek(id) as T ?? throw new Exception("Missing " + id);
        void Press(string id) { var b = Find<Button>(id); Need(b.IsEnabled, "Disabled " + id); b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(60); }
        void Ready() => Until(() => bench.WardrobeReady && !bench.Working, "wardrobe ready");
        void Shot(string name) { Until(() => bench.WardrobeFullyRendered || !bench.WardrobeOpen, "wardrobe rendered", 1600); wait(100); ShotWindow(bench, output, "wardrobe-" + name); }
        void CheckAccessibleNames()
        {
            foreach (var c in Descendants<Control>(bench).Where(c => c.IsVisible && c is Button or CheckBox or RadioButton or Slider))
                Need(!string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)) || c is CheckBox { Content: string { Length: > 0 } },
                    "No accessible name: " + AutomationProperties.GetAutomationId(c));
        }

        static string SnapshotDir(string root) => string.Join("\n",
            Directory.EnumerateFileSystemEntries(root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
                .Order(StringComparer.Ordinal)
                .Select(f =>
                {
                    if (Directory.Exists(f)) return "D|" + Path.GetRelativePath(root, f) + "|" + File.GetAttributes(f);
                    return "F|" + Path.GetRelativePath(root, f) + "|" + File.GetAttributes(f) + "|" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
                }));

        static string MakePhoto(string dir, string name)
        {
            const int pw = 160, ph = 120;
            var px = new byte[pw * ph * 4];
            for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++)
            {
                int o = (y * pw + x) * 4;
                px[o] = (byte)(60 + x); px[o + 1] = (byte)(90 + y); px[o + 2] = 170; px[o + 3] = 255;
            }
            string file = Path.Combine(dir, name);
            File.WriteAllBytes(file, Painter.Png(BitmapSource.Create(pw, ph, 96, 96, PixelFormats.Bgra32, null, px, pw * 4)));
            return file;
        }

        try
        {
            // 1. Capture «Mis carpetas» with the new «Vestir todo» button, and enter Wardrobe from it.
            Open();
            Page(1);
            Need(Seek("OpenWardrobe") != null, "Missing OpenWardrobe button in My folders");
            Shot("my-folders");
            Press("OpenWardrobe");
            Need(bench.WardrobeOpen, "Did not open Wardrobe page");
            Need(Seek("WardrobeEmptyPick") != null, "Empty state missing when no folder picked");
            CheckAccessibleNames();
            Shot("empty-nofolder");

            // 2. Empty folder
            string emptyDir = Directory.CreateDirectory(Path.Combine(temp, "Vacia")).FullName;
            _ = bench.LoadWardrobe(emptyDir, resetOptions: true);
            Ready();
            Need(bench.WardrobePieceCount == 0, "Empty folder should have 0 pieces");
            Shot("empty-folder");

            // 3. 24 real folders + 1 ours (with stickers & photo) + 1 strange (foreign icon) + 1 blocked (malformed desktop.ini) + nested depth 2
            string root24 = Directory.CreateDirectory(Path.Combine(temp, "MisDocumentos")).FullName;
            string[] names24 =
            [
                "Trabajo", "Proyectos", "Clientes", "Facturas", "Nóminas", "Impuestos",
                "Fotos", "Vídeos", "Música", "Recetas", "Viajes", "Salud",
                "Casa", "Coche", "Mascotas", "Libros", "Estudios", "Diseño",
                "Código", "Descargas", "2023", "2024", "2025", "Notas"
            ];
            foreach (string n in names24)
            {
                string d = Directory.CreateDirectory(Path.Combine(root24, n)).FullName;
                File.WriteAllText(Path.Combine(d, "archivo.txt"), "hola " + n);
            }
            // Add nested subfolders inside Trabajo and Fotos
            Directory.CreateDirectory(Path.Combine(root24, "Trabajo", "Trimestre 1"));
            Directory.CreateDirectory(Path.Combine(root24, "Trabajo", "Trimestre 2"));
            Directory.CreateDirectory(Path.Combine(root24, "Fotos", "Verano"));

            // Owner's folder with stickers, label, badge, and cover photo
            string photoPath = MakePhoto(temp, "recuerdo.png");
            Sticker[] ownerStickers =
            [
                new("heart", "#D0304A", new(42, -18, 0.58, 10)),
                new("star", "#FFD166", new(-44, 24, 0.52, -8))
            ];
            var ownerDesign = Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather) with
            {
                Stickers = ownerStickers,
                Label = "MIA",
                Badge = "star"
            };
            ownerDesign = ownerDesign.WithCover(SafeImage.Import(photoPath));
            string oursDir = Directory.CreateDirectory(Path.Combine(root24, "MiCarpeta")).FullName;
            w.Engine.Apply(new(oursDir, "MiCarpeta", w.Looks.Icon(ownerDesign), Symbol: ownerDesign.Symbol));

            // Foreign icon folder
            string strangeDir = Directory.CreateDirectory(Path.Combine(root24, "Ajena")).FullName;
            File.WriteAllBytes(Path.Combine(strangeDir, "otro.ico"), Painter.Ico(new Design { Color = "#22AA66" }));
            File.WriteAllText(Path.Combine(strangeDir, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=otro.ico,0\r\n");
            File.SetAttributes(strangeDir, FileAttributes.ReadOnly | FileAttributes.Directory);

            // Blocked folder (duplicate section makes desktop.ini invalid for Engine)
            string blockedDir = Directory.CreateDirectory(Path.Combine(root24, "Bloqueada")).FullName;
            File.WriteAllText(Path.Combine(blockedDir, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=a.ico,0\r\n[.ShellClassInfo]\r\nIconResource=b.ico,0\r\n");

            string beforeSnap = SnapshotDir(root24);

            // Load depth 1
            _ = bench.LoadWardrobe(root24, resetOptions: true);
            Ready();
            wait(260);
            Need(bench.WardrobePieceCount == 27, $"Expected 27 pieces (24 + ours + strange + blocked), got {bench.WardrobePieceCount}");
            Need(bench.WardrobeActiveCount == 24, $"Expected 24 active proposals, got {bench.WardrobeActiveCount}");
            Need(bench.WardrobeStyleIndex == 0, "First style (Objetos) should be selected by default");
            CheckAccessibleNames();
            Shot("objetos");

            // Check restyle switch keeps owner's stickers, text, badge, and photo field-by-field
            var restyleBox = Find<CheckBox>("WardrobeRestyle");
            restyleBox.IsChecked = true;
            restyleBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            wait(120);
            var oursFitting = bench.WardrobeFittings.First(f => f.Piece.Name == "MiCarpeta");
            Need(oursFitting.Design != null, "Expected restyled design for MiCarpeta when restyle=true");
            Need(oursFitting.Design!.Stickers.SequenceEqual(ownerStickers), "Owner stickers were altered by Restyle!");
            Need(oursFitting.Design.Label == ownerDesign.Label, "Owner label was altered by Restyle!");
            Need(oursFitting.Design.Badge == ownerDesign.Badge, "Owner badge was altered by Restyle!");
            Need(oursFitting.Design.Image != null && ownerDesign.Image != null && oursFitting.Design.Image.SequenceEqual(ownerDesign.Image), "Owner photo was altered by Restyle!");
            Need(oursFitting.Design.Shape == ownerDesign.Shape, "Owner shape was altered by Restyle!");
            Need(bench.WardrobeActiveCount == 25, $"Expected 25 active with restyle=true, got {bench.WardrobeActiveCount}");
            // Turn restyle back off so owner folder stays untouched
            restyleBox.IsChecked = false;
            restyleBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            wait(100);
            Need(bench.WardrobeActiveCount == 24, "Expected 24 active after turning restyle off");

            // Fast style switching across all 6 styles
            for (int s = 1; s < FolderStyle.All.Count; s++)
            {
                Press("WardrobeStyle-" + FolderStyle.All[s].Id);
                wait(40);
            }
            wait(260);
            Need(bench.WardrobeStyleIndex == 5, "Should land on last style (madera)");
            Shot("madera");
            Press("WardrobeStyle-cuero");
            wait(260);
            Shot("cuero");
            Press("WardrobeStyle-archivo");
            wait(260);
            Shot("archivo");

            // Select a free tile, shuffle one, exclude one
            int freeIdx = bench.WardrobeFittings.ToList().FindIndex(f => f.Piece.State == PieceState.Free);
            Need(freeIdx >= 0, "Expected at least one Free tile");
            Press("WardrobeTile-" + freeIdx);
            wait(100);
            Need(Find<TextBlock>("WardrobeSelName").Text == bench.WardrobeFittings[freeIdx].Piece.Name, "Selected folder name mismatch");
            var firstDesign = bench.WardrobeFittings[freeIdx].Design;
            Press("WardrobeAltOne");
            wait(120);
            Need(bench.WardrobeFittings[freeIdx].Design != firstDesign, "Shuffle one did not change design");
            Shot("selected");

            var excl = Find<CheckBox>("WardrobeExclude");
            excl.IsChecked = true;
            excl.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            wait(100);
            Need(bench.WardrobeActiveCount == 23, $"Expected 23 active after excluding 1, got {bench.WardrobeActiveCount}");
            excl.IsChecked = false;
            excl.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            wait(100);
            Need(bench.WardrobeActiveCount == 24, "Expected 24 active after re-including");

            // Global shuffle
            var beforeShuffle = bench.WardrobeFittings.Select(f => f.Design).ToArray();
            Press("WardrobeShuffle");
            wait(180);
            Need(!bench.WardrobeFittings.Select(f => f.Design).SequenceEqual(beforeShuffle), "Shuffle all did not change proposals");

            // Depth 2 (nested)
            var depthBox = Find<CheckBox>("WardrobeDepth");
            depthBox.IsChecked = true;
            depthBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            Ready();
            wait(240);
            Need(bench.WardrobePieceCount == 30, $"Expected 30 pieces with depth=2, got {bench.WardrobePieceCount}");
            Shot("depth2");
            depthBox.IsChecked = false;
            depthBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            Ready();

            // Put (two-step confirmation), verify foreign/blocked/ours untouched, then undo byte-for-byte
            Press("WardrobeStyle-objetos");
            wait(160);
            Press("WardrobeGo");
            wait(80);
            Need(bench.WardrobeAsking, "Expected two-step confirmation");
            Need(Find<TextBlock>("WardrobeWords").Text.Contains("¿Seguro?"), "Missing confirmation question");
            Need(SnapshotDir(root24) == beforeSnap, "Asking modified the filesystem!");
            Shot("asking");
            Press("WardrobeCancel");
            wait(60);
            Need(!bench.WardrobeAsking && SnapshotDir(root24) == beforeSnap, "Cancel modified something");
            Press("WardrobeGo");
            wait(60);
            Press("WardrobeGo");
            Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") != null, "put finished", 2000);
            Need(File.Exists(Path.Combine(root24, "Trabajo", "desktop.ini")), "Trabajo should now have desktop.ini");
            Need(File.ReadAllText(Path.Combine(strangeDir, "desktop.ini")).Contains("otro.ico"), "Foreign icon was modified!");
            Shot("applied");
            // Looking at another style does not take the way back away.
            bench.SelectWardrobeStyle(3); Until(() => bench.WardrobeFullyRendered, "another style"); Need(Seek("WardrobeUndo") != null, "The way back is lost by looking at another style"); bench.SelectWardrobeStyle(0); Until(() => bench.WardrobeFullyRendered, "back to the first");

            // Take off and verify byte-for-byte restore
            Press("WardrobeUndo");
            Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") == null, "undo finished", 2000);
            string afterSnap = SnapshotDir(root24);
            Need(afterSnap == beforeSnap, "Directory did not restore byte-for-byte!\nBEFORE:\n" + beforeSnap + "\nAFTER:\n" + afterSnap);

            // Restore read-only attr on strangeDir so temp cleanup succeeds cleanly
            File.SetAttributes(strangeDir, FileAttributes.Directory);

            // Coming back to the page finds it as it was, and the arrows go from one folder to another.
            Page(0); wait(120); bench.OpenWardrobe(); Until(() => bench.WardrobeFullyRendered, "back in the page");
            Need(Seek("WardrobeTile-0") is Button { IsVisible: true } one && one.IsDescendantOf(bench) && Descendants<Button>(bench).Count(b => b.IsVisible && AutomationProperties.GetAutomationId(b).StartsWith("WardrobeTile-")) > 20, "The page is empty when coming back");
            bench.Activate(); var tile = Find<Button>("WardrobeTile-0"); tile.Focus();
            if (tile.IsKeyboardFocused)
            {
                tile.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(tile)!, 0, Key.Right) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); wait(40);
                // Another window of the computer can take the keyboard meanwhile.
                Need(Find<Button>("WardrobeTile-1").IsKeyboardFocused || !bench.IsKeyboardFocusWithin, "The arrows do not move");
            }

            // Stopped half way: what is on can be taken off, and nothing else was touched.
            string half = Directory.CreateDirectory(Path.Combine(temp, "A medias")).FullName; for (int i = 1; i <= 120; i++) Directory.CreateDirectory(Path.Combine(half, $"Cosa {i}"));
            string halfBefore = SnapshotDir(half); var reading = bench.LoadWardrobe(half, true); Until(() => reading.IsCompleted && bench.WardrobeReady, "half"); Press("WardrobeGo"); Press("WardrobeGo");
            Until(() => Directory.EnumerateFiles(half, "desktop.ini", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }).Skip(4).Any() || !bench.Working, "some are on");
            Descendants<Button>(bench).Last(b => b.IsVisible && AutomationProperties.GetName(b) == "Cancelar").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") != null, "stopped");
            int on = Directory.EnumerateDirectories(half).Count(d => File.Exists(Path.Combine(d, "desktop.ini"))); Need(on is > 0 and < 120 && Find<TextBlock>("WardrobeWords").Text.Contains(on.ToString()), $"{on} on: " + Find<TextBlock>("WardrobeWords").Text);
            Press("WardrobeUndo"); Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") == null, "half back"); Need(SnapshotDir(half) == halfBefore, "Half way did not come back exactly");

            // 4. 300 folders stress test
            string root300 = Directory.CreateDirectory(Path.Combine(temp, "Trescientas")).FullName;
            for (int i = 1; i <= 300; i++)
                Directory.CreateDirectory(Path.Combine(root300, $"Carpeta {i:D3}"));
            _ = bench.LoadWardrobe(root300, resetOptions: true);
            Ready();
            wait(260);
            Need(bench.WardrobePieceCount == 300, $"Expected 300 pieces, got {bench.WardrobePieceCount}");
            Press("WardrobeStyle-cristal");
            wait(260);
            Shot("300-cristal");

            // 5. Folder disappears while reading
            string vanishDir = Directory.CreateDirectory(Path.Combine(temp, "Desaparece")).FullName;
            Directory.CreateDirectory(Path.Combine(vanishDir, "Sub1"));
            var vanishTask = bench.LoadWardrobe(vanishDir, resetOptions: true);
            Directory.Delete(vanishDir, recursive: true);
            Until(() => vanishTask.IsCompleted, "vanish read finished");
            Ready();

            // 6. Leaving page mid-read does not paint over new page
            var leavingTask = bench.LoadWardrobe(root300, resetOptions: true);
            Page(0);
            wait(120);
            Need(!bench.WardrobeOpen, "Should have left Wardrobe page");
            Until(() => leavingTask.IsCompleted, "leaving task ended");

            bench.Close();

            // 7. Light/English, Narrow 960/Chinese, High Contrast/Spanish
            foreach (var (lang, theme, contrast, width, height, tag) in new[]
            {
                (UiLanguage.English, 2, false, 1340d, 862d, "light-en"),
                (UiLanguage.SimplifiedChinese, 1, false, 960d, 640d, "narrow-zh"),
                (UiLanguage.Spanish, 1, true, 1340d, 862d, "contrast")
            })
            {
                w.Prefs.Language = lang;
                w.Prefs.Theme = theme;
                Appearance.ForcedContrast = contrast ? true : null;
                Open(width, height);
                Page(1);
                Press("OpenWardrobe");
                _ = bench.LoadWardrobe(root24, resetOptions: true);
                Ready();
                wait(260);
                CheckAccessibleNames();
                Shot(tag);
                bench.Close();
            }
        }
        finally
        {
            Appearance.ForcedContrast = null;
            w.Prefs.Language = UiLanguage.Spanish;
            w.Prefs.Theme = 1;
            bench?.Close();
        }
    }
}
