using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Studio.Art;
using Studio.Core;

namespace Studio.App;

/// <summary>The time machine. A line runs from before Cromaleta until now and the drawn shelf shows each
/// moment of it. Nothing changes until it is asked for, and the panic button is simply the first end
/// of the cord.</summary>
internal partial class MainWindow
{
    sealed record Stop(DateTimeOffset To, string Title, string When, bool Undone = false, Era? Era = null);
    sealed record Glimpse(DeskThing[] Things, Trip Trip);

    Desk? desk;
    Slider? timeLamp;
    Canvas? knots;
    TextBlock timeTitle = new(), timeWhen = new(), timeWords = new();
    FootButtons timeActions = new();
    DispatcherTimer? timeTimer;
    DispatcherTimer timeRest => timeTimer ??= MakeRest();
    DispatcherTimer MakeRest() { var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; timer.Tick += (_, _) => { timer.Stop(); _ = Reveal(); }; return timer; }
    bool toOrigin;
    readonly ConcurrentDictionary<string, BitmapSource?> timePictures = new(StringComparer.Ordinal);
    Stop[] stops = [];
    Trip? trip;
    bool askingTime;
    // One folder, when only that one is wanted. It is kept while the line is walked.
    string? picked, pickedName;
    // Where each folder is now, by its identity, when it has been moved or has another name.
    Dictionary<string, string> places = [];
    int timeTurn;
    TimeMachine machine => new(vm.Engine);
    internal bool TimeOpen => page == TimePage;
    internal bool TimeReady { get; private set; }

    void BuildTime()
    {
        timeTitle = T("", 21, "Text", true); timeWhen = T("", 12.5, "Muted");
        AutomationProperties.SetAutomationId(timeTitle, "TimeTitle"); AutomationProperties.SetAutomationId(timeWhen, "TimeWhen");
        Spoken(timeTitle);
        picked = pickedName = null;
        desk = new Desk(Pattern()) { Pick = PickFolder };
        AutomationProperties.SetName(desk, L("Las carpetas que ha cambiado Cromaleta, como estaban entonces", "The folders Cromaleta has changed, as they were then", "Cromaleta 更改过的文件夹当时的样子"));
        timeWords = Words("TimeWords"); timeActions = new();
// The shelf has all the room. What moment it is, and going back to it, are over the line, where the hand is.
        timeWords.VerticalAlignment = VerticalAlignment.Center; timeWords.TextAlignment = TextAlignment.Right; timeWords.Margin = M(24, 0, 16, 0);
        timeActions.VerticalAlignment = timeTitle.VerticalAlignment = VerticalAlignment.Center;
        var moment = Stack(timeTitle, timeWhen); moment.VerticalAlignment = VerticalAlignment.Center; moment.MaxWidth = 420;
        // Always as tall, so that the shelf does not move when the button comes and goes.
        var bar = new DockPanel { Height = 46, Children = { Docked(moment, Dock.Left), Docked(H(timeActions), Dock.Right), timeWords } };
        center.Child = new DockPanel
        {
            Margin = M(24, 0, 24, 12),
            Children = { Docked(Gap(T(Pages[page], 30, "Text", true), 0, 16, 0, 12), Dock.Top), Docked(Gap(TimeLine(), 0, 14), Dock.Bottom), Docked(Gap(bar, 0, 14), Dock.Bottom), desk }
        };
        leavePage = () => { timeTurn++; timeRest.Stop(); };
        _ = LoadTime(toOrigin ? 0 : int.MaxValue);
        toOrigin = false;
    }

    /// <param name="origin">Start at the end of the line where Cromaleta had not changed anything.</param>
    internal void OpenTime(bool origin = false)
    {
        if (busy) return;
        toOrigin = origin;
        Navigate(TimePage);
    }

