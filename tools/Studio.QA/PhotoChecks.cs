using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.App;
using Studio.Art;

internal static partial class Program
{
    // The tool «Photo», with pictures drawn for it. The clipboard of the computer is never read.
    static void VerifyPhoto(Workspace w, string output, Action<int> wait, string temp)
    {
        Motion.Mode = 2;
        (w.Prefs.WorkspaceLayout, w.Prefs.StudioFloating, w.Prefs.HoverSidebar, w.Prefs.StartAtHome, w.Prefs.Welcomed, w.Prefs.Accent) = (1, true, false, false, true, 6);
        w.Prefs.Language = UiLanguage.Spanish;
        MainWindow bench = null!;
        static void Need(bool good, string what) { if (!good) throw new Exception(what); }
        void Open(double width = 1340, double height = 862)
        {
            App.Theme(w.Prefs.Theme, w.Prefs.Accent);
            bench = new MainWindow(w) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -3800, Top = 30, MinWidth = 900, Width = width, Height = height, ShowInTaskbar = false, ShowActivated = false };
            bench.Pasteboard = () => throw new Exception("The real clipboard");
            bench.Show(); bench.Navigate(3); wait(120);
        }
        void Until(Func<bool> done, string what) { for (int i = 0; i < 900 && !done(); i++) wait(10); if (!done()) throw new TimeoutException(what); }
        FrameworkElement? Seek(string id) { bench.UpdateLayout(); return Descendants<FrameworkElement>(bench).FirstOrDefault(b => b.IsVisible && AutomationProperties.GetAutomationId(b) == id); }
        T Find<T>(string id) where T : FrameworkElement => Seek(id) as T ?? throw new Exception("Missing " + id);
        void Ready() { Until(() => bench.PhotoResting, "the picture never arrives"); wait(10); }
        void Press(string id) { var b = Find<Button>(id); Need(b.IsEnabled, "Disabled " + id); b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); wait(20); if (Seek("PhotoRemove") != null) Ready(); }
        void Toggle(string id, bool on) { var box = Find<CheckBox>(id); box.IsChecked = on; box.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); wait(10); Ready(); }
        bool Has(string id) => Seek(id) != null;
        bool On(string id) => Find<CheckBox>(id).IsChecked == true;
        string Words() => Seek("PhotoWords") is TextBlock t ? t.Text : "";
        string Toast() => Descendants<TextBlock>(bench).LastOrDefault(t => t.IsVisible && t.TextWrapping == TextWrapping.Wrap && t.LineHeight == 20 && t.TranslatePoint(new(), bench).X < 900 && t.TranslatePoint(new(), bench).Y > bench.ActualHeight * .6)?.Text ?? "";
        void Undo() { w.Step(false); wait(15); if (Seek("PhotoRemove") != null) Ready(); }
        void Shot(string name) { wait(40); ShotWindow(bench, output, "photo-" + name); }
        string Save(BitmapSource picture, string name, BitmapEncoder? encoder = null)
        {
            encoder ??= new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(picture));
            string file = Path.Combine(temp, name); using var to = File.Create(file); encoder.Save(to); return file;
        }
        // The event that Windows raises when something is let go over the window.
        void Raise(UIElement on, RoutedEvent what, IDataObject data)
        {
            var args = (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs), BindingFlags.Instance | BindingFlags.NonPublic, null, [data, DragDropKeyStates.LeftMouseButton, DragDropEffects.Copy, on, new Point(20, 20)], null)!;
            args.RoutedEvent = what; on.RaiseEvent(args);
        }
        void Drop(params string[] files) { var data = new DataObject(DataFormats.FileDrop, files); Raise(bench, DragDrop.PreviewDragEnterEvent, data); Raise(bench, DragDrop.DropEvent, data); Until(() => !bench.PhotoReading, "reading"); Ready(); }
        void Paste(IDataObject? data) { bench.Pasteboard = () => data; bench.PastePhoto(); Until(() => !bench.PhotoReading, "pasting"); if (Seek("PhotoRemove") != null) Ready(); bench.Pasteboard = () => throw new Exception("The real clipboard"); }
        void Drag(string id, double dx, double dy, bool cancel = false)
        {
            var thumb = Find<Thumb>(id);
            thumb.RaiseEvent(new DragStartedEventArgs(thumb.ActualWidth / 2, thumb.ActualHeight / 2) { RoutedEvent = Thumb.DragStartedEvent });
            for (int i = 0; i < 2; i++) thumb.RaiseEvent(new DragDeltaEventArgs(dx / 2, dy / 2) { RoutedEvent = Thumb.DragDeltaEvent });
            thumb.RaiseEvent(new DragCompletedEventArgs(dx, dy, cancel) { RoutedEvent = Thumb.DragCompletedEvent }); wait(10); Ready();
        }
        void Key(string id, System.Windows.Input.Key key) { Find<FrameworkElement>(id).RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(bench)!, 0, key) { RoutedEvent = Keyboard.KeyDownEvent }); wait(10); }
        try
        {
            string coast = Save(Pictures.Coast(), "Costa.jpg", new JpegBitmapEncoder { QualityLevel = 92 }), cat = Save(Pictures.Cat(), "Gato.png"), garden = Save(Pictures.Garden(), "Jardín.jpg", new JpegBitmapEncoder { QualityLevel = 92 }), loose = Save(Pictures.Cat(wall: false), "Suelto.png");
            var bare = Catalog.All[0] with { Shape = Shape.Soft, Positions = [new(Visible: false), new(), new(3, 4), new()], Middle = "#7755EE" };

            // ---- Dropped from another tool on an empty folder. One step back is what there was, the very same.
            w.Edit(bare); Open(); Press("Tool-0"); Need(Has("InspectorHue"), "Not in another tool");
            Press("Tool-7"); Shot("empty"); Raise(bench, DragDrop.PreviewDragEnterEvent, new DataObject(DataFormats.FileDrop, new[] { cat })); Shot("about-to-drop"); Press("Tool-0");
            Drop(cat); Need(Has("PhotoRemove") && bench.PhotoWorn == Worn.Rising && On("PhotoBare") && On("PhotoMatch"), "A cat before a wall rises on its own, and the folder dresses to match"); Shot("rising");
            Need(w.Current.Middle == null && w.Current.Color != bare.Color, "No colours"); Undo(); Need(ReferenceEquals(w.Current, bare) && Has("PhotoFirst"), "One step back is not what there was");
            Drop(coast); Need(bench.PhotoWorn == Worn.Front && !Has("PhotoBare") && w.Current.CoverArt, "What has no plain background fills the front"); Shot("front");

            // ---- What cannot be cut out rises whole, as a print. Nothing has to be explained.
            void Print(string where)
            {
                var d = w.Current; var p = d.Positions[2]; var i = SafeImage.LoadPng(d.Image!); double half = 63 * p.Scale / Math.Max(i.PixelWidth, i.PixelHeight), top = 151 + p.Y - i.PixelHeight * half, foot = 151 + p.Y + i.PixelHeight * half; var front = Photo.Front(d);
                Need(bench.PhotoWorn == Worn.Rising && !d.CoverArt && Words() == "" && Toast() == "" && !Has("PhotoBare") && Has("Handle-Move"), $"{where} does not rise whole: {Words()} {Toast()}"); Need(top is > 4 && top < front.Y - 15 && foot < front.Bottom - 8, $"{where}, from {top:0} to {foot:0}");
            }
            var before = w.Current; Press("PhotoWorn-Rising"); Print("A wide one"); Shot("rising-print");
            Press("PhotoWorn-Sticker"); Need(bench.PhotoWorn == Worn.Sticker && w.Current.Image == null && w.Current.Stickers.Length == 1 && Words() == "", "As a sticker"); Shot("sticker-print");

            // ---- The colours come back exactly, whatever is done in between.
            Toggle("PhotoMatch", false); Need((w.Current.Color, w.Current.End, w.Current.Middle) == (bare.Color, bare.End, bare.Middle), "The colour before is another");
            Toggle("PhotoMatch", true); Press("PhotoWorn-Front"); Drag("PhotoMove", 0, -8); Toggle("PhotoMatch", false); Need((w.Current.Color, w.Current.End, w.Current.Middle) == (bare.Color, bare.End, bare.Middle), "The colour before, after moving it");
            Undo(); Need(On("PhotoMatch"), "The switch does not follow the history"); Undo(); Undo(); Undo(); Need(!On("PhotoMatch"), "The switch, further back"); Undo(); Toggle("PhotoMatch", false); Need(w.Current.Color == bare.Color && w.Current.Middle == bare.Middle, "The colour before, after going back");

            // ---- Taking it off leaves the design as it was: the same one if nothing else has changed.
            foreach (var how in new[] { Worn.Front, Worn.Rising, Worn.Sticker })
            {
                w.Edit(bare); wait(10); Drop(cat); if (bench.PhotoWorn != how) Press("PhotoWorn-" + how); Need(bench.PhotoWorn == how, "Not worn " + how);
                Press("PhotoRemove"); Need(ReferenceEquals(w.Current, bare) && Has("PhotoFirst"), "Taken off from " + how);
            }

            // ---- Over a folder with everything on it, nothing else changes.
            Sticker[] stuck = [new("star", "#FFD166", new(-60, 30, .5, 9)), new("music", "#CA304E", new(70, -36, .4))];
            var full = Catalog.All.First(d => d.English == "Boarding Pass") with { Symbol = "heart", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#18181E", Stickers = stuck, Label = "2026", Badge = "music", Matter = Studio.Lumen.Matter.Leather, Positions = [new(58, 50, .5), new(-20, 10, .4), new(), new(-9, -9)] };
            void Kept(string where)
            {
                var d = w.Current; var others = d.Stickers.Where(s => s.Picture == null).ToArray();
                Need(others.SequenceEqual(stuck) && (d.Label, d.Badge, d.Symbol, d.SymbolInk, d.GlyphStyle, d.Shape, d.Matter, d.Texture, d.Finish) == (full.Label, full.Badge, full.Symbol, full.SymbolInk, full.GlyphStyle, full.Shape, full.Matter, full.Texture, full.Finish) &&
                    (d.Positions[0], d.Positions[1], d.Positions[3]) == (full.Positions[0], full.Positions[1], full.Positions[3]) && ReferenceEquals(d.Order, full.Order) && ReferenceEquals(d.Stamps, full.Stamps), "Something else changed: " + where);
            }
            w.Edit(full); wait(20); Drop(cat); Need(!On("PhotoMatch") && w.Current.Color == full.Color, "It already had something of its owner, and its colour has changed"); Kept("rising"); Shot("over-everything");
            foreach (var how in new[] { Worn.Front, Worn.Sticker, Worn.Rising, Worn.Sticker, Worn.Front }) { Press("PhotoWorn-" + how); Kept(how.ToString()); }
            Drag("PhotoMove", 30, -12); Kept("dragging"); bench.WheelPhoto(3, new(128, 150)); wait(20); Kept("the wheel"); Toggle("PhotoMatch", true); Kept("matching"); Toggle("PhotoMatch", false); Need(w.Current.Color == full.Color && w.Current.End == full.End, "The colours of a full one");
            Press("PhotoRemove"); Need(ReferenceEquals(w.Current, full), "Taken off from a full one");

            // ---- Where it is seen is where it is moved. One gesture, one step.
            w.Edit(bare); wait(10); Drop(coast); before = w.Current; var spot = before.Positions[2];
            Drag("PhotoMove", 0, -8, true); Need(w.Current == before, "Escape does not leave it"); Drag("PhotoMove", 60, -8); Need(w.Current.Positions[2].Y < spot.Y && w.Current.Positions[2].X == 0, "It moves only where there is picture"); Undo(); Need(w.Current == before, "Undoing a drag");
            // Windows can deliver several notches in one event. Drive a single event so a busy
            // dispatcher cannot stretch synthetic pauses past the gesture's grouping window.
            bench.WheelPhoto(5, new(150, 150));
            Need(Math.Abs(w.Current.Positions[2].Scale - Math.Pow(1.08, 5)) < .01, "The wheel");
            Undo(); Need(w.Current == before, "One wheel event is one undo step");
            Key("PhotoZoom", System.Windows.Input.Key.Up); Key("PhotoMove", System.Windows.Input.Key.Right); Key("PhotoMove", System.Windows.Input.Key.Add); Need(w.Current.Positions[2].Scale > 1.07 && w.Current.Positions[2].X > 0, "The keyboard"); Undo(); Need(w.Current == before, "Undoing the keyboard");
            Drag("PhotoZoom", 90, 70); Need(w.Current.Positions[2].Scale > 1.2, "The corner");
            var hand = Find<Thumb>("PhotoMove"); hand.RaiseEvent(new DragStartedEventArgs(200, 150) { RoutedEvent = Thumb.DragStartedEvent }); hand.RaiseEvent(new DragDeltaEventArgs(60, 20) { RoutedEvent = Thumb.DragDeltaEvent }); Shot("dragging"); hand.RaiseEvent(new DragCompletedEventArgs(60, 20, true) { RoutedEvent = Thumb.DragCompletedEvent }); Drag("PhotoMove", 5000, -5000); NoGap("after pulling it away");
            void NoGap(string where)
            {
                // The colour of the folder is not seen anywhere in the front: with another one, the same picture.
                var d = w.Current with { Shadow = 0, Light = 0, Paper = false, Finish = Finish.Matte, Edge = 0 }; var front = Photo.Front(d);
                byte[] Pixels(string colour) { var data = new byte[256 * 256 * 4]; Painter.Draw(d with { Color = colour, End = colour, Middle = null }, 256).CopyPixels(data, 1024, 0); return data; }
                byte[] red = Pixels("#FF0000"), blue = Pixels("#0000FF");
                foreach (var (fx, fy) in new[] { (.5, .06), (.5, .94), (.04, .5), (.96, .5), (.5, .5) }) { int at = ((int)(front.Y + front.Height * fy) * 256 + (int)(front.X + front.Width * fx)) * 4; Need(Math.Abs(red[at] - blue[at]) + Math.Abs(red[at + 2] - blue[at + 2]) < 40, $"A gap at {fx}, {fy} {where}"); }
            }

            // ---- With another model the picture still covers it all, or rests on its edge. It is the same step.
            before = w.Current; Press("Tool-3"); Press("Model-Vinyl"); NoGap("in another model"); Need(w.Current.Shape == Shape.Vinyl && w.Current.Image == before.Image, "The picture is lost with the model"); Undo(); Need(w.Current == before, "Undoing the model");
            Press("Tool-7"); w.Edit(bare); wait(10); Drop(cat); double Foot() { var p = w.Current.Positions[2]; var i = SafeImage.LoadPng(w.Current.Image!); return 151 + p.Y + 63 * p.Scale * i.PixelHeight / Math.Max(i.PixelWidth, i.PixelHeight) - Photo.Front(w.Current).Bottom; }
            double foot = Foot(); Press("Tool-3"); foreach (string model in new[] { "Calendar", "Polaroid", "CameraLens" }) { Press("Model-" + model); Need(Math.Abs(Foot() - foot) < .6, $"It does not rest on {model}: {Foot():0.0}"); }
            Shot("another-model"); Press("Tool-7");

            // ---- Changing it keeps the way it was worn.
            Need(bench.PhotoWorn == Worn.Rising, "Rising"); Drop(coast); Print("Another one"); Drop(garden); Print("A tall one"); Shot("rising-print-tall");
            Drop(cat); Need(bench.PhotoWorn == Worn.Rising && On("PhotoBare"), "The way is not kept"); before = w.Current; Toggle("PhotoBare", false); Need(bench.PhotoWorn == Worn.Rising && !On("PhotoBare") && w.Current.Image != before.Image, "With its background it rises too"); Shot("rising-with-background"); Undo(); Need(w.Current == before && On("PhotoBare"), "Undoing the background"); Toggle("PhotoBare", false);
            Press("PhotoWorn-Front"); Need(!On("PhotoBare"), "The front is full"); Toggle("PhotoBare", true); Need(bench.PhotoWorn == Worn.Rising && On("PhotoBare"), "Without its background"); Drop(loose); Need(bench.PhotoWorn == Worn.Rising && !Has("PhotoBare"), "One that came without a background");
            Press("PhotoWorn-Sticker"); var place = w.Current.Stickers[^1].Position; Drop(cat); Need(w.Current.Stickers.Length == 1 && w.Current.Stickers[0].Position == place, "It does not take the place of the other"); Toggle("PhotoBare", false); Need(bench.PhotoWorn == Worn.Sticker && w.Current.Stickers[0].Position == place, "With its background");
            Press("PhotoWorn-Front"); Press("PhotoWorn-Sticker"); Need(!On("PhotoBare") && w.Current.Stickers[0].Position == place, "It forgot how it was left");
            Undo(); Undo(); Press("PhotoRemove"); Need((w.Current.Color, w.Current.End, w.Current.Middle) == (Color(Shape.CameraLens)), "The colours of the model");
            (string, string, string?) Color(Shape shape) { var m = Catalog.All.First(d => d.Shape == shape); return (m.Color, m.End, m.Middle); }

            // ---- As stickers, up to eight. Each one goes in its place, and the others are not touched in a single field.
            w.Edit(bare with { Symbol = "heart", GlyphStyle = GlyphStyle.Sticker, SymbolInk = "#D0304A", Positions = [new(0, 0, .5), new(), new(), new()] }); wait(10);
            Drop(cat); Press("PhotoWorn-Sticker"); var heart = w.Current.Positions[0];
            for (int i = 2; i <= StickerStack.Limit; i++)
            {
                var had = w.Current.Stickers; Raise(Find<Button>("PhotoAnother"), DragDrop.DropEvent, new DataObject(DataFormats.FileDrop, new[] { i % 2 == 0 ? garden : loose })); Until(() => !bench.PhotoReading, "another"); Ready();
                Need(w.Current.Stickers.Length == i && w.Current.Stickers[..^1].SequenceEqual(had) && w.Current.Positions[0] == heart && w.Current.Stickers[^1].Picture != null, $"Sticker {i + 1}");
            }
            Need(!Find<Button>("PhotoAnother").IsEnabled && Has("PhotoHeld-6") && !Has("PhotoHeld-7"), "More than eight are offered"); Shot("eight"); before = w.Current; w.Current.Validate();
            Need(bench.TakePhotos(new DataObject(DataFormats.FileDrop, new[] { coast }), true), "a ninth"); Until(() => !bench.PhotoReading, "a ninth"); Ready(); Need(w.Current == before && Words() == "Ya hay ocho stickers.", "A ninth: " + Words());
            Press("PhotoWorn-Front"); Need(w.Current.Stickers.SequenceEqual(before.Stickers[..^1]) && w.Current.CoverArt, "From the stickers to the front"); Undo(); Need(w.Current == before, "Undoing it");
            Press("PhotoHeld-2"); Press("PhotoRemove"); Need(w.Current.Stickers.SequenceEqual([.. before.Stickers[..2], .. before.Stickers[3..]]), "Another one was taken off"); Undo();
            // The same stickers in the other tool: neither symbol nor ink, but it moves, locks and is ordered as any other.
            Press("PhotoHeld-3"); Press("Tool-1"); Need(Find<Button>("StickerPicker").ToolTip as string == "5   Foto" && !Find<Button>("Sticker-heart").IsEnabled && !Find<Button>("StickerColor").IsEnabled && !Find<Button>("Sticker-spark").Background.Equals(App.BrushFor("Tint")), "A picture among the stickers"); Shot("among-stickers");
            Press("StickerPosition-3"); Need(w.Current.Stickers[3].Picture == before.Stickers[3].Picture && w.Current.Stickers[3].Position.X == 76, "Moving it took its picture away"); Undo(); Press("StickerLock"); Press("Tool-7");
            Need(!Find<Button>("PhotoRemove").IsEnabled && !Find<Button>("PhotoWorn-Front").IsEnabled && !Has("Handle-Move"), "It was locked"); Undo();

            // ---- Several at once: the first one is the picture, and the others go with it.
            w.Edit(bare); wait(10); Drop(coast, cat, garden); Need(w.Current.CoverArt && w.Current.Stickers.Length == 2 && Has("PhotoHeld-2"), "Three at once"); Shot("several"); Undo(); Need(ReferenceEquals(w.Current, bare), "Three at once are one step");

            // In the focus mode it is moved just the same.
            w.Edit(bare); wait(10); Drop(coast); before = w.Current; Press("PhotoWorn-Front"); bench.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(bench)!, 0, System.Windows.Input.Key.F) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); wait(120);
            var lens = Descendants<Thumb>(Find<DockPanel>("FocusView")).Single(t => AutomationProperties.GetAutomationId(t) == "PhotoZoom"); Need(lens.IsVisible, "The focus mode does not move the photo");
            lens.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(bench)!, 0, System.Windows.Input.Key.Up) { RoutedEvent = Keyboard.KeyDownEvent }); wait(60); Need(w.Current != before, "The focus mode does not change the photo"); ShotWindow(bench, output, "photo-focus");
            Find<Button>("ExitViewer").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); wait(60); Ready(); w.Edit(bare); wait(10);

            // Another one goes to the front: the one that was there takes its place among the stickers. None is lost.
            Drop(coast, cat, garden); Press("PhotoHeld-0"); Need(On("PhotoMatch"), "It matches the first one"); var trio = w.Current; var hole = trio.Stickers[0].Position; Press("PhotoHeld-1"); Need(!On("PhotoMatch"), "The colour of the first one is said to be of the second");
            foreach (var how in new[] { Worn.Front, Worn.Rising })
            {
                Press("PhotoWorn-" + how); Need(bench.PhotoWorn == how && w.Current.Image != trio.Image && w.Current.Stickers.Length == 2 && Has("PhotoHeld-2"), "One was lost: " + how);
                Need(w.Current.Stickers.Any(k => k.Position == hole && k.Picture != trio.Stickers[0].Picture) && w.Current.Stickers.Contains(trio.Stickers[1]), "It does not take its place: " + how); if (how == Worn.Front) Shot("changed-places"); Undo(); Need(w.Current == trio, "Undoing the change of places"); Press("PhotoHeld-1");
            }
            // One that is locked in the layers is neither taken off, nor changed, nor sent away.
            Press("PhotoHeld-0"); w.Edit(w.Current with { PositionLocks = w.Current.PositionLocks | 1 << (int)Layer.Image }); wait(20); Ready(); var tied = w.Current;
            Need(!Find<Button>("PhotoRemove").IsEnabled && !Find<Button>("PhotoChange").IsEnabled && !Find<Button>("PhotoWorn-Rising").IsEnabled, "The front was locked");
            Press("PhotoHeld-1"); Press("PhotoWorn-Front"); Need(w.Current == tied && Words() == "La otra foto está bloqueada.", "The locked one was sent away: " + Words());
            Press("PhotoHeld-0"); Drop(loose); Need(w.Current.Image == tied.Image && w.Current.Stickers.Length == 3, "The locked one was replaced"); w.Edit(bare); wait(10);

            // Folders that come with a photo are the ones it is for, whatever they are called.
            string album = Directory.CreateDirectory(Path.Combine(temp, "Verano.png")).FullName; int chosen = w.Checked.Count;
            Drop(coast, album); Until(() => w.Checked.Contains(album), "the folder was forgotten"); Need(bench.PhotoWorn == Worn.Front && Has("PhotoRemove") && w.Checked.Count == chosen + 1, "A photo with its folder"); w.Checked.Remove(album); w.Folders.Remove(album); w.Edit(bare); wait(10);

            // Something that is not a photo does not take anybody away from where they were.
            string note = Path.Combine(temp, "Nota.txt"); File.WriteAllText(note, "No"); bench.Navigate(2); wait(60); Raise(bench, DragDrop.DropEvent, new DataObject(DataFormats.FileDrop, new[] { note })); wait(60); Need(Seek("Tool-7") == null && Toast().Length > 10, "A text opened the studio: " + Toast());
            // What another program fails to give is told, and nothing stops.
            Raise(bench, DragDrop.DropEvent, new Faulty()); wait(30); bench.Navigate(3); wait(120); Press("Tool-7"); Raise(bench, DragDrop.DropEvent, new Faulty()); wait(30); Need(ReferenceEquals(w.Current, bare) && !bench.PhotoReading, "A faulty program");

            // ---- Pasted. The computer's clipboard is not touched: this one is made here.
            var shot = Pictures.Coast(640, 400); var pixels = new byte[640 * 400 * 4]; new FormatConvertedBitmap(shot, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 2560, 0); for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 0;
            Paste(new DataObject(DataFormats.Bitmap, BitmapSource.Create(640, 400, 96, 96, PixelFormats.Bgra32, null, pixels, 2560))); Need(bench.PhotoWorn == Worn.Front, "A copy of the screen"); Press("PhotoRemove");
            var png = new DataObject(); png.SetData("PNG", new MemoryStream(File.ReadAllBytes(loose))); png.SetData(DataFormats.Bitmap, Pictures.Coast(64, 64)); Paste(png); Need(bench.PhotoWorn == Worn.Rising && !Has("PhotoBare"), "A copied cutout loses what is transparent"); Press("PhotoRemove");
            Paste(new DataObject(DataFormats.FileDrop, new[] { coast })); Need(bench.PhotoWorn == Worn.Front, "A copied file"); Press("PhotoRemove");
            Paste(new DataObject(DataFormats.UnicodeText, "hola")); Need(Toast() == "No hay ninguna foto copiada." && ReferenceEquals(w.Current, bare), "Pasting a text: " + Toast()); Paste(null); Need(ReferenceEquals(w.Current, bare), "Pasting nothing");
            bench.Pasteboard = () => throw new System.Runtime.InteropServices.COMException("CLIPBRD_E_CANT_OPEN", unchecked((int)0x800401D0)); bench.PastePhoto(); wait(30); Need(Toast().Length > 15 && !Toast().Contains("CLIPBRD"), "A clipboard in use: " + Toast()); bench.Pasteboard = () => throw new Exception("The real clipboard");

            // ---- What cannot be read is told, and nothing changes.
            string broken = Path.Combine(temp, "Rota.jpg"), text = Path.Combine(temp, "Notas.txt"), heavy = Path.Combine(temp, "Pesada.png"), nothing = Save(Pictures.Empty(), "Nada.png");
            var half = File.ReadAllBytes(coast); File.WriteAllBytes(broken, [.. half[..200], .. new byte[4000]]); File.WriteAllText(text, "No es una foto"); string dead = Path.Combine(temp, "Rota.ico"), torn = Path.Combine(temp, "Rota.svg"); File.WriteAllBytes(dead, new byte[64]); File.WriteAllText(torn, "<svg><path d="); using (var big = File.Create(heavy)) big.SetLength(PhotoImport.MaxBytes + 1L);
            foreach (var (file, says) in new[] { (broken, "Esta foto está dañada. Prueba con otra."), (text, "Formato no admitido. Usa PNG, JPG, ICO o SVG."), (dead, "Esta foto está dañada. Prueba con otra."), (torn, "Esta foto está dañada. Prueba con otra."), (heavy, "La foto no puede pasar de 40 MB."), (nothing, "La imagen es completamente transparente. Elige otra imagen con colores visibles.") }) { Drop(file); Need(Toast() == says && ReferenceEquals(w.Current, bare), Path.GetFileName(file) + ": " + Toast()); }
            File.Delete(heavy); Drop(broken, cat); Need(w.Current.Image != null && Toast().Contains("dañada"), "One that is damaged spoils the others"); Undo();

            // ---- The largest one, with the window alive meanwhile.
            var noise = new byte[3600 * 3600 * 3]; new Random(5).NextBytes(noise); string huge = Save(BitmapSource.Create(3600, 3600, 96, 96, PixelFormats.Bgr24, null, noise, 3600 * 3), "Enorme.png"); long weight = new FileInfo(huge).Length; Need(weight is > 38_000_000 and < 40_000_000, "It weighs " + weight);
            int beats = 0; double worst = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); double last = 0; var pulse = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(5) };
            pulse.Tick += (_, _) => { double now = clock.Elapsed.TotalMilliseconds; if (bench.PhotoReading) { beats++; worst = Math.Max(worst, now - last); } last = now; };
            pulse.Start(); wait(40); last = clock.Elapsed.TotalMilliseconds; double from = last; Need(bench.TakePhotos(new DataObject(DataFormats.FileDrop, new[] { huge })), "huge"); Until(() => !bench.PhotoReading, "huge"); double took = clock.Elapsed.TotalMilliseconds - from; pulse.Stop(); Ready();
            Need(bench.PhotoWorn == Worn.Front && beats > 3 && worst < 250, $"The window stops: {beats} beats, {worst:0} ms, {took:0} ms in all, {bench.PhotoWorn}, {Toast()}"); Console.WriteLine($"{weight / 1e6:0.0} MB in {took:0} ms, worst pause {worst:0} ms"); Undo(); File.Delete(huge);

            // ---- An old reading never goes over a newer one, nor arrives when it is no longer wanted.
            using (var gate = new ManualResetEventSlim())
            {
                byte[] Slow() { gate.Wait(20000); return PhotoImport.Read(garden); }
                var old = bench.TakePhotos([Slow]); wait(30); Need(bench.PhotoReading, "Not reading"); Drop(cat); before = w.Current; gate.Set(); Until(() => old.IsCompleted, "the old one"); wait(60); Need(w.Current == before && bench.PhotoWorn == Worn.Rising, "An old picture went over the new one"); Undo();
                gate.Reset(); old = bench.TakePhotos([Slow]); wait(30); bench.Navigate(2); gate.Set(); Until(() => old.IsCompleted, "left"); wait(60); Need(ReferenceEquals(w.Current, bare) && !bench.PhotoReading, "It arrived after leaving"); bench.Navigate(3); wait(30);
            }

            // ---- The image of the layers goes on as it was, and from there it can be worn too.
            bench.Import(coast); wait(60); Need(Has("LayerLock-Image") && w.Current is { CoverArt: false, FullImage: false, Image: not null } && Has("Handle-Move"), "The layers"); var layered = w.Current;
            Press("Tool-7"); Until(() => Has("PhotoRemove") && bench.PhotoResting, "a picture of the layers"); Need(bench.PhotoWorn == null && w.Current == layered, "Looking at it changed it"); Press("PhotoWorn-Front"); Need(w.Current.CoverArt && w.Current.Image != null, "From the layers to the front"); Undo(); Need(w.Current == layered, "Undoing it");
            // A design that comes from a file knows nothing of where its picture came from, and it works the same.
            w.Edit(bare); wait(10); Drop(cat); Press("PhotoWorn-Front"); var saved = System.Text.Json.JsonSerializer.Deserialize<Design>(System.Text.Json.JsonSerializer.Serialize(w.Current))!.Validate(); w.Edit(saved); wait(60); Until(() => bench.PhotoResting && Has("PhotoBare"), "a saved one");
            Need(bench.PhotoWorn == Worn.Front && On("PhotoMatch"), "A saved one"); Press("PhotoWorn-Rising"); Need(bench.PhotoWorn == Worn.Rising, "A saved one rises"); Toggle("PhotoMatch", false); Need(w.Current.Color == Catalog.All[0].Color, "The colours of its model"); Press("PhotoRemove"); Need(w.Current.Image == null && w.Current.Stickers.Length == 0, "A saved one is taken off");
            // One of a sort that is lit goes on being turned with a picture stuck on it.
            Motion.Mode = 1; w.Edit(bare with { Matter = Studio.Lumen.Matter.Leather }); wait(30); Drop(cat); Press("PhotoWorn-Sticker"); wait(400); Need(!Descendants<Canvas>(bench).Any(c => c is { IsHitTestVisible: false, Children.Count: 2 } && c.Children[1] is Image), "The picture never rests");
            var light = bench.liveLight!; int frames = light.Frames; light.Aim(new(.4f, .2f), true); Until(() => light.Resting, "the light"); Need(light.Frames > frames, "The light stops with a picture"); light.Aim(default, true); Until(() => light.Resting, "the light rests"); Motion.Mode = 2;
            bench.Close();

            // ---- Every arrangement, language and light. Nothing is cut and everything has its name.
            var words = new Dictionary<UiLanguage, string[]>();
            foreach (var (name, layout, smart, floating, wide, tall, theme, language, contrast) in new (string, int, bool, bool, double, double, int, UiLanguage, bool)[]
            {
                ("light-en", 1, true, true, 1340, 862, 2, UiLanguage.English, false), ("960-es", 1, true, true, 960, 640, 1, UiLanguage.Spanish, false), ("960-zh", 1, true, true, 960, 640, 2, UiLanguage.SimplifiedChinese, false),
                ("contrast", 1, true, true, 1340, 862, 1, UiLanguage.Spanish, true), ("medium-en", 1, true, false, 1100, 760, 2, UiLanguage.English, false), ("960-rail", 1, true, false, 960, 640, 1, UiLanguage.Spanish, false), ("strip", 1, false, true, 1340, 862, 1, UiLanguage.Spanish, false), ("strip-960", 1, false, true, 960, 640, 1, UiLanguage.Spanish, false),
                ("obsidian", 2, true, true, 1340, 862, 1, UiLanguage.Spanish, false), ("obsidian-960", 2, false, false, 960, 640, 1, UiLanguage.Spanish, false), ("orbit", 3, true, true, 1340, 862, 2, UiLanguage.English, false), ("orbit-960", 3, true, false, 960, 640, 1, UiLanguage.SimplifiedChinese, false)
            })
            {
                (w.Prefs.WorkspaceLayout, w.Prefs.SmartDock, w.Prefs.StudioFloating, w.Prefs.Theme, w.Prefs.Language) = (layout, smart, floating, theme, language); Appearance.ForcedContrast = contrast ? true : null;
                w.Edit(bare); Open(wide, tall); Press("Tool-7"); if (name is "960-es" or "contrast") Shot("empty-" + name); Drop(cat, coast); Press("PhotoHeld-0"); Shot("rising-" + name);
                Need(Find<ScrollViewer>("InspectorScroll").ScrollableHeight < 1, $"{name}: it does not fit by {Find<ScrollViewer>("InspectorScroll").ScrollableHeight:0}");
                foreach (var c in Descendants<Control>(bench).Where(c => c.IsVisible && c is Button or CheckBox or Slider or TextBox or Thumb && AutomationProperties.GetAutomationId(c) is { Length: > 0 } id && (id.StartsWith("Photo") || id.StartsWith("Tool-"))))
                {
                    Need(!string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)), $"{name}: no name in {AutomationProperties.GetAutomationId(c)}");
                    // Its parents do not cut it either.
                    if (c is Thumb) continue; var all = new Rect(0, 0, c.ActualWidth, c.ActualHeight); for (var up = VisualTreeHelper.GetParent(c) as FrameworkElement; up != null && up != bench; up = VisualTreeHelper.GetParent(up) as FrameworkElement) if (up.ClipToBounds || up is ScrollContentPresenter) { var at = c.TransformToAncestor(up).TransformBounds(all); Need(at.X > -1 && at.Y > -1 && at.Right < up.ActualWidth + 1 && at.Bottom < up.ActualHeight + 1, $"{name}: {AutomationProperties.GetAutomationId(c)} is cut"); }
                }
                foreach (var t in Descendants<TextBlock>(Find<ScrollViewer>("InspectorScroll")).Where(t => t.IsVisible && t.TextWrapping == TextWrapping.NoWrap && t.Text.Length > 0)) { t.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); Need(t.DesiredSize.Width <= t.ActualWidth + t.Margin.Left + t.Margin.Right + 1, $"{name}: «{t.Text}» does not fit"); t.InvalidateMeasure(); }
                words.TryAdd(language, [.. Descendants<Control>(bench).Where(c => AutomationProperties.GetAutomationId(c).StartsWith("Photo")).Select(c => AutomationProperties.GetName(c)).Where(n => n is not ("Sticker" or "Pop out") && n.Length > 0)]);
                Press("PhotoWorn-Front"); Need(Has("PhotoMove") && Has("PhotoZoom"), name + ": no handles"); if (name is "light-en" or "contrast" or "orbit") Shot("front-" + name); Press("PhotoRemove"); bench.Close();
            }
            foreach (var (a, b) in new[] { (UiLanguage.Spanish, UiLanguage.English), (UiLanguage.English, UiLanguage.SimplifiedChinese), (UiLanguage.Spanish, UiLanguage.SimplifiedChinese) }) Need(!words[a].Intersect(words[b]).Any(), $"Not translated: {string.Join(", ", words[a].Intersect(words[b]))}");
            Appearance.ForcedContrast = null;
            Console.WriteLine("OK · drop, paste, three ways, drag, wheel, keyboard, background, colours, eight stickers, history, errors, old readings, layers, saved designs, three arrangements, three languages");
        }
        catch { if (bench is { IsLoaded: true }) Shot("failure"); throw; }
        finally { Motion.Mode = 2; Appearance.ForcedContrast = null; w.Prefs.Language = UiLanguage.Spanish; w.Prefs.Theme = 1; bench?.Close(); }
    }
}

