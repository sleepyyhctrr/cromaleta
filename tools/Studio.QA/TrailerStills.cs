using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.App;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

/// <summary>
/// English stills of every page for the 2.0 trailer, dark and light, at 2400x1350 (a 1600x900 page at 150 %).
/// All folders, pictures and state are made for it under a new temporary directory, which is removed at the end.
/// </summary>
internal static class TrailerStills
{
    const double Wide = 1600, Tall = 900, Scale = 1.5;

    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T match) yield return match;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var d in Descendants<T>(VisualTreeHelper.GetChild(root, i))) yield return d;
    }

    static string StyleFile(string id) => id switch
    {
        "objetos" => "objects", "archivo" => "archive", "cristal" => "glass", "porcelana" => "porcelain", "cuero" => "leather", "madera" => "wood",
        _ => id
    };

    public static int Run(string outDir, string theme)
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new App { Hosted = true, ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        string output = Directory.CreateDirectory(Path.GetFullPath(outDir)).FullName;
        string temp = Directory.CreateTempSubdirectory("Cromaleta-Stills-").FullName;
        try
        {
            // One theme for each process, so that both can be taken at the same time.
            Theme(output, temp, theme switch { "dark" => 1, "light" => 2, _ => throw new ArgumentException("dark|light") }, theme);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("STILLS FAILURE: " + ex); return 1; }
        finally
        {
            app.Shutdown();
            try
            {
                // The engine marks folders and desktop.ini as read-only, hidden or system.
                foreach (var entry in new DirectoryInfo(temp).EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                    entry.Attributes = entry is DirectoryInfo ? FileAttributes.Directory : FileAttributes.Normal;
                Directory.Delete(temp, true);
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Console.Error.WriteLine("Temporary folder left behind: " + ex.GetType().Name); }
        }
    }

    static void Theme(string output, string temp, int theme, string suffix)
    {
        string state = Directory.CreateDirectory(Path.Combine(temp, "state")).FullName;
        File.WriteAllText(Path.Combine(state, "library.json"), "{}");
        var w = new Workspace(new Journal(state));
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Welcomed, w.Prefs.AutoUpdates, w.Prefs.Accent) = (1, true, false, true, true, false, 6);
        w.Prefs.Language = UiLanguage.English; w.Prefs.Theme = theme; w.Prefs.MotionMode = Motion.Mode = 2;
        App.Theme(theme, 6);
        w.Edit(Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather));
        var bench = new MainWindow(w) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -3800, Top = 30, Width = Wide, Height = Tall, ShowInTaskbar = false, ShowActivated = false };
        bench.Pasteboard = () => throw new InvalidOperationException("The real clipboard");

        void Wait(int ms) { var frame = new DispatcherFrame(); var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame); bench.UpdateLayout(); }
        void Until(Func<bool> done, string what) { for (int i = 0; i < 900 && !done(); i++) Wait(30); if (!done()) throw new TimeoutException(what); }
        FrameworkElement? Seek(string id) => Descendants<FrameworkElement>(bench).FirstOrDefault(e => e.IsVisible && AutomationProperties.GetAutomationId(e) == id);
        T Find<T>(string id) where T : FrameworkElement => Seek(id) as T ?? throw new InvalidOperationException("Missing " + id);
        void Press(string id)
        {
            var b = Find<Button>(id); if (!b.IsEnabled) throw new InvalidOperationException("Disabled " + id);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait(120);
        }
        void Go(int page) { bench.Navigate(page); Wait(250); }
        void Shot(string name)
        {
            Wait(250);
            var root = (FrameworkElement)bench.Content;
            // Neither a path of this computer nor an unfinished picture may reach the trailer.
            string user = Environment.UserName;
            foreach (var text in Descendants<TextBlock>(root).Where(t => t.IsVisible))
                if (text.Text.Contains(":\\") || text.Text.Contains(user, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"Private text in {name}");
            foreach (var box in Descendants<TextBox>(root).Where(t => t.IsVisible))
                if (box.Text.Contains(":\\")) throw new InvalidOperationException($"Private path in {name}");
            foreach (var picture in Descendants<Image>(root).Where(p => p.IsVisible && p.Source == null))
            {
                var at = picture.TranslatePoint(new Point(), root);
                if (at.X >= 0 && at.Y >= 0 && at.X < root.ActualWidth && at.Y < root.ActualHeight) throw new InvalidOperationException($"Missing picture in {name}");
            }
            var bitmap = new RenderTargetBitmap((int)Math.Round(root.ActualWidth * Scale), (int)Math.Round(root.ActualHeight * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
            bitmap.Render(root);
            File.WriteAllBytes(Path.Combine(output, $"{name}-{suffix}.png"), Painter.Png(bitmap));
            Console.WriteLine($"{name}-{suffix} {bitmap.PixelWidth}x{bitmap.PixelHeight}");
        }
        void TimeRests() => Until(() => bench.TimeReady && !bench.Working, "time machine");
        void WardrobeRests() => Until(() => bench.WardrobeFullyRendered && !bench.Working, "wardrobe");

        try
        {
            bench.Show(); Wait(300);
            // The page itself, without the frame of the window, measures exactly 1600x900.
            var content = (FrameworkElement)bench.Content;
            bench.Width += Wide - content.ActualWidth; bench.Height += Tall - content.ActualHeight; Wait(200);

            Go(0); Shot("01-home");

            // The studio, one piece in each matter.
            Go(3); Press("Tool-2");
            foreach (var matter in Enum.GetValues<Matter>())
            {
                Press("Matter-" + matter);
                if (w.Current.Matter != matter) throw new InvalidOperationException("Matter " + matter);
                // In its own natural colour, as a new piece has it.
                w.Edit(Samples.Remake(Catalog.All.First(d => d.English == "Projects"), matter));
                // The samples beside it are drawn when the tool is opened.
                Press("Tool-0"); Press("Tool-2"); Wait(700); Shot("02-studio-" + matter.ToString().ToLowerInvariant());
            }

            // Photo, with pictures drawn for it.
            string Picture(BitmapSource picture, string file) { string path = Path.Combine(temp, file); File.WriteAllBytes(path, Painter.Png(picture)); return path; }
            void Photo(string file) { if (!bench.TakePhotos(new DataObject(DataFormats.FileDrop, new[] { file }), false)) throw new InvalidOperationException("Photo not taken"); Wait(100); Until(() => bench.PhotoResting, "photo"); Wait(200); }
            string cat = Picture(Pictures.Cat(), "Cat.png"), coast = Picture(Pictures.Coast(), "Coast.png");
            w.Edit(Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Satin) with { Symbol = "" }); Press("Tool-7");
            Photo(cat); Shot("03-photo-rising");
            Press("PhotoWorn-Sticker"); Until(() => bench.PhotoResting, "sticker"); Shot("03-photo-sticker");
            Photo(coast); Press("PhotoWorn-Front"); Until(() => bench.PhotoResting, "front"); Shot("03-photo-front");

            // My folders: some with their own design, the rest with the shared one.
            string[] names = ["Work", "Photos", "Music", "Travel", "Recipes", "Books", "Clients", "Design", "Code", "Invoices", "Home", "Garden", "Games", "Movies", "Health", "Studies", "Notes", "Archive"];
            string shelf = Directory.CreateDirectory(Path.Combine(temp, "My stuff")).FullName;
            string[] folders = [.. names.Select(n => Directory.CreateDirectory(Path.Combine(shelf, n)).FullName)];
            Matter[] matters = Enum.GetValues<Matter>();
            string[] models = ["Projects", "Photos", "Music", "Garden"];
            w.Edit(Samples.Remake(Catalog.All.First(d => d.English == "Projects"), Matter.Leather));
            for (int i = 0; i < folders.Length; i += 2) w.Assigned[folders[i]] = Samples.Remake(Catalog.All.First(d => d.English == models[i / 2 % models.Length]), matters[i / 2 % matters.Length]);
            Go(1); bench.AddFolders(folders);
            Until(() => bench.FolderList is { } list && list.Seen.Count == folders.Length && bench.FoldersSettled, "shelf");
            Shot("04-my-folders");

            // The time machine, over four real batches.
            void Paint(IEnumerable<string> which, string model, Matter matter)
            {
                var design = Samples.Remake(Catalog.All.First(d => d.English == model), matter); byte[] icon = Painter.Ico(design); var batch = Guid.NewGuid();
                foreach (string folder in which) w.Engine.Apply(new(folder, design.English, icon), batch);
            }
            Paint(folders[..5], "Projects", Matter.Leather); Paint(folders[5..10], "Music", Matter.Glass); Paint(folders[10..14], "Garden", Matter.Wood); Paint(folders[14..], "Photos", Matter.Porcelain);
            Go(MainWindow.TimePage); TimeRests();
            var lamp = Find<Slider>("TimeLamp"); int last = (int)lamp.Maximum;
            for (int stop = last; stop >= 0; stop--) { Find<Slider>("TimeLamp").Value = stop; Wait(150); TimeRests(); Shot($"06-time-machine-{last - stop}"); }

            // The time machine has already told its story; these are other folders with the same names.
            string wardrobe = Directory.CreateDirectory(Path.Combine(temp, "wardrobe", "My stuff")).FullName;
            foreach (string n in names) Directory.CreateDirectory(Path.Combine(wardrobe, n));
            // Dress all: the same folders through every style, then really put on, and taken off.
            var load = bench.LoadWardrobe(wardrobe, true); if (!bench.WardrobeOpen) { Go(1); Press("OpenWardrobe"); load = bench.LoadWardrobe(wardrobe, true); }
            Until(() => load.IsCompleted, "reading"); WardrobeRests();
            foreach (var style in FolderStyle.All) { Press("WardrobeStyle-" + style.Id); WardrobeRests(); Shot("05-dress-all-" + StyleFile(style.Id)); }
            Press("WardrobeStyle-" + FolderStyle.All[0].Id); WardrobeRests();
            Press("WardrobeGo"); Press("WardrobeGo"); Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") != null, "dressed"); WardrobeRests(); Shot("05-dress-all-done");
            Press("WardrobeUndo"); Until(() => bench.WardrobeReady && !bench.Working && Seek("WardrobeUndo") == null, "undressed");

            // Ideas: a phrase, a family and the rings of a folder that has lived.
            Go(MainWindow.ImagePage); Until(() => bench.ImageReady, "ideas");
            var phrase = Find<TextBox>("Phrase"); phrase.Text = "Green glass with rain, a bit sad"; phrase.CaretIndex = phrase.Text.Length; Wait(300); Until(() => bench.ImageReady, "phrase"); Shot("07-ideas-phrase");
            Find<RadioButton>("Way-Family").IsChecked = true; Wait(100); Until(() => bench.ChosenWay == MainWindow.Way.Family && bench.ImageReady, "family"); Press("Child-2"); Press("Child-7"); Shot("07-ideas-family");
            string life = Directory.CreateDirectory(Path.Combine(temp, "Thesis")).FullName; int note = 0;
            foreach (var (ago, count) in new[] { (1500, 6), (1100, 14), (700, 3), (400, 40), (30, 9), (1, 5) })
                for (int i = 0; i < count; i++) { string file = Path.Combine(life, $"note {note++}.txt"); File.WriteAllBytes(file, new byte[400 + note * 37]); File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-ago)); }
            Find<RadioButton>("Way-Rings").IsChecked = true; Wait(100); Until(() => bench.ChosenWay == MainWindow.Way.Rings && bench.ImageReady, "rings way");
            var reading = bench.ReadRings(life); Until(() => reading.IsCompleted && bench.ImageReady, "rings"); Shot("07-ideas-rings");
        }
        finally { bench.Close(); }
    }
}