    async Task LoadTime(int at, string? said = null)
    {
        int turn = ++timeTurn;
        TimeReady = false;
        trip = null; askingTime = false;
        // Until the history is read there is nothing to point at. An older line would send the hand to the wrong moment.
        stops = []; knotAt = [];
        timeActions.Clear();
        timeWords.Text = L("Leyendo el historial…", "Reading the history…", "正在读取历史记录…");
        try
        {
            var (eras, found) = await Task.Run(() => (machine.Eras(), vm.Engine.History.List().DistinctBy(TimeMachine.Key).Take(Desk.Most)
                .Select(e => (Key: TimeMachine.Key(e), Now: vm.Engine.Locate(e))).Where(e => e.Now != null).ToDictionary(e => e.Key, e => e.Now!)));
            if (turn != timeTurn || !TimeOpen) return;
            places = found;
            // The same minute can hold several batches. The time tells them apart only then.
            stops = [new(TimeMachine.Origin, L("Antes de Cromaleta", "Before Cromaleta", "使用 Cromaleta 之前"), ""),
                .. eras.Select(e => new Stop(e.Ended, Called(e), When(e.Ended) + (e.Undone ? L(", devuelto después", ", put back later", "，之后已恢复") : ""), e.Undone, e)),
                new(TimeMachine.Now, L("Ahora", "Now", "现在"), "")];
            timeLamp!.Maximum = stops.Length - 1;
            timeLamp.IsEnabled = stops.Length > 2;
            TieKnots(); _ = Portraits(stops);
            bool moved = (int)timeLamp.Value != Math.Clamp(at, 0, stops.Length - 1);
            timeLamp.Value = Math.Clamp(at, 0, stops.Length - 1);
            if (!moved) LookAtStop();
            timeRest.Stop();
            timeLamp.Focus();
            await Reveal(said);
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            if (turn != timeTurn || !TimeOpen) return;
            timeWords.Text = L("No se pudo leer el historial.", "Could not read the history.", "无法读取历史记录。") + " " + vm.Language.Friendly(ex);
            TimeReady = true;
        }
    }

    string Called(Era era) => era.Title.Length > 0 ? era.Title : L("Cambios en carpetas", "Changes to folders", "文件夹更改");

    string When(DateTimeOffset time)
    {
        var day = time.LocalDateTime;
        string clock = day.ToString("t", CultureInfo.CurrentCulture);
        int ago = (DateTime.Today - day.Date).Days;
        return ago == 0 ? L("Hoy, ", "Today, ", "今天 ") + clock : ago == 1 ? L("Ayer, ", "Yesterday, ", "昨天 ") + clock : day.ToString("D", CultureOf()) + ", " + clock;
    }

    CultureInfo CultureOf() => vm.Language.Culture();

    // ---- The line

    // Each moment is known by what was put then. Under the pictures runs the line, with a mark for each one, and under it the days.
    const double LineTall = 66, LineAt = 45.5, KnotWide = 44;
    double[] knotAt = [];
    Border knotGround = new();
    Rectangle knotMark = new();
    readonly Dictionary<int, Image> knotFace = [];
    // The ones whose picture is always in sight: all of them or, when they are many, one for each day.
    readonly HashSet<int> knotSeen = [];
    int knotOver = -1, knotOn = -1;
    readonly ConcurrentDictionary<Guid, BitmapSource> portraits = new();
    BitmapSource? Portrait(int i) => i == 0 ? timePictures.GetValueOrDefault("bare") : stops[i].Era is { } era ? portraits.GetValueOrDefault(era.Batch) : null;