/// <summary>Pictures drawn for the walkthroughs. Nobody's photographs are needed.</summary>
internal static class Pictures
{
    static BitmapSource Paint(int w, int h, Action<DrawingContext> draw)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) draw(dc);
        var made = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        made.Render(visual); made.Freeze(); return made;
    }
    static Color Hex(string s) => (Color)ColorConverter.ConvertFromString(s);
    static Brush B(string s) => new SolidColorBrush(Hex(s));
    static Brush Down(params string[] colors) { var g = new LinearGradientBrush { EndPoint = new(0, 1) }; for (int i = 0; i < colors.Length; i++) g.GradientStops.Add(new(Hex(colors[i]), i / (double)(colors.Length - 1))); return g; }
    static Brush Glow(params string[] colors) { var g = new RadialGradientBrush(); for (int i = 0; i < colors.Length; i++) g.GradientStops.Add(new(Hex(colors[i]), i / (double)(colors.Length - 1))); return g; }

    internal static BitmapSource Empty() => Paint(40, 40, _ => { });

    /// <summary>Its background cannot be taken away.</summary>
    internal static BitmapSource Coast(int w = 1200, int h = 800) => Paint(w, h, dc =>
    {
        dc.PushTransform(new ScaleTransform(w / 1200d, h / 800d));
        dc.DrawRectangle(Down("#27416F", "#6F6E9C", "#E39A86", "#F8C98B"), null, new(0, 0, 1200, 520));
        dc.DrawEllipse(Glow("#FFFFE9B8", "#88FFD489", "#00FFC070"), null, new(790, 408), 300, 230);
        dc.DrawEllipse(B("#FFF3D2"), null, new(790, 408), 46, 46);
        dc.DrawRectangle(Down("#E9A97F", "#6D6A8E", "#22355C"), null, new(0, 506, 1200, 294));
        var random = new Random(7);
        for (int i = 0; i < 160; i++) { double y = 512 + Math.Pow(random.NextDouble(), 1.6) * 270, wide = 14 + (y - 500) * .5 * random.NextDouble(), x = 790 + (random.NextDouble() - .5) * (60 + (y - 500) * 1.7); dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(70 + random.Next(120)), 255, 224, 170)), null, new(x - wide / 2, y, wide, 2 + (y - 500) / 90), 2, 2); }
        dc.DrawGeometry(B("#8C7C9E"), null, Geometry.Parse("M0 506 L0 372 Q90 300 170 352 Q240 270 330 338 Q420 392 520 440 Q600 470 700 506 Z"));
        dc.DrawGeometry(B("#5B567F"), null, Geometry.Parse("M0 512 L0 430 Q120 372 230 432 Q330 466 420 512 Z"));
        dc.DrawGeometry(B("#5B567F"), null, Geometry.Parse("M1200 510 L1200 402 Q1110 372 1040 440 Q990 470 930 510 Z"));
        dc.DrawGeometry(Down("#2A2C4B", "#14172B"), null, Geometry.Parse("M0 800 L0 640 Q110 604 240 660 Q400 700 520 770 L560 800 Z"));
        dc.DrawGeometry(B("#1A1D35"), null, Geometry.Parse("M150 660 Q158 560 150 470 L162 470 Q172 566 172 664 Z M156 474 Q90 430 52 470 Q104 446 156 482 Z M156 474 Q120 396 60 402 Q120 420 156 480 Z M158 474 Q174 390 236 388 Q184 418 162 480 Z M158 476 Q226 428 268 474 Q214 450 160 484 Z M156 474 Q150 410 168 372 Q176 420 162 478 Z"));
        dc.Pop();
    });

    /// <summary>A cat in front of a wall: its background goes away cleanly.</summary>
    internal static BitmapSource Cat(int w = 1000, int h = 1000, bool wall = true) => Paint(w, h, dc =>
    {
        dc.PushTransform(new ScaleTransform(w / 1000d, h / 1000d));
        if (wall) dc.DrawRectangle(Down("#DCE3E6", "#CBD4D9"), null, new(0, 0, 1000, 1000));
        Brush fur = Down("#F2A65A", "#DE8038"), dark = B("#C4652A"), cream = B("#FFF1DC"), ink = B("#2B2320"), pink = B("#E58C86");
        dc.DrawGeometry(null, new Pen(fur, 74) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Geometry.Parse("M690 860 Q880 850 850 660 Q832 560 760 590"));
        dc.DrawGeometry(null, new Pen(dark, 74) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Geometry.Parse("M800 582 Q776 574 760 590"));
        dc.DrawGeometry(fur, null, Geometry.Parse("M300 930 Q250 700 340 560 Q420 470 500 470 Q580 470 660 560 Q750 700 700 930 Q500 962 300 930 Z"));
        dc.DrawGeometry(cream, null, Geometry.Parse("M400 640 Q500 560 600 640 Q632 780 566 930 Q500 944 434 930 Q368 780 400 640 Z"));
        foreach (int x in new[] { 372, 628 }) dc.DrawGeometry(cream, new Pen(dark, 5), Geometry.Parse(FormattableString.Invariant($"M{x - 66} 936 Q{x - 70} 872 {x} 870 Q{x + 70} 872 {x + 66} 936 Q{x} 956 {x - 66} 936 Z")));
        dc.DrawGeometry(fur, null, Geometry.Parse("M286 330 L262 96 Q262 74 284 86 L424 186 Z M714 330 L738 96 Q738 74 716 86 L576 186 Z"));
        dc.DrawGeometry(pink, null, Geometry.Parse("M306 262 L294 146 L386 212 Z M694 262 L706 146 L614 212 Z"));
        dc.DrawEllipse(fur, null, new(500, 372), 262, 224);
        dc.DrawGeometry(dark, null, Geometry.Parse("M500 150 Q520 210 500 262 Q480 210 500 150 Z M424 162 Q462 206 456 256 Q424 216 424 162 Z M576 162 Q538 206 544 256 Q576 216 576 162 Z M242 372 Q300 372 330 392 Q288 398 244 398 Z M250 432 Q304 420 336 430 Q296 446 258 456 Z M758 372 Q700 372 670 392 Q712 398 756 398 Z M750 432 Q696 420 664 430 Q704 446 742 456 Z"));
        dc.DrawEllipse(cream, null, new(452, 470), 82, 66); dc.DrawEllipse(cream, null, new(548, 470), 82, 66); dc.DrawEllipse(cream, null, new(500, 520), 60, 44);
        foreach (int x in new[] { 392, 608 }) { dc.DrawEllipse(B("#7FB86A"), new Pen(ink, 8), new(x, 366), 46, 50); dc.DrawEllipse(ink, null, new(x, 368), 20, 40); dc.DrawEllipse(Brushes.White, null, new(x + 13, 348), 11, 11); }
        dc.DrawGeometry(pink, null, Geometry.Parse("M470 432 Q500 420 530 432 Q520 462 500 466 Q480 462 470 432 Z"));
        dc.DrawGeometry(null, new Pen(ink, 7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Geometry.Parse("M500 466 V490 M500 490 Q474 520 446 502 M500 490 Q526 520 554 502"));
        dc.Pop();
    });

    /// <summary>Leaves everywhere: nothing here can be told from its background.</summary>
    internal static BitmapSource Garden(int w = 900, int h = 1200) => Paint(w, h, dc =>
    {
        dc.DrawRectangle(Down("#2E5B3A", "#173424"), null, new(0, 0, w, h));
        var random = new Random(21); string[] greens = ["#3F7F4B", "#5C9E57", "#88BC62", "#2C6440", "#A9CC74", "#244F36"], petals = ["#F2C1CF", "#F7E08A", "#F5F1E6", "#E8837E"];
        for (int i = 0; i < 520; i++) { dc.PushTransform(new TranslateTransform(random.NextDouble() * w, random.NextDouble() * h)); dc.PushTransform(new RotateTransform(random.Next(360))); double s = 30 + random.NextDouble() * 70; dc.DrawGeometry(B(greens[random.Next(greens.Length)]), null, Geometry.Parse(FormattableString.Invariant($"M0 0 Q{s * .5} {-s * .42} {s} 0 Q{s * .5} {s * .42} 0 0 Z"))); dc.Pop(); dc.Pop(); }
        for (int i = 0; i < 46; i++) { dc.PushTransform(new TranslateTransform(random.NextDouble() * w, random.NextDouble() * h)); double s = 12 + random.NextDouble() * 22; var petal = B(petals[random.Next(petals.Length)]); for (int k = 0; k < 6; k++) { dc.PushTransform(new RotateTransform(k * 60)); dc.DrawEllipse(petal, null, new(s, 0), s, s * .56); dc.Pop(); } dc.DrawEllipse(B("#D9932E"), null, new(), s * .5, s * .5); dc.Pop(); }
    });
}

/// <summary>A program that offers a picture and then fails to give it.</summary>
file sealed class Faulty : IDataObject
{
    static object Fail() => throw new System.Runtime.InteropServices.COMException("OLE", unchecked((int)0x8004006A));
    public object GetData(string format) => format == DataFormats.FileDrop ? null! : Fail();
    public object GetData(Type format) => Fail();
    public object GetData(string format, bool autoConvert) => GetData(format);
    public bool GetDataPresent(string format) => format == "PNG";
    public bool GetDataPresent(Type format) => false;
    public bool GetDataPresent(string format, bool autoConvert) => GetDataPresent(format);
    public string[] GetFormats() => ["PNG"];
    public string[] GetFormats(bool autoConvert) => GetFormats();
    public void SetData(object data) { }
    public void SetData(string format, object data) { }
    public void SetData(Type format, object data) { }
    public void SetData(string format, object data, bool autoConvert) { }
}
