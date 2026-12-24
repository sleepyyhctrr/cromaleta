using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

internal static partial class Program
{
    // The page «In your image», over folders and pictures made for it. No setting of Windows is offered to it.
    static void VerifyImage(Workspace w, string output, Action<int> wait, string temp)
    {
        Motion.Mode = 2;
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Accent) = (1, true, false, true, 6);
        w.Prefs.Language = UiLanguage.Spanish;
        MainWindow bench = null!;
        static void Need(bool good, string what) { if (!good) throw new Exception(what); }
        void Open(double width = 1340, double height = 862) { App.Theme(w.Prefs.Theme, w.Prefs.Accent); bench = new MainWindow(w) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -3800, Top = 30, Width = width, Height = height, ShowInTaskbar = false, ShowActivated = false }; bench.Show(); wait(250); }
        void Page(int index)
        {
            bench.UpdateLayout(); string name = bench.PageName(index);
            (Descendants<Button>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetName(b) == name) ?? throw new Exception("Not in the rail: " + name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(120);
        }
        void Until(Func<bool> done, string what) { for (int i = 0; i < 900 && !done(); i++) wait(25); if (!done()) throw new TimeoutException(what); }
        FrameworkElement? Seek(string id) { bench.UpdateLayout(); return Descendants<FrameworkElement>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == id); }
        T Find<T>(string id) where T : FrameworkElement => Seek(id) as T ?? throw new Exception("Missing " + id);
        void Press(string id) { var b = Find<Button>(id); Need(b.IsEnabled, "Disabled " + id); b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(40); }
        void PressNamed(string name) { Descendants<Button>(bench).Last(b => b.IsVisible && AutomationProperties.GetName(b) == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); wait(60); }
        void Toggle(string id, bool on) { var box = Find<CheckBox>(id); box.IsChecked = on; box.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent)); wait(40); }
        void Ready() => Until(() => bench.ImageReady && !bench.Working, "ready: " + bench.ChosenWay);
        void Go(MainWindow.Way way) { Find<RadioButton>("Way-" + way).IsChecked = true; wait(60); Until(() => bench.ChosenWay == way, "way"); Ready(); }
        string Words() => Find<TextBlock>("ImageWords").Text;
        void Say(string text) { var box = Find<TextBox>("Phrase"); box.Text = text; box.CaretIndex = text.Length; wait(200); Ready(); }
        void Named() { foreach (var control in Descendants<Control>(bench).Where(c => c.IsVisible && c is Button or CheckBox or RadioButton or TextBox or Slider)) Need(!string.IsNullOrWhiteSpace(AutomationProperties.GetName(control)), "No accessible name: " + AutomationProperties.GetAutomationId(control)); }
        void Shot(string name) { wait(120); ShotWindow(bench, output, "image-" + name); }
        // Everything that can be seen of a folder: what it has inside, byte by byte, and its marks and dates. The two files that the engine writes again
        // when it goes back, the icon and desktop.ini, are the same ones with another hour.
        static string State(string folder) => string.Join("\n", new[] { File.GetAttributes(folder) + "|" + Directory.GetLastWriteTimeUtc(folder).Ticks }.Concat(Directory.GetFiles(folder).Order(StringComparer.Ordinal).Select(f => $"{Path.GetFileName(f)}|{File.GetAttributes(f)}|{(Path.GetFileName(f) is "desktop.ini" || Path.GetFileName(f).StartsWith("cm-") ? 0 : File.GetLastWriteTimeUtc(f).Ticks)}|{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f)))}")));
        string Lived(string name, params (int Ago, int Files)[] lots)
        {
            string folder = Directory.CreateDirectory(Path.Combine(temp, "vidas", name)).FullName; int n = 0;
            foreach (var (ago, files) in lots) for (int i = 0; i < files; i++) { string f = Path.Combine(folder, $"nota {n++}.txt"); File.WriteAllBytes(f, new byte[400 + n * 37]); File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-ago).AddMinutes(-5)); }
            return folder;
        }
        string Picture(string name)
        {
            const int wide = 720, tall = 480; var pixels = new byte[wide * tall * 4];
            for (int y = 0; y < tall; y++) for (int x = 0; x < wide; x++) { double t = y / (double)tall, sun = Math.Exp(-(Math.Pow((x - 500) / 70d, 2) + Math.Pow((y - 250) / 70d, 2))); int o = (y * wide + x) * 4; bool sea = y > 320; pixels[o] = (byte)(sea ? 105 : Math.Min(255, 120 - 60 * t + 120 * sun)); pixels[o + 1] = (byte)(sea ? 70 : Math.Min(255, 60 + 160 * t + 90 * sun)); pixels[o + 2] = (byte)(sea ? 110 : Math.Min(255, 120 + 160 * t + 90 * sun)); pixels[o + 3] = 255; }
            string file = Path.Combine(temp, name); File.WriteAllBytes(file, Painter.Png(BitmapSource.Create(wide, tall, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, pixels, wide * 4))); return file;
        }
        try
        {
            // What its owner had put on the design that is on the table.
            Sticker[] stickers = [new("heart", "#D0304A", new(58, -26, .62, 12)), new("star", "#FFD166", new(-50, 30, .5))];
            var mine = Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather) with { Stickers = stickers, Label = "2026", Badge = "music" };
            void Kept(Design d, string where) => Need(d.Stickers.SequenceEqual(stickers) && d.Label == mine.Label && d.Badge == mine.Badge && d.Order.SequenceEqual(mine.Order) && d.Outline == mine.Outline, "Lost in " + where);
            w.Edit(mine);
            Open(); Page(MainWindow.ImagePage); Ready();

            // ---- A phrase
            Need(Seek("PhraseExample-2") != null && !Find<Button>("PhraseGo").IsEnabled, "The empty phrase");
            Named(); Shot("phrase-empty");
            Say("Cristal verde con lluvia, un poco triste");
            Need(Descendants<CheckBox>(bench).Count(c => c.IsVisible && AutomationProperties.GetAutomationId(c).StartsWith("PhrasePart-")) == 4, "The understood parts");
            Need(!Descendants<TextBlock>(bench).Any(t => t.IsVisible && (t.Text.Contains("Matter") || t.Text.Contains("Glass") || t.Text.Contains('#'))), "Internal words in sight");
            Named(); Shot("phrase");
            // One is taken away and comes back; another is said in a different way, in the phrase itself.
            Toggle("PhrasePart-Mood", false); Ready(); Toggle("PhrasePart-Mood", true); Ready();
            Find<TextBox>("Phrase").CaretIndex = 10; wait(150); Press("PhraseWord-0"); wait(250); Ready();
            Need(Find<TextBox>("Phrase").Text == "Cristal rojo con lluvia, un poco triste", "Said in another way: " + Find<TextBox>("Phrase").Text);
            Find<TextBox>("Phrase").Undo(); wait(250); Ready();
            Need(Find<TextBox>("Phrase").Text.Contains("verde"), "The field does not undo");
            Say("Cuero xilófono azul"); Need(Find<TextBlock>("PhraseUnknown").Text == "No conozco «xilófono».", "What is not known"); Shot("phrase-unknown");
            // Writing fast: the last one wins.
            // A word that has moved since the others were offered is still the one that changes.
            Say("Hola verde"); var moved = Find<TextBox>("Phrase"); moved.Text = "verde"; moved.CaretIndex = 5; Press("PhraseWord-0"); Ready(); Need(!moved.Text.Contains("Hola") && moved.Text.Length > 2, "The word was lost: " + moved.Text);
            Say("verde"); moved.Text = "cristal verde"; moved.CaretIndex = 13; Press("PhraseWord-0"); Ready(); Need(moved.Text.StartsWith("cristal "), "Another word was changed: " + moved.Text); Say("Cristal verde");
            var field = Find<TextBox>("Phrase"); foreach (string text in new[] { "magma", "magma rojo", "papel blanco", "cera azul" }) { field.Text = text; wait(35); }
            wait(200); Ready(); Press("PhraseGo"); wait(150);
            var made = w.Current; Kept(made, "the phrase");
            Need(made.Matter == Matter.Wax && made.Color != mine.Color, "The phrase in the studio");
            Need(Seek("StudioCanvas") != null, "Not in the studio"); PressNamed("Deshacer · Ctrl Z"); Need(w.Current == mine, "One step back is not what there was");

            // ---- A family
            Page(MainWindow.ImagePage); Go(MainWindow.Way.Family);
            Need(bench.Children.Count == 12 && bench.Children.DistinctBy(d => d.Color).Count() == 12, "Twelve different children");
            foreach (var child in bench.Children) Kept(child, "the family");
            Need(!Find<Button>("FamilyGo").IsEnabled, "Nothing has been chosen"); Named(); Shot("family");
            var first = bench.Children.ToArray();
            Press("Child-2"); Press("Child-7"); Shot("family-liked"); Press("FamilyNext"); Ready();
            Need(!bench.Children.SequenceEqual(first), "The same generation"); foreach (var child in bench.Children) Kept(child, "the second generation");
            Press("Brood-0"); Ready(); Need(bench.Children.SequenceEqual(first), "The generation before is another");
            Press("Brood-1"); Ready(); Press("Child-4"); Shot("family-2");
            Press("Child-0"); Press("FamilyGo"); wait(150); Kept(w.Current, "the studio"); Need(w.Current != mine, "Not taken"); PressNamed("Deshacer · Ctrl Z"); Need(w.Current == mine, "The family is not undone");

            // ---- The rings
            string beach = Picture("Playa.png");
            string life = Lived("Tesis", (1500, 6), (1100, 14), (700, 3), (400, 40), (30, 9), (1, 5)), untouched = State(life);
            Page(MainWindow.ImagePage); Go(MainWindow.Way.Rings); Named(); Shot("rings-empty");
            void Read(string folder) { var task = bench.ReadRings(folder); Until(() => task.IsCompleted, "reading " + folder); Ready(); }
            // A reading that is no longer wanted leaves nothing behind.
            var left = bench.ReadRings(life); Go(MainWindow.Way.Phrase); Until(() => left.IsCompleted, "left"); wait(80); Need(Seek("RingLamp") == null && Seek("Phrase") != null, "An old reading painted over"); Go(MainWindow.Way.Rings);
            Read(life); Need(bench.RingCount >= 3 && State(life) == untouched, "Reading changed the folder"); Shot("rings");
            var lamp = Find<Slider>("RingLamp"); lamp.Value = 0; wait(60);
            Need(bench.RingAt == 0 && Find<TextBlock>("RingUnder").Text == "6 archivos siguen como entonces", "The first ring: " + Find<TextBlock>("RingUnder").Text); Named(); Shot("rings-first");
            // It is asked twice, and it comes back byte by byte.
            Press("RingsGo"); Need(Words().Contains("quedará guardado") || Words().Contains("queda guardado"), "Asking: " + Words()); Need(State(life) == untouched, "Changed before the answer"); Shot("rings-asking"); Press("RingsCancel"); Press("RingsGo"); Press("RingsGo");
            Until(() => Seek("RingsUndo") != null, "put: " + Words()); Need(File.Exists(Path.Combine(life, "desktop.ini")) && w.Engine.Current().Any(e => e.Folder == life), "Not in the history"); Shot("rings-put");
            Press("RingsUndo"); Until(() => Words() == "Todo como estaba.", "back: " + Words()); Ready(); Need(State(life) == untouched, "Not as before:\n" + State(life) + "\n--\n" + untouched);
            // Over a design of ours, with its stickers. And rings that were already there grow again.
            string worn = Lived("Con diseño", (200, 4), (90, 9), (5, 12)); w.Engine.Apply(new(worn, "Mío", w.Looks.Icon(mine), Symbol: mine.Symbol)); string dressed = State(worn);
            Read(worn); Press("RingsGo"); Press("RingsGo"); Until(() => Seek("RingsUndo") != null, "put over ours: " + Words());
            var now = w.Looks.Of(w.Engine.Current().First(e => e.Folder == worn).IconHash)!; Kept(now with { Outline = mine.Outline }, "the rings"); Need(now.CoverArt && now.Image != null, "No rings");
            Read(worn); Need(Find<Button>("RingsGo").IsEnabled, "Rings cannot grow: " + Words());
            w.Engine.Undo(w.Engine.Current().First(e => e.Folder == worn).Id); Need(State(worn) == dressed, "The design before is not back, byte by byte:\n" + State(worn) + "\n--\n" + dressed);
            // A picture of its owner is not covered, and an icon from elsewhere is not touched.
            string photo = Lived("Con foto", (60, 5), (2, 5)); w.Engine.Apply(new(photo, "Foto", w.Looks.Icon(mine.WithCover(SafeImage.Import(beach))), Symbol: "")); string covered = State(photo);
            Read(photo); Need(!Find<Button>("RingsGo").IsEnabled && Words().Contains("foto"), "Its picture would be covered: " + Words()); Shot("rings-photo");
            string foreign = Lived("Ajena", (300, 8), (20, 8)); File.WriteAllBytes(Path.Combine(foreign, "otro.ico"), Painter.Ico(new Design { Color = "#22AA66" })); File.WriteAllText(Path.Combine(foreign, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=otro.ico,0\r\n"); File.SetAttributes(foreign, FileAttributes.ReadOnly | FileAttributes.Directory); string alien = State(foreign);
            Read(foreign); Need(!Find<Button>("RingsGo").IsEnabled && Words().Contains("no se sabe rehacer"), "Rings would be put over an unknown icon: " + Words());
            Need(State(foreign) == alien && State(photo) == covered, "A folder that must stay has changed"); Shot("rings-foreign"); File.SetAttributes(foreign, FileAttributes.Directory);
            Read(Directory.CreateDirectory(Path.Combine(temp, "vidas", "Vacía")).FullName); Need(!Find<Button>("RingsGo").IsEnabled && Words().Contains("vacía"), "An empty folder: " + Words()); Shot("rings-none");
            // One whose dates cannot be believed has no rings, and none are made up.
            string dateless = Directory.CreateDirectory(Path.Combine(temp, "vidas", "Sin fechas")).FullName; File.WriteAllText(Path.Combine(dateless, "a.txt"), "a"); File.SetLastWriteTime(Path.Combine(dateless, "a.txt"), DateTime.Now.AddYears(3));
            Read(dateless); Need(!Find<Button>("RingsGo").IsEnabled && Words().Contains("no dicen nada"), "Rings out of nothing: " + Words());
            // If the next one cannot be read it is said, and what was on the table stays.
            Read(life); Read(Path.Combine(temp, "vidas", "No existe")); wait(300); Need(Words().Length > 15 && !Words().Contains("Leyendo") && bench.RingCount >= 3, "The trouble was not told: " + Words());
            // Somebody changes it between looking and putting: it is told, it stays, and it is not offered again.
            string moving = Lived("Cambiante", (300, 8), (20, 8)); Read(moving); Press("RingsGo");
            File.WriteAllBytes(Path.Combine(moving, "otro.ico"), Painter.Ico(new Design { Color = "#22AA66" })); File.WriteAllText(Path.Combine(moving, "desktop.ini"), "[.ShellClassInfo]\r\nIconResource=otro.ico,0\r\n"); string theirs = State(moving);
            Press("RingsGo"); Until(() => Seek("RingsGo") is Button { IsEnabled: false }, "still offered: " + Words()); Ready(); Need(State(moving) == theirs && Words().Length > 15, "It was put over what somebody else did: " + Words());
            // A dropped folder opens Rings.
            bench.TakeIn(life); Until(() => bench.ChosenWay == MainWindow.Way.Rings && bench.RingCount >= 3, "a dropped folder"); Ready(); bench.Close();

            // ---- Another light, another language, a narrow window and high contrast.
            foreach (var (language, theme, contrast, width, name, text) in new[] { (UiLanguage.English, 2, false, 1340d, "light-en", "Green glass with rain, a bit sad"), (UiLanguage.SimplifiedChinese, 1, false, 960d, "narrow-zh", "绿色玻璃，雨，有点忧伤"), (UiLanguage.Spanish, 1, true, 1340d, "contrast", "Cristal verde con lluvia, un poco triste") })
            {
                w.Prefs.Language = language; w.Prefs.Theme = theme; Appearance.ForcedContrast = contrast ? true : null; w.Edit(mine);
                Open(width, width < 1000 ? 640 : 862); Page(MainWindow.ImagePage); Ready(); Go(MainWindow.Way.Phrase); Say(text); Named(); Shot("phrase-" + name);
                Go(MainWindow.Way.Family); Press("Child-1"); Named(); Shot("family-" + name);
                bench.TakeIn(life); wait(100); Ready(); bench.LookAtRing(2); Named(); Shot("rings-" + name);
                foreach (var b in Descendants<Button>(bench).Where(b => b.IsVisible && AutomationProperties.GetAutomationId(b) is "RingsGo" or "RingsOpen")) { var at = b.TranslatePoint(new(b.ActualWidth, b.ActualHeight), bench); Need(at.X <= bench.ActualWidth && at.Y <= bench.ActualHeight, "Out of the window: " + AutomationProperties.GetAutomationId(b)); }
                bench.Close();
            }
        }
        finally { Appearance.ForcedContrast = null; w.Prefs.Language = UiLanguage.Spanish; w.Prefs.Theme = 1; bench?.Close(); }
    }
}