    FrameworkElement TimeLine()
    {
        knots = new Canvas { IsHitTestVisible = false };
        timeLamp = new Slider { Style = TimeStyle(), Minimum = 0, IsSnapToTickEnabled = true, TickFrequency = 1, SmallChange = 1, LargeChange = 1 };
        AutomationProperties.SetAutomationId(timeLamp, "TimeLamp");
        AutomationProperties.SetName(timeLamp, L("Momento", "Moment", "时刻"));
        timeLamp.ValueChanged += (_, _) => LookAtStop();
        timeLamp.IsKeyboardFocusedChanged += (_, _) => ShowFocus();
        timeLamp.PreviewKeyDown += (_, _) => Dispatcher.BeginInvoke(ShowFocus);
        knots.SizeChanged += (_, _) => TieKnots();
        int Nearest(MouseEventArgs e) { double x = e.GetPosition(knots).X; return knotAt.Length == 0 ? -1 : Enumerable.Range(0, knotAt.Length).MinBy(i => Math.Abs(knotAt[i] - x)); }
        timeLamp.PreviewMouseLeftButtonDown += (_, e) => { if (Nearest(e) is >= 0 and var at) { timeLamp.Focus(); timeLamp.CaptureMouse(); timeLamp.Value = at; } e.Handled = true; };
        timeLamp.PreviewMouseLeftButtonUp += (_, _) => timeLamp.ReleaseMouseCapture();
        timeLamp.PreviewMouseMove += (_, e) =>
        {
            int at = Nearest(e);
            if (timeLamp.IsMouseCaptured && at >= 0) timeLamp.Value = at;
            if (at == knotOver) return;
            knotOver = at; if (at >= 0) timeLamp.ToolTip = stops[at].When.Length > 0 ? stops[at].Title + "\n" + stops[at].When : stops[at].Title;
            ShowKnots();
        };
        timeLamp.MouseLeave += (_, _) => { knotOver = -1; ShowKnots(); };
        timeLamp.PreviewMouseWheel += (_, e) => { timeLamp.Value = Math.Clamp(timeLamp.Value - Math.Sign(e.Delta), 0, timeLamp.Maximum); e.Handled = true; };
        return new Grid { Height = LineTall, Children = { knots, timeLamp } };
    }

    // As with any other control, where the keyboard is matters to those who use it.
    void ShowFocus() => knotGround.BorderBrush = Appearance.IsHighContrast || timeLamp is { IsKeyboardFocused: true } && Platform.Desktop.UsingKeyboard ? C("Accent") : Brushes.Transparent;

