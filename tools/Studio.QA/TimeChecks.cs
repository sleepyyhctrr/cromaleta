using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Studio.App;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

internal static partial class Program
{
    // The time machine, over temporary folders.
    static void VerifyTime(Workspace w, string output, Action<int> wait, string temp)
    {
        Motion.Mode = 2;
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Accent) = (1, true, false, true, 6);
        w.Prefs.Language = UiLanguage.Spanish;
        MainWindow bench = null!;
        try
        {
            void Open(double width = 1340, double height = 862)
            {
                App.Theme(w.Prefs.Theme, w.Prefs.Accent);
                bench = new MainWindow(w) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -3800, Top = 30, Width = width, Height = height, ShowInTaskbar = false, ShowActivated = false };
                bench.Show(); wait(300);
            }
            void OpenIt() => Page(MainWindow.TimePage);
            // The pages are opened from the rail, as anybody would.
            void Page(int index)
            {
                bench.UpdateLayout();
                string name = bench.PageName(index);
                (Descendants<Button>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetName(b) == name) ?? throw new Exception("Not in the rail: " + name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                wait(120);
            }
            void Until(Func<bool> done, string what) { for (int i = 0; i < 700 && !done(); i++) wait(30); if (!done()) throw new TimeoutException(what); }
            Button? Seek(string id) => Descendants<Button>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == id);
            void Press(string id) => (Seek(id) ?? throw new Exception("Missing button " + id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            string Text(string id) => Descendants<TextBlock>(bench).FirstOrDefault(t => t.IsVisible && AutomationProperties.GetAutomationId(t) == id)?.Text ?? "";
            Slider Lamp() => Descendants<Slider>(bench).Single(s => AutomationProperties.GetAutomationId(s) == "TimeLamp");
            // It is asked for twice, and the first time nothing changes.
            void Go()
            {
                if (Seek("TimeCancel") == null)
                {
                    var was = Snap(); Press("TimeGo"); wait(60);
                    if (Seek("TimeCancel") == null || !Snap().SequenceEqual(was)) throw new Exception("It travelled without asking");
                }
                Press("TimeGo"); Settle();
            }
            void Settle()
            {
                try { Until(() => bench.TimeReady && !bench.Working, "the time machine rests"); }
                catch (TimeoutException) { throw new TimeoutException("It never rests: " + string.Join(" | ", Descendants<TextBlock>(bench).Where(t => t.IsVisible && t.Text.Length > 1).Select(t => t.Text))); }
            }
            void At(int stop) { Lamp().Value = stop; Settle(); }
            void Same(string expected, string got, string what) { if (!got.Contains(expected, StringComparison.Ordinal)) throw new Exception($"{what}: expected «{expected}», found «{got}»"); }

            // 1. Without a past it explains itself and offers nothing.
            Open(); OpenIt(); Settle();
            Same("Aquí verás tus cambios.", Text("TimeWords"), "empty history");
            if (Seek("TimeGo") != null) throw new Exception("There is nowhere to go yet");
            ShotWindow(bench, output, "time-empty");
            Page(0); wait(80);
            if (bench.TimeOpen) throw new Exception("The time machine did not close");

            // 2. A little life: four batches of folders.
            string root = Directory.CreateDirectory(Path.Combine(temp, "Escritorio")).FullName;
            string[] names = ["Proyectos", "Fotos", "Música", "Facturas", "Recetas", "Viajes", "Casa", "Apuntes"];
            string[] folders = [.. names.Select(n => Directory.CreateDirectory(Path.Combine(root, n)).FullName)];
            File.WriteAllText(Path.Combine(folders[3], "enero.txt"), "sigue aquí");
            void Paint(IEnumerable<string> which, string model, Matter matter)
            {
                var design = Samples.Remake(Catalog.All.First(d => d.English == model), matter);
                byte[] icon = Painter.Ico(design);
                var batch = Guid.NewGuid();
                foreach (string folder in which) w.Engine.Apply(new(folder, design.Name, icon), batch);
            }
            Paint(folders[..3], "Projects", Matter.Leather);
            Paint(folders[2..6], "Music", Matter.Glass);
            Paint([folders[6]], "Garden", Matter.Wood);
            Paint([folders[7], folders[0]], "Photos", Matter.Satin);
            string[] Snap() => [.. Directory.EnumerateFileSystemEntries(root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }).Order(StringComparer.Ordinal).Select(f => f + "|" + File.GetAttributes(f) + "|" + (Directory.Exists(f) ? "" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f)))))];
            var now = Snap();
            var seen = new List<string>();
            OpenIt(); Settle();
            if ((int)Lamp().Maximum != 5) throw new Exception("Stops: " + Lamp().Maximum);
            Same("Ahora", Text("TimeTitle"), "last stop"); if (Text("TimeWords").Length > 0) throw new Exception("Now needs no words");
            ShotWindow(bench, output, "time-now");
            for (int i = 4; i >= 0; i--) { At(i); seen.Add(Text("TimeTitle") + " / " + Text("TimeWords")); if (i is 1 or 0) ShotWindow(bench, output, "time-stop-" + i); }
            foreach (string line in seen) Console.WriteLine("  " + line);
            if (!Snap().SequenceEqual(now)) throw new Exception("Looking at the past changed something");
            foreach (var control in Descendants<Control>(bench).Where(c => c.IsVisible && c is Button or Slider or CheckBox))
                if (string.IsNullOrWhiteSpace(AutomationProperties.GetName(control)) && control is not CheckBox { Content: string }) throw new Exception("No accessible name: " + AutomationProperties.GetAutomationId(control));

            // 3. Go to a stop and come back.
            At(1);
            Same("Cambian 7 carpetas.", Text("TimeWords"), "how many");
            if (!AutomationProperties.GetHelpText(Descendants<TextBlock>(bench).First(t => AutomationProperties.GetAutomationId(t) == "TimeWords")).Contains("Viajes")) throw new Exception("It is not said which folders");
            Go();
            Same("Hecho", Text("TimeWords"), "arrival");
            if (File.Exists(Path.Combine(folders[4], "desktop.ini")) || !File.Exists(Path.Combine(folders[2], "desktop.ini"))) throw new Exception("The folders are not as they were");
            At((int)Lamp().Maximum - 1);
            if (Seek("TimeGo") != null) { Go(); }
            if (!File.Exists(Path.Combine(folders[4], "desktop.ini"))) throw new Exception("There is no way forward");

            // One folder alone: it is pressed, the line is walked with it, and only it changes. Another press lets it go.
            Button Thing(string name) => Descendants<Button>(bench).Single(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == "DeskThing" && AutomationProperties.GetName(b) == name);
            void Pick(string name) { Thing(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(40); Settle(); }
            At((int)Lamp().Maximum); Pick("Música"); Same("Música", Text("TimeTitle"), "the folder in hand"); if (Text("TimeWords").Length > 0) throw new Exception("One folder needs no words: " + Text("TimeWords"));
            Same("Como al principio", ((TextBlock)Seek("TimeOrigin")!.Content).Text, "its own way out"); ShotWindow(bench, output, "time-one");
            Press("TimeOrigin"); Settle(); Same("Música", Text("TimeTitle"), "it is kept while walking"); var others = Snap().Where(f => !f.StartsWith(folders[2], StringComparison.Ordinal)).ToArray();
            Press("TimeGo"); wait(60); Same("¿Devolver «Música»", Text("TimeWords"), "its question"); ShotWindow(bench, output, "time-one-question"); Go();
            if (File.Exists(Path.Combine(folders[2], "desktop.ini")) || !Snap().Where(f => !f.StartsWith(folders[2], StringComparison.Ordinal)).SequenceEqual(others)) throw new Exception("One folder was not the only one");
            Pick("Música"); Same("Ahora", Text("TimeTitle"), "all of them again");

            // One that has been moved goes by the name it has now, and still comes back.
            string renamed = Path.Combine(root, "Recetas de casa"); Directory.Move(folders[4], renamed); Page(0); wait(60); OpenIt(); Settle(); Pick("Recetas de casa"); Press("TimeOrigin"); Settle(); Go();
            if (File.Exists(Path.Combine(renamed, "desktop.ini"))) throw new Exception("The renamed one did not come back"); Directory.Move(renamed, folders[4]); Page(0); wait(60); OpenIt(); Settle();

            // 4. The panic button: in sight as soon as it opens, it asks, it can be regretted, and then nothing of ours is left.
            Page(0); wait(60); OpenIt(); Settle(); Press("TimeOrigin");
            Settle();
            Same("Antes de Cromaleta", Text("TimeTitle"), "origin");
            var before = Snap();
            Press("TimeGo"); wait(80);
            Same("¿Devolver", Text("TimeWords"), "question");
            ShotWindow(bench, output, "time-origin-question");
            Press("TimeCancel"); wait(80);
            if (!Snap().SequenceEqual(before)) throw new Exception("Asking changed something");
            Press("TimeGo"); wait(80); Go();
            Same("Hecho.", Text("TimeWords"), "origin reached");
            if (Snap().Length != folders.Length + 1 || File.ReadAllText(Path.Combine(folders[3], "enero.txt")) != "sigue aquí") throw new Exception("Something was left behind: " + string.Join("\n", Snap()));
            ShotWindow(bench, output, "time-origin-done");

            // 5. Somebody else has touched a folder: it is told, and the rest goes.
            At(1); Go();
            string ini = Path.Combine(folders[1], "desktop.ini");
            File.SetAttributes(ini, FileAttributes.Normal); File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=otro.ico,0\r\n");
            At(0);
            Same("Fotos: la ha cambiado otro programa.", Text("TimeWords"), "the conflict is told before going");
            Press("TimeGo"); wait(60); Go();
            Same("menos una carpeta. Fotos: Otro programa", Text("TimeWords"), "one conflict");
            ShotWindow(bench, output, "time-conflict");
            if (!File.ReadAllText(ini).Contains("otro.ico") || File.Exists(Path.Combine(folders[0], "desktop.ini"))) throw new Exception("The conflict was not left alone");
            bench.Close();

            // More than fit at a glance: all of them are there.
            string crowd = Directory.CreateDirectory(Path.Combine(temp, "Muchas")).FullName; Paint([.. Enumerable.Range(1, 60).Select(i => Directory.CreateDirectory(Path.Combine(crowd, $"Carpeta {i:00}")).FullName)], "Garden", Matter.Wood);
            Open(); OpenIt(); Settle(); if (Descendants<Button>(bench).Count(b => AutomationProperties.GetAutomationId(b) == "DeskThing") != 68) throw new Exception("Not all the folders are on the shelf"); ShotWindow(bench, output, "time-crowd"); bench.Close();

            // 6. Other rooms, sizes and languages.
            foreach (var (language, theme, contrast, width, file) in new[] { (UiLanguage.English, 2, false, 1340d, "time-day-en"), (UiLanguage.SimplifiedChinese, 1, false, 900d, "time-narrow-zh"), (UiLanguage.Spanish, 1, true, 1340d, "time-contrast") })
            {
                w.Prefs.Language = language; w.Prefs.Theme = theme; Appearance.ForcedContrast = contrast ? true : null;
                Open(width, width < 1000 ? 640 : 862); OpenIt(); Settle(); At(2);
                ShotWindow(bench, output, file);
                Page(0); wait(60);
                bench.Close();
            }
        }
        finally
        {
            Appearance.ForcedContrast = null;
            w.Prefs.Language = UiLanguage.Spanish; w.Prefs.Theme = 1;
            bench?.Close();
        }
    }
}