    // The pictures come from the history, once, and nothing waits for them.
    async Task Portraits(Stop[] now)
    {
        try
        {
            await Task.Run(() =>
            {
                Bare();
                var made = vm.Engine.History.List().ToLookup(e => e.Batch);
                foreach (var era in now.Select(s => s.Era).OfType<Era>().Reverse().Take(160))
                    if (!portraits.ContainsKey(era.Batch) && made[era.Batch].OrderBy(e => e.Folder, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault(e => !e.Cleared) is { } entry && PictureOf(entry) is { } face)
                        portraits[era.Batch] = face;
            });
            if (ReferenceEquals(now, stops) && TimeOpen) TieKnots();
        }
        catch (Exception ex) { vm.Engine.History.Log(ex); }
    }

    void TieKnots()
    {
        if (knots == null || knots.ActualWidth < 60 || stops.Length < 2) return;
        knots.Children.Clear(); knotFace.Clear(); knotSeen.Clear(); knotOn = -1;
        double wide = knots.ActualWidth;
        DateTime? Day(int i) => i <= 0 || i >= stops.Length - 1 ? null : stops[i].To.LocalDateTime.Date;
        // A little more air where one day ends and another begins.
        double air = Math.Min(16, wide / stops.Length / 3), step = (wide - KnotWide - air * Enumerable.Range(1, stops.Length - 1).Count(i => Day(i) != Day(i - 1))) / (stops.Length - 1);
        knotAt = new double[stops.Length];
        for (int i = 0; i < stops.Length; i++) knotAt[i] = i == 0 ? KnotWide / 2 : knotAt[i - 1] + step + (Day(i) != Day(i - 1) ? air : 0);

        knotGround = new Border { Width = KnotWide, Height = 40, CornerRadius = new(9), Background = C("Tint"), BorderThickness = new(1) };
        ShowFocus();
        knots.Children.Add(knotGround);
        knots.Children.Add(new Line { X1 = KnotWide / 2, X2 = wide - KnotWide / 2, Y1 = LineAt, Y2 = LineAt, Stroke = C("Line"), StrokeThickness = 1 });
        for (int i = 0; i < stops.Length; i++)
        {
            bool end = i == 0 || i == stops.Length - 1;
            var tick = new Border { Width = 1, Height = Day(i) != Day(i - 1) && !end ? 9 : 5, Background = C("Muted"), Opacity = stops[i].Undone ? .45 : 1 };
            Canvas.SetLeft(tick, Math.Round(knotAt[i])); Canvas.SetTop(tick, LineAt - .5 - (tick.Height - 1) / 2); knots.Children.Add(tick);
        }
        knotMark = new Rectangle { Width = 3, Height = 13, RadiusX = 1.5, RadiusY = 1.5, Fill = C("Accent") };
        Canvas.SetTop(knotMark, LineAt - 6.5); knots.Children.Add(knotMark);
        double free = double.MinValue;
        for (int i = 0; i < stops.Length - 1; i++) if ((step >= 38 || Day(i) != Day(i - 1) || i == 0) && knotAt[i] >= free) { knotSeen.Add(i); free = step >= 38 ? free : knotAt[i] + KnotWide; }
        for (int i = 0; i < stops.Length; i++)
        {
            FrameworkElement face;
            if (i == stops.Length - 1) face = new Ellipse { Width = 9, Height = 9, Fill = C("Muted"), Margin = new(11.5) };
            else { var picture = new Image { Source = Portrait(i), Width = 32, Height = 32, Stretch = Stretch.Uniform }; knotFace[i] = picture; face = picture; }
            Canvas.SetLeft(face, Math.Round(knotAt[i] - 16)); Canvas.SetTop(face, 4); knots.Children.Add(face);
        }

        // The days are written once, under their first moment, where there is room.
        TextBlock Label(string text, double middle, double from, double to)
        {
            var label = T(text, 12, "Muted"); label.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, Math.Round(Math.Clamp(middle - label.DesiredSize.Width / 2, from, Math.Max(from, to - label.DesiredSize.Width)))); Canvas.SetTop(label, LineTall - 15);
            return label;
        }
        double Right(TextBlock label) => Canvas.GetLeft(label) + label.DesiredSize.Width;
        var first = Label(L("Antes", "Before", "之前"), KnotWide / 2, 0, wide); var last = Label(stops[^1].Title, wide - KnotWide / 2, 0, wide);
        knots.Children.Add(first); knots.Children.Add(last);
        free = Right(first) + 18;
        for (int i = 1; i < stops.Length - 1; i++)
        {
            if (Day(i) == Day(i - 1)) continue;
            var date = Day(i)!.Value;
            var label = Label((DateTime.Today - date).Days switch { 0 => L("Hoy", "Today", "今天"), 1 => L("Ayer", "Yesterday", "昨天"), _ => date.ToString("d MMM", CultureOf()) }, knotAt[i], 0, wide);
            if (Canvas.GetLeft(label) < free)
            {
                // Next to its mark when the first words take its place.
                if (free + label.DesiredSize.Width > (i + 1 < stops.Length ? knotAt[i + 1] + 8 : wide)) continue;
                Canvas.SetLeft(label, free);
            }
            if (Right(label) > Canvas.GetLeft(last) - 14) break;
            knots.Children.Add(label); free = Right(label) + 18;
        }
        ShowKnots();
    }

    // Which one is chosen. Its ground walks to it, unless movement is not wanted.
    void ShowKnots()
    {
        if (knotAt.Length != stops.Length || timeLamp == null || stops.Length == 0) return;
        int on = Math.Clamp((int)timeLamp.Value, 0, stops.Length - 1);
        // The chosen one and the one under the mouse take the place of those beside them.
        bool Clear(int i, int other) => other < 0 || i == other || Math.Abs(knotAt[i] - knotAt[other]) >= KnotWide - 6;
        foreach (var (i, face) in knotFace)
        {
            face.Opacity = i == on || i == knotOver || Appearance.IsHighContrast ? 1 : stops[i].Undone ? .28 : .6;
            face.Visibility = i == on || (i == knotOver || knotSeen.Contains(i) && Clear(i, knotOver)) && Clear(i, on) ? Visibility.Visible : Visibility.Collapsed;
        }
        if (on == knotOn) return;
        void Go(UIElement what, double to)
        {
            double from = Canvas.GetLeft(what);
            Canvas.SetLeft(what, to);
            what.BeginAnimation(Canvas.LeftProperty, knotOn >= 0 && Motion.Enabled && !double.IsNaN(from) ? new System.Windows.Media.Animation.DoubleAnimation(from, to, TimeSpan.FromMilliseconds(170)) { DecelerationRatio = .8, FillBehavior = System.Windows.Media.Animation.FillBehavior.Stop } : null);
        }
        Go(knotGround, Math.Round(knotAt[on] - KnotWide / 2)); Go(knotMark, Math.Round(knotAt[on]) - 1);
        knotOn = on;
    }

    void LookAtStop()
    {
        if (stops.Length == 0 || timeLamp == null) return;
        var stop = stops[Math.Clamp((int)timeLamp.Value, 0, stops.Length - 1)];
        NameStop(stop);
        timeWhen.Visibility = stop.When.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetHelpText(timeLamp, stop.To == TimeMachine.Now ? stop.Title + ". " + L("Mueve el control para mirar atrás", "Move the slider to look back", "移动滑块，回看过去") : stop.Title + ". " + stop.When);
        TimeReady = false; askingTime = false; trip = null;
        ShowKnots();
        // While the lamp is moving only its words follow. The things answer as soon as it slows down.
        if (!timeRest.IsEnabled) timeRest.Start();
    }

    void NameStop(Stop stop)
    {
        timeTitle.Text = pickedName ?? stop.Title; timeTitle.ToolTip = timeTitle.Text;
        timeWhen.Text = pickedName == null ? stop.When : stop.When.Length > 0 ? stop.When : stop.Title;
        timeWhen.Visibility = timeWhen.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>From here on, everything is about this folder. Pressing it again, or the shelf, is about all of them.</summary>
    void PickFolder(string? key)
    {
        if (busy || !TimeReady) return;
        key = key == picked ? null : key;
        if (key == picked) return;
        picked = key; askingTime = false; trip = null;
        _ = Reveal();
    }

    async Task Reveal(string? said = null)
    {
        if (!TimeOpen || busy || stops.Length == 0) return;
        int turn = ++timeTurn;
        var stop = stops[Math.Clamp((int)timeLamp!.Value, 0, stops.Length - 1)];
        try
        {
            var seen = await Task.Run(() => Glance(stop.To));
            if (turn != timeTurn || !TimeOpen) return;
            // Without a past, the design that is on the table waits for its turn.
            var chosen = seen.Things.FirstOrDefault(t => t.Key == picked);
            (picked, pickedName) = (chosen?.Key, chosen?.Name);
            NameStop(stop);
            if (chosen != null) seen = new([.. seen.Things.Select(t => t with { Bright = t == chosen, Picked = t == chosen })], seen.Trip with { Folders = [.. seen.Trip.Folders.Where(f => f.Identity == chosen.Key)] });
            desk!.Show(stops.Length > 2 ? seen.Things : [new("next", "", Painter.Draw(D, 256))]);
            trip = seen.Trip;
            Offer(stop, seen, said);
        }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            if (turn == timeTurn) timeWords.Text = vm.Language.Friendly(ex);
        }
        if (turn == timeTurn) TimeReady = true;
    }

    Glimpse Glance(DateTimeOffset to)
    {
        var m = machine;
        var looks = m.FoldersAt(to);
        var plan = m.Plan(to);
        // What would change is bright, and the rest steps back. When nothing would, there is nothing to tell apart.
        var going = plan.Folders.Where(f => f.Possible).Select(f => f.Identity).ToHashSet(StringComparer.Ordinal);
        bool same = to == TimeMachine.Now || going.Count == 0;
        var things = looks.OrderBy(l => l.Folder, StringComparer.CurrentCultureIgnoreCase).Take(Desk.Most).Select(l => new DeskThing(l.Identity, NameOf(l.Identity, l.Folder),
            (l.Entry is { Cleared: false } entry ? PictureOf(entry) : null) ?? Bare(), same || going.Contains(l.Identity), places.GetValueOrDefault(l.Identity, l.Folder))).ToArray();
        return new(things, plan);
    }

    string NameOf(FolderStep step) => NameOf(step.Identity, step.Folder);
    string NameOf(string identity, string folder) { folder = places.GetValueOrDefault(identity, folder); return System.IO.Path.GetFileName(folder) is { Length: > 0 } name ? name : folder; }
    // One that cannot be read now, as on a drive that is not connected, is looked for again the next time.
    BitmapSource? PictureOf(Entry entry)
    {
        if (timePictures.TryGetValue(entry.IconHash, out var known)) return known;
        return Picture(machine.IconOf(entry)) is { } made ? timePictures.GetOrAdd(entry.IconHash, made) : null;
    }

    // The plain folder of this Windows. The folder of the history never has an icon of its own.
    BitmapSource? Bare() => timePictures.GetOrAdd("bare", _ => ReadShellIcon(vm.Engine.History.Root));

    static BitmapSource? Picture(byte[]? icon)
    {
        if (icon == null) return null;
        try
        {
            using var stream = new MemoryStream(icon);
            var frame = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(f => Math.Abs(f.PixelWidth - 128)).First();
            frame.Freeze();
            return frame;
        }
        catch (Exception ex) when (ex is NotSupportedException or IOException or FileFormatException) { return null; }
    }

    void Offer(Stop stop, Glimpse seen, string? said)
    {
        timeActions.Clear();
        var t = seen.Trip;
        int going = t.Folders.Count(f => f.Possible);
        var words = new List<string>();
        if (said != null) words.Add(said);
        if (stops.Length <= 2) words.Add(L("Aquí verás tus cambios.", "Your changes will be here.", "你的更改会显示在这里。"));
        // Which ones they are is seen on the shelf.
        else if (going > 0 && picked == null) words.Add(going == 1 ? L("Cambia 1 carpeta.", "1 folder changes.", "将更改 1 个文件夹。") : L($"Cambian {going} carpetas.", $"{going} folders change.", $"将更改 {going} 个文件夹。"));
        void Cannot(FolderMove why, string one, string many)
        {
            var those = t.Folders.Where(f => f.Move == why).ToArray();
            if (those.Length > 0) words.Add(those.Length == 1 ? NameOf(those[0]) + L(": ", ": ", "：") + one : L($"{those.Length} carpetas ", $"{those.Length} folders ", $"{those.Length} 个文件夹") + many);
        }
        Cannot(FolderMove.Changed, L("la ha cambiado otro programa.", "changed by another program.", "已被其他程序更改。"), L("cambiadas por otro programa.", "changed by another program.", "已被其他程序更改。"));
        Cannot(FolderMove.NotFound, L("ya no está.", "no longer there.", "已不存在。"), L("ya no están.", "no longer there.", "已不存在。"));
        Cannot(FolderMove.IconLost, L("su icono de entonces se perdió.", "its icon from then is lost.", "当时的图标已丢失。"), L("sin su icono de entonces.", "without their icon from then.", "当时的图标已丢失。"));
        void Say(string text) { timeWords.Text = text; timeWords.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        Say(string.Join(" ", words));
        string[] names = [.. t.Folders.Where(f => f.Possible).Select(NameOf).Order(StringComparer.CurrentCultureIgnoreCase)];
        AutomationProperties.SetHelpText(timeWords, string.Join(", ", names));
        // The way out is in sight from the first moment, without looking for the end of the line.
        if (stop.To == TimeMachine.Now && stops.Length > 2) timeActions.Children.Add(SideButton(picked != null ? L("Como al principio…", "As at the beginning…", "恢复最初样子…") : L("Dejarlo todo como antes…", "Leave it all as before…", "全部恢复原样…"), "TimeOrigin", () => { timeLamp!.Value = 0; timeLamp.Focus(); }));
        if (stops.Length <= 2) timeActions.Children.Add(SideButton(Pages[2], "TimeLibrary", () => Navigate(2)));
        if (going == 0) return;
        if (askingTime)
        {
            Say(picked != null ? L($"¿Devolver «{pickedName}» a este momento?", $"Take “{pickedName}” back to this moment?", $"将“{pickedName}”恢复到此刻？")
                : going == 1 ? L("¿Devolver 1 carpeta a este momento?", "Take 1 folder back to this moment?", "将 1 个文件夹恢复到此刻？")
                : L($"¿Devolver {going} carpetas a este momento?", $"Take {going} folders back to this moment?", $"将 {going} 个文件夹恢复到此刻？"));
            var no = SideButton(L("Cancelar", "Cancel", "取消"), "TimeCancel", () => { askingTime = false; Offer(stop, seen, null); timeActions.Main?.Focus(); });
            timeActions.Children.Add(no);
            var yes = GoButton(L("Sí, volver", "Yes, go back", "确定返回"), "TimeGo", () => _ = Travel());
            timeActions.Children.Add(yes); timeActions.Main = yes;
            no.Focus();
            return;
        }
        // It changes folders, so it is asked for twice, here as in the other pages.
        var go = GoButton(L("Volver aquí", "Go back here", "回到这里"), "TimeGo", () => { if (!ReferenceEquals(trip, t)) return; askingTime = true; Offer(stop, seen, null); });
        timeActions.Children.Add(go); timeActions.Main = go;
    }

    async Task Travel()
    {
        if (busy || trip is not { } going) return;
        var token = Begin(L("Volviendo…", "Going back…", "正在返回…"), out var bar);
        TimeReady = false;
        string said;
        try
        {
            var arrival = await machine.Go(going, new Progress<ProgressInfo>(p => { bar.IsIndeterminate = false; bar.Maximum = Math.Max(1, p.Count); bar.Value = p.Done; }), token);
            // One answer for each folder, in the same order.
            var bad = arrival.Folders.Zip(going.Folders).Where(f => f.First.Error != null).Select(f => (NameOf(f.Second), f.First.Error!)).ToArray();
            said = bad.Length > 0
                ? (bad.Length == 1 ? L("Hecho, menos una carpeta.", "Done, except for one folder.", "已完成，但有 1 个文件夹除外。") : L($"Hecho, menos {bad.Length} carpetas.", $"Done, except for {bad.Length} folders.", $"已完成，但有 {bad.Length} 个文件夹除外。"))
                    + " " + string.Join(" ", bad.Take(3).Select(b => $"{b.Item1}: {vm.Language.Error(b.Item2)}"))
                : token.IsCancellationRequested ? L("Has parado. Lo que falta sigue como estaba.", "You stopped. What was left is still as it was.", "已停止，其余保持原样。")
                : L("Hecho.", "Done.", "完成。");
        }
        catch (Exception ex) { vm.Engine.History.Log(ex); said = vm.Language.Friendly(ex); }
        finally { End(); }
        // Windows may still be repainting its folders. The pictures here come from the history.
        if (TimeOpen) await LoadTime(int.MaxValue, said);
    }

#if !AVALONIA
    static Style? timeStyle;
#endif
    // A slider for the keyboard and the screen reader. What is seen, and the mouse, belong to the line behind it.
#if AVALONIA
    static Style TimeStyle() => (Style)App.Current!.Resources["SceneSlider"]!;
#else
    static Style TimeStyle() => timeStyle ??= (Style)System.Windows.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Slider">
         <Setter Property="Cursor" Value="Hand"/><Setter Property="Focusable" Value="True"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
         <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Slider"><Grid Background="Transparent"/></ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
#endif
}
