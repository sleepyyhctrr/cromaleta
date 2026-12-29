using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using Studio.Art;
using Studio.Core;
using Shape = Studio.Art.Shape;

namespace Studio.App;

/// <summary>The third way of the page: the rings of a folder. Each file counts once, in the time of its last change, so an old ring is what has stayed
/// as it was since then. The folder is only read; its icon changes when it is asked for, and comes back exactly.</summary>
internal partial class MainWindow
{
    /// <summary>What was read of a folder. Without a target it can be looked at, but not changed, and it says why.</summary>
    sealed record RingLife(string Folder, FolderStory Story, RingData Data, KnownFolder? Target, string? Trouble)
    {
        internal string Name => System.IO.Path.GetFileName(Folder.TrimEnd('\\')) is { Length: > 0 } name ? name : Folder;
    }

    RingLife? ringLife;
    int ringAt = -1, ringSeen = -1;
    bool askingRings, readingRings, sprouting;
    Slider? ringLamp;
    Canvas ringCore = new(), ringMarks = new();
    TextBlock ringTitle = new(), ringUnder = new();
    RingBoard? ringBoard;
    // The clean cut, without what is stuck on the folder: the core comes from it, whatever the folder is going to wear.
    (RingCut Cut, BitmapSource Wood)? ringWood;
    internal int RingCount => ringLife?.Story.Periods.Count ?? 0;
    internal int RingAt => ringSeen;

    void LeaveRings() { var board = ringBoard; ringBoard = null; ringLamp = null; ringSeen = -1; readingRings = false; board?.Rest(); }

    void BuildRings()
    {
        imageActions.Children.Add(HeadAction(I("\uE8B5", 16, "Muted"), L("Abrir", "Open", "打开"), L("Elegir una carpeta", "Choose a folder", "选择文件夹"), "RingsOpen", ChooseRingsDialog));
        askingRings = false;
        if (ringLife == null)
        {
            Invite(() => Rings.Dress(PlainFolder, RingSample).Design, L("Suelta una carpeta", "Drop a folder", "拖入一个文件夹"), L("Elegir…", "Choose…", "选择…"), "RingsChoose", ChooseRingsDialog, L("Poner en la carpeta", "Put it on the folder", "应用到文件夹"));
            ImageTitle(L("De una carpeta", "From a folder", "来自文件夹"));
            imageBody.Children.Add(Said(L("Una carpeta crece por anillos, como un árbol. Solo se miran las fechas de sus archivos.", "A folder grows in rings, like a tree. Only the dates of its files are looked at.", "文件夹像树一样，一圈圈地生长。只读取文件的日期。")));
            return;
        }
        ShowRings();
    }

    // The one of the invitation is nobody's.
    static RingData RingSample => new([.. new[] { 6, 14, 9, 22, 12, 30, 18 }.Select(n => new RingPeriod(n, n * 40_000L))], 4_400_000, 111, TimeSpan.FromDays(3), RingPeriodScale.Years);

    void ChooseRingsDialog()
    {
        var dialog = new OpenFolderDialog { Title = L("Elige una carpeta", "Choose a folder", "选择文件夹") };
        if (dialog.ShowDialog(this) == true) _ = ReadRings(dialog.FolderName);
    }

    /// <summary>While a folder is being read, escape leaves it.</summary>
    bool StopRings()
    {
        if (!readingRings) return false;
        ShowWay();
        return true;
    }

    // What has to be read when the folder is on the table again.
    string? ringsSaid;

    internal async Task ReadRings(string folder)
    {
        if (busy) return;
        var (turn, stop) = NewTurn();
        readingRings = true;
        imageButtons.Clear(); imageWords.Text = L("Leyendo…", "Reading…", "正在读取…");
        imageButtons.Children.Add(SideButton(L("Cancelar", "Cancel", "取消"), "RingsStop", () => StopRings()));
        try
        {
            var life = await Task.Run(() => LifeOf(folder, stop), stop);
            if (Late(turn)) return;
            readingRings = false;
            ringLife = life; ringWood = null; ringAt = -1; sprouting = true;
            ShowWay();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { vm.Engine.History.Log(ex); if (!Late(turn)) { readingRings = false; string said = vm.Language.Friendly(ex); if (ringLife != null) ringsSaid = said; ShowWay(); imageWords.Text = said; if (ringLife == null) ImageReady = true; } }
    }

    RingLife LifeOf(string folder, CancellationToken stop)
    {
        folder = System.IO.Path.GetFullPath(folder);
        var story = FolderStory.Read(folder, stop);
        var data = new RingData([.. story.Periods.Select(p => new RingPeriod(p.Files, p.Bytes))], story.Bytes, story.Files, story.Last is { } last ? DateTimeOffset.UtcNow - last : default,
            story.Scale switch { RingScale.Days => RingPeriodScale.Days, RingScale.Weeks => RingPeriodScale.Weeks, RingScale.Months => RingPeriodScale.Months, _ => RingPeriodScale.Years }, story.Complete);
        // It may be a place that nobody may change, or have an icon that cannot be made again here. It can still be looked at.
        var (target, trouble) = TargetOf(folder);
        return new(folder, story, data, target, trouble);
    }

    const string StrangeIcon = "strange";
    (KnownFolder? Target, string? Trouble) TargetOf(string folder)
    {
        try
        {
            if (FolderLooks.Choose(vm, [folder]).FirstOrDefault() is { } known) return (known, null);
            return (null, vm.Engine.Plan([folder], false).FirstOrDefault()?.Error ?? StrangeIcon);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { vm.Engine.History.Log(ex); return (null, ex.Message); }
    }

    const string RingMade = "Rings";
    static Design PlainFolder => Catalog.All[0] with { Shape = Shape.Soft, Positions = [new(Visible: false), new(), new(), new()] };
    static Design WithoutPicture(Design d) => d with { Image = null, CoverArt = false, FullImage = false };

    /// <summary>The only place where a design gets its rings. One that already has a picture of its owner is not covered: it says so and stays.</summary>
    internal static (Design Design, bool Applied) DressRings(Design own, RingData data)
    {
        // Rings that were put here before are not a picture of anybody. They grow.
        if (own.Collection == RingMade && own.CoverArt) own = WithoutPicture(own);
        var dressed = Rings.Dress(own, data);
        return dressed.Applied ? (dressed.Design with { Name = "Anillos", English = "Growth rings", Collection = RingMade }, true) : (own, false);
    }

    /// <summary>The design that would be put, and why not when it cannot be.</summary>
    (Design Design, RingCut? Cut, string? Why) RingDesign(RingLife life)
    {
        var own = life.Target?.Own ?? PlainFolder;
        string? why = life.Target != null ? null : life.Trouble == StrangeIcon ? L("Tiene un icono que aquí no se sabe rehacer. Puedes mirarla, no cambiarla.", "It has an icon that cannot be made again here. You can look at it, not change it.", "它的图标无法在此重制，只能查看，不能更改。") : vm.Language.Error(life.Trouble);
        if (life.Story.Files == 0) why ??= life.Story.Complete ? L("Está vacía.", "It is empty.", "这是空文件夹。") : L("Una parte no se ha podido leer.", "A part could not be read.", "有一部分无法读取。");
        // Without a date that can be believed there is nothing to tell, and rings are not made up.
        if (life.Story.Periods.Count == 0) return (own, null, why ?? L("Las fechas de sus archivos no dicen nada.", "The dates of its files tell nothing.", "其中文件的日期没有可用信息。"));
        var (rings, applied) = DressRings(own, life.Data);
        if (!applied) (rings, why) = (DressRings(WithoutPicture(own), life.Data).Design, why ?? L("Ya lleva una foto, y los anillos la taparían.", "It already has a picture, and the rings would cover it.", "已有图片，年轮会把它盖住。"));
        return (rings, Rings.Cut(life.Data, own), why);
    }

    string Weighed(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(0, bytes); int unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return (unit == 0 || value >= 100 ? value.ToString("0", CultureOf()) : value.ToString("0.#", CultureOf())) + " " + units[unit];
    }

    // ---- The cut

    /// <summary>The folder as large as it fits. It can grow from its pith until it is a folder, and light one of its rings. All of it is clips over one picture.</summary>
    sealed class RingBoard : Viewbox
    {
        readonly Image whole = new() { Width = 256, Height = 256 }, back = new() { Width = 256, Height = 256, Visibility = Visibility.Collapsed }, before = new() { Width = 256, Height = 256, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        readonly VectorPath shade = new() { Fill = Painter.Solid(Color.FromRgb(34, 16, 7), .66), IsHitTestVisible = false, Opacity = 0 }, rim = new() { Stroke = Painter.Solid(Color.FromRgb(255, 246, 230), .92), StrokeThickness = .9, IsHitTestVisible = false, Opacity = 0 },
            skin = new() { StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        readonly TranslateTransform rise = new();
        readonly Grid board;
        RingCut? cut; Stopwatch? clock; double lasts; Action<int>? passing; Action? done;
        internal RingBoard()
        {
            AutomationProperties.SetAutomationId(whole, "RingArt");
            back.RenderTransform = rise;
            board = new Grid { Width = 256, Height = 256, Background = Brushes.Transparent, Children = { back, whole, before, skin, shade, rim } };
            Child = board; Stretch = Stretch.Uniform;
            Unloaded += (_, _) => Rest();
        }
        internal Image Art => whole;
        internal bool Growing => clock != null;
        internal int Under(MouseEventArgs e) => cut?.At(e.GetPosition(board)) ?? -1;

        internal void Show(BitmapSource picture, RingCut? now)
        {
            Rest(); Light(-1);
            if (whole.Source is { } old && !ReferenceEquals(old, picture)) Motion.Blend(before, old);
            whole.Source = back.Source = picture; cut = now;
        }

        /// <summary>The rest of the cut steps into the shade, and the ring stays in the light.</summary>
        internal void Light(int ring)
        {
            if (cut == null || ring < 0) { Motion.Fade(shade, 0, 180); Motion.Fade(rim, 0, 180); return; }
            var (outer, inner) = (cut.Contour(cut.Ends[ring]), ring == 0 ? null : cut.Contour(cut.Ends[ring - 1]));
            var dark = new GeometryGroup { FillRule = FillRule.EvenOdd, Children = { cut.Contour(1), outer } }; if (inner != null) dark.Children.Add(inner);
            var edge = new GeometryGroup { Children = { outer } }; if (inner != null) edge.Children.Add(inner);
            shade.Data = dark; rim.Data = edge;
            Motion.Fade(shade, 1, 140); Motion.Fade(rim, 1, 140);
        }

        /// <summary>Every period takes the same time, so the tree runs when there was work and waits when there was none. At the end, what is behind rises and it is a folder.</summary>
        internal void Grow(Action<int> through, Action then)
        {
            if (cut == null) { then(); return; }
            Rest();
            (passing, done, lasts) = (through, then, Math.Clamp(cut.Ends.Count * 95, 1000, 2100));
            var around = Geometry.Combine(new RectangleGeometry(new(-20, -20, 296, 296)), cut.Contour(1), GeometryCombineMode.Exclude, null); around.Freeze();
            back.Clip = around; back.Visibility = Visibility.Visible; back.Opacity = 0; rise.Y = 30;
            skin.Stroke = Painter.Solid(Color.FromRgb(112, 72, 42)); skin.Visibility = Visibility.Visible;
            clock = Stopwatch.StartNew();
            CompositionTarget.Rendering += Frame;
            Frame(null, EventArgs.Empty);
        }

        void Frame(object? sender, EventArgs e)
        {
            if (clock == null || cut == null) return;
            double t = clock.Elapsed.TotalMilliseconds / lasts; int n = cut.Ends.Count;
            if (t >= 1.16) { Rest(); return; }
            double way = Math.Min(1, t) * n; int ring = Math.Min(n - 1, (int)way); double f = Math.Min(1, way - ring); f = f * f * (3 - 2 * f);
            double from = ring == 0 ? .02 : cut.Ends[ring - 1];
            var shape = cut.Contour(from + (cut.Ends[ring] - from) * f);
            whole.Clip = shape; skin.Data = shape; skin.Opacity = Math.Clamp((1.02 - t) * 12, 0, 1);
            double up = Math.Clamp((t - .9) / .26, 0, 1); up = 1 - Math.Pow(1 - up, 3);
            back.Opacity = Math.Min(1, up * 1.6); rise.Y = 30 * (1 - up);
            if (t < 1) passing?.Invoke(ring);
        }

        /// <summary>Whole and still.</summary>
        internal void Rest()
        {
            if (clock == null) return;
            CompositionTarget.Rendering -= Frame; clock = null;
            whole.Clip = null; back.Visibility = skin.Visibility = Visibility.Collapsed;
            var then = done; passing = null; done = null; then?.Invoke();
        }
    }

    void ShowRings()
    {
        var life = ringLife!;
        var board = ringBoard = new RingBoard();
        board.MouseMove += (_, e) => { if (board.Growing) return; int at = board.Under(e); if (at != ringSeen) LookAtRing(at, true); };
        board.MouseLeave += (_, _) => { if (!board.Growing) LookAtRing(ringAt, true); };
        board.MouseLeftButtonDown += (_, e) => { if (board.Under(e) is >= 0 and var at && ringLamp != null) { ringLamp.Focus(); ringLamp.Value = at; LookAtRing(at); } };
        ringTitle = T("", 19, "Text", true); ringUnder = T("", 13, "Muted"); ringTitle.HorizontalAlignment = ringUnder.HorizontalAlignment = HorizontalAlignment.Center; ringUnder.TextTrimming = TextTrimming.None;
        AutomationProperties.SetAutomationId(ringTitle, "RingTitle"); AutomationProperties.SetAutomationId(ringUnder, "RingUnder"); AutomationProperties.SetLiveSetting(ringUnder, AutomationLiveSetting.Polite);
        var words = new StackPanel { Height = 48, Children = { ringTitle, Gap(ringUnder, 0, 2) } };
        Grid.SetRow(words, 1);
        imageHost.Children.Add(new Grid { RowDefinitions = { new(), new() { Height = GridLength.Auto }, new() { Height = new(74) } }, Children = { Gap(board, 24, 8, 24, 2), words } });
        string files = life.Story.Files.ToString("N0", CultureOf());
        var grow = Key("\uE768", L("Verla crecer", "Watch it grow", "看它生长"), GrowRings); AutomationProperties.SetAutomationId(grow, "RingsGrow");
        ImageTitle(life.Name, (life.Story.Files == 1 ? L("1 archivo", "1 file", "1 个文件") : L($"{files} archivos", $"{files} files", $"{files} 个文件")) + " · " + Weighed(life.Story.Bytes), Motion.Enabled && life.Story.Periods.Count > 0 ? grow : null).ToolTip = life.Folder;
        RingStrip(); RingChoices(); LookAtRing(ringAt, true);
        _ = DrawRings();
    }

    void GrowRings()
    {
        if (ringBoard is not { } board) return;
        board.Light(-1); ringSeen = -1;
        board.Grow(at => { if (at != ringSeen) { ringSeen = at; ringTitle.Text = Period(at); ringUnder.Text = RingFiles(at); MarkRing(at); } }, () => { if (ReferenceEquals(ringBoard, board)) LookAtRing(ringAt, true); });
    }

    async Task DrawRings()
    {
        var (turn, stop) = NewTurn();
        askingRings = false;
        var life = ringLife!; int size = StudioResolution;
        try
        {
            var known = ringWood;
            var (made, cut, why, art, wood) = await Task.Run(() =>
            {
                var (d, c, w) = RingDesign(life); stop.ThrowIfCancellationRequested();
                var picture = Painter.Draw(d, size); stop.ThrowIfCancellationRequested();
                if (known == null && life.Story.Periods.Count > 0) { var own = WithoutPicture(life.Target?.Own ?? PlainFolder); known = (Rings.Cut(life.Data, own), Rings.Picture(life.Data, own, 512)); }
                return (d, c, w, picture, known);
            }, stop);
            if (Late(turn) || ringBoard is not { } board) return;
            ringWood = wood; board.Show(art, cut); DrawCore();
            AutomationProperties.SetName(board.Art, life.Name + ". " + L("Anillos", "Rings", "年轮"));
            RingsOffer(made, why);
            if (ringsSaid != null) { imageWords.Text = ringsSaid; ringsSaid = null; }
            ImageReady = true;
            bool first = sprouting; sprouting = false;
            if (first && Motion.Enabled) GrowRings(); else LookAtRing(ringAt, true);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { vm.Engine.History.Log(ex); if (!Late(turn)) { imageWords.Text = vm.Language.Friendly(ex); ImageReady = true; } }
    }

    // ---- Walking along them

    const double CoreTop = 5, CoreTall = 34;

    /// <summary>Under the cut, the core that a forester would take from it: every period in a line, all with the same room, so that the quiet ones can be pointed at too.</summary>
    void RingStrip()
    {
        int count = ringLife!.Story.Periods.Count;
        ringCore = new Canvas { IsHitTestVisible = false }; ringMarks = new Canvas { IsHitTestVisible = false };
        var lamp = ringLamp = new Slider { Style = LampStyle(), Minimum = 0, Maximum = Math.Max(0, count - 1), IsSnapToTickEnabled = true, TickFrequency = 1, SmallChange = 1, LargeChange = 1, IsEnabled = count > 0, Value = Math.Max(0, ringAt < 0 ? count - 1 : ringAt) };
        AutomationProperties.SetAutomationId(lamp, "RingLamp"); AutomationProperties.SetName(lamp, L("Anillo", "Ring", "年轮"));
        lamp.ValueChanged += (_, _) => LookAtRing((int)lamp.Value);
        // The keyboard comes in by the last one, which is now.
        lamp.GotKeyboardFocus += (_, _) => { if (ringAt < 0) LookAtRing((int)lamp.Value); else MarkRing(ringSeen); };
        lamp.LostKeyboardFocus += (_, _) => MarkRing(ringSeen);
        int At(MouseEventArgs e) => count == 0 ? -1 : Math.Clamp((int)(e.GetPosition(ringCore).X / Math.Max(1, ringCore.ActualWidth) * count), 0, count - 1);
        lamp.PreviewMouseMove += (_, e) => { if (ringBoard is { Growing: false } && At(e) is var at && at != ringSeen) LookAtRing(at, true); };
        lamp.MouseLeave += (_, _) => { if (ringBoard is { Growing: false }) LookAtRing(ringAt, true); };
        lamp.PreviewMouseLeftButtonDown += (_, e) => { ringBoard?.Rest(); lamp.Focus(); lamp.Value = Math.Max(0, At(e)); LookAtRing(At(e)); e.Handled = true; };
        ringCore.SizeChanged += (_, _) => DrawCore();
        imageStrip.Children.Add(ringCore); imageStrip.Children.Add(ringMarks); imageStrip.Children.Add(lamp);
    }

#if !AVALONIA
    static Style? lampStyle;
#endif
    // A slider for the keyboard and the screen reader. What is seen, and the mouse, belong to the wood behind it.
#if AVALONIA
    static Style LampStyle() => (Style)App.Current!.Resources["SceneSlider"]!;
#else
    static Style LampStyle() => lampStyle ??= (Style)System.Windows.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Slider">
         <Setter Property="Cursor" Value="Hand"/><Setter Property="Focusable" Value="True"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
         <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Slider"><Grid Background="Transparent"/></ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
#endif

    async void DrawCore()
    {
        var place = ringCore; double wide = place.ActualWidth;
        if (ringWood is not { } wood || wide < 60) return;
        double scale = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        BitmapSource core;
        try { core = await Task.Run(() => CoreOf(wood.Cut, wood.Wood, (int)Math.Round(wide * scale), (int)Math.Round(CoreTall * scale))); }
        catch (Exception ex) { vm.Engine.History.Log(ex); return; }
        // Another folder, or another width, may have come meanwhile.
        if (!ReferenceEquals(place, ringCore) || place.ActualWidth != wide || !ReferenceEquals(ringWood?.Wood, wood.Wood)) return;
        ringCore.Children.Clear();
        ringCore.Children.Add(new Image { Source = core, Width = wide, Height = CoreTall, Stretch = Stretch.Fill, Clip = new RectangleGeometry(new(0, 0, wide, CoreTall), 8, 8) }.At(0, CoreTop));
        MarkRing(ringSeen);
    }

    // It is taken from the very cut, from the pith to the bark, with each ring stretched to the same length.
    static BitmapSource CoreOf(RingCut cut, BitmapSource art, int width, int height)
    {
        var from = new FormatConvertedBitmap(art, PixelFormats.Bgra32, null, 0); int side = from.PixelWidth;
        var wood = new byte[side * side * 4]; from.CopyPixels(wood, side * 4, 0);
        var pixels = new byte[width * height * 4]; int count = cut.Ends.Count;
        for (int x = 0; x < width; x++)
        {
            double way = (x + .5) / width * count; int ring = Math.Min(count - 1, (int)way); double start = ring == 0 ? .03 : cut.Ends[ring - 1], at = start + (cut.Ends[ring] - start) * (way - ring);
            for (int y = 0; y < height; y++)
            {
                var p = cut.On(Math.Min(at, .955), -.10 + .20 * y / height);
                double sx = Math.Clamp(p.X / 256 * side - .5, 0, side - 1.001), sy = Math.Clamp(p.Y / 256 * side - .5, 0, side - 1.001); int ix = (int)sx, iy = (int)sy; double fx = sx - ix, fy = sy - iy;
                int a = (iy * side + ix) * 4, b = a + side * 4, o = (y * width + x) * 4;
                // A little of the round of a stick.
                double round = 1 - .34 * Math.Pow(Math.Abs(2.0 * y / height - .82), 3);
                for (int c = 0; c < 3; c++) pixels[o + c] = (byte)Math.Clamp(((wood[a + c] * (1 - fx) + wood[a + 4 + c] * fx) * (1 - fy) + (wood[b + c] * (1 - fx) + wood[b + 4 + c] * fx) * fy) * round, 0, 255);
                pixels[o + 3] = 255;
            }
        }
        var core = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4); core.Freeze();
        return core;
    }

    /// <summary>Where it is in the line, with its name under it and the two ends of the story.</summary>
    void MarkRing(int at)
    {
        ringMarks.Children.Clear();
        int count = RingCount; double wide = ringCore.ActualWidth;
        if (count == 0 || wide < 60) return;
        double one = wide / count;
        TextBlock Label(string text, double middle, bool on)
        {
            var label = T(text, 12, on ? "Text" : "Muted", on); label.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            return label.At(Math.Round(Math.Clamp(middle - label.DesiredSize.Width / 2, 0, wide - label.DesiredSize.Width)), CoreTop + CoreTall + 7);
        }
        var chosen = at < 0 ? null : Label(Period(at, true), (at + .5) * one, true);
        foreach (var (i, middle) in count == 1 ? [(0, wide / 2)] : new[] { (0, one / 2), (count - 1, wide - one / 2) })
        {
            if (i == at) continue;
            var end = Label(Period(i, true), i == 0 ? 0 : wide, false);
            if (chosen == null || Canvas.GetLeft(end) + end.DesiredSize.Width + 12 < Canvas.GetLeft(chosen) || Canvas.GetLeft(end) > Canvas.GetLeft(chosen) + chosen.DesiredSize.Width + 12) ringMarks.Children.Add(end);
        }
        if (chosen == null) return;
        ringMarks.Children.Add(chosen);
        // Whoever comes with the keyboard sees where it is.
        if (ringLamp is { IsKeyboardFocused: true } && Platform.Desktop.UsingKeyboard)
            ringMarks.Children.Add(new Rectangle { Width = Math.Max(6, Math.Round(one)) + 10, Height = CoreTall + 10, RadiusX = 10, RadiusY = 10, Stroke = C("Text"), StrokeThickness = 1 }.At(Math.Round(at * one) - 5, CoreTop - 5));
        ringMarks.Children.Add(new Rectangle { Width = Math.Max(6, Math.Round(one)) + 4, Height = CoreTall + 4, RadiusX = 7, RadiusY = 7, Stroke = C("Accent"), StrokeThickness = 2 }.At(Math.Round(at * one) - 2, CoreTop - 2));
    }

    /// <summary>The name of a period. The dates of a story are counted in universal time, and are told as they were counted.</summary>
    string Period(int at, bool brief = false)
    {
        var story = ringLife!.Story; var (from, to) = (story.Periods[at].Start.UtcDateTime, story.Periods[at].End.UtcDateTime.AddDays(-1));
        var culture = CultureOf(); bool chinese = vm.Language is UiLanguage.SimplifiedChinese or UiLanguage.TraditionalChinese or UiLanguage.Japanese, spanish = vm.Language == UiLanguage.Spanish, now = at == story.Periods.Count - 1;
        if (now) return story.Scale switch { RingScale.Days => L("Hoy", "Today", "今天"), RingScale.Weeks => L("Esta semana", "This week", "本周"), RingScale.Months => L("Este mes", "This month", "本月"), _ => from.Year == to.Year ? L("Este año", "This year", "今年") : $"{from.Year}–{to.Year}" };
        string day = from.ToString(chinese ? "yyyy年M月d日" : spanish ? "d 'de' MMMM 'de' yyyy" : "d MMMM yyyy", culture), dayBrief = from.ToString(chinese ? "M月d日" : "d MMM", culture);
        string text = story.Scale switch
        {
            RingScale.Days => brief ? dayBrief : day,
            RingScale.Weeks => brief ? dayBrief : L($"Semana del {day}", $"Week of {day}", $"{day}起的一周"),
            RingScale.Months => from.ToString(chinese ? "yyyy年M月" : brief ? "MMM yyyy" : spanish ? "MMMM 'de' yyyy" : "MMMM yyyy", culture),
            _ => from.Year == to.Year ? from.Year.ToString(CultureInfo.InvariantCulture) : $"{from.Year}–{to.Year}"
        };
        return char.ToUpper(text[0], culture) + text[1..];
    }

    /// <summary>How many files were touched for the last time then. Nothing is said of what was there and changed later: their dates do not tell it.</summary>
    string RingFiles(int at)
    {
        int n = ringLife!.Story.Periods[at].Files; bool now = at == ringLife.Story.Periods.Count - 1;
        if (n == 0) return now ? L("Todavía nada", "Nothing yet", "还没有改动") : L("No queda nada de entonces", "Nothing is left from then", "没有留下当时的文件");
        string many = n.ToString("N0", CultureOf());
        return now ? (n == 1 ? L("1 archivo ha cambiado", "1 file has changed", "1 个文件有改动") : L($"{many} archivos han cambiado", $"{many} files have changed", $"{many} 个文件有改动"))
            : n == 1 ? L("1 archivo sigue como entonces", "1 file is still as it was", "1 个文件至今未变") : L($"{many} archivos siguen como entonces", $"{many} files are still as they were", $"{many} 个文件至今未变");
    }

    /// <param name="passing">Only the mouse is there. When it leaves, the chosen one comes back.</param>
    internal void LookAtRing(int at, bool passing = false)
    {
        if (ringLife is not { } life) return;
        int count = life.Story.Periods.Count;
        if (at >= count) at = count - 1;
        if (!passing) { ringBoard?.Rest(); ringAt = at; }
        ringSeen = at;
        ringBoard?.Light(at); MarkRing(at);
        if (at < 0)
        {
            ringTitle.Text = count == 0 ? L("Todavía sin anillos", "No rings yet", "还没有年轮") : "";
            ringUnder.Text = count == 0 ? "" : L("Cada anillo es lo que no ha cambiado desde entonces.", "Each ring is what has not changed since then.", "每一圈都是从那时起未再改动的文件。");
            return;
        }
        ringTitle.Text = Period(at); ringUnder.Text = RingFiles(at);
        if (ringLamp != null) AutomationProperties.SetHelpText(ringLamp, ringTitle.Text + ". " + ringUnder.Text);
        if (!passing && ringUnder.IsLoaded) Appearance.Announce(ringUnder);
    }

    void RingChoices()
    {
        imageBody.Children.Clear();
        var life = ringLife!;
        if (!life.Story.Complete) imageBody.Children.Add(Said(life.Story.Files >= FolderStory.DefaultFileLimit ? L("Se han contado los primeros 20.000 archivos.", "The first 20,000 files have been counted.", "已统计前 20,000 个文件。") : L("Una parte no se ha podido leer.", "A part could not be read.", "有一部分无法读取。"), 12));
    }

    void RingsOffer(Design made, string? why)
    {
        imageButtons.Clear();
        imageWords.Text = why ?? (askingRings ? L($"Cambiará el icono de «{ringLife!.Name}». El de ahora queda guardado y podrás volver.", $"This changes the icon of “{ringLife!.Name}”. The current one is kept, and you can go back.", $"将更改“{ringLife!.Name}”的图标。当前图标会保留，可随时恢复。") : "");
        if (askingRings) imageButtons.Children.Add(SideButton(L("Cancelar", "Cancel", "取消"), "RingsCancel", () => { askingRings = false; RingsOffer(made, why); imageButtons.Main?.Focus(); }));
        OfferImage(askingRings ? L("Sí, ponerlo", "Yes, put it", "确定应用") : L("Poner en la carpeta", "Put it on the folder", "应用到文件夹"), "RingsGo", why ?? L("Sus archivos no se tocan.", "Its files are not touched.", "不会触碰其中的文件。"), why == null, () =>
        {
            if (askingRings) { _ = PutRings(made); return; }
            askingRings = true; RingsOffer(made, why); imageButtons.Children[0].Focus();
        });
    }

    async Task PutRings(Design made)
    {
        if (busy || ringLife is not { Target: { } target } life) return;
        askingRings = false;
        var token = Begin(L("Poniendo el icono…", "Putting the icon…", "正在应用图标…"), out _);
        Outcome? done = null; string? trouble = null;
        try
        {
            var t = target.Target;
            var icon = await Task.Run(() => vm.Looks.Icon(made), token);
            done = (await vm.Engine.ApplyAsync([new(t.Folder, vm.Language.Title(made), icon, t.Revision, t.ManagedId, made.Positions[0].Visible ? made.Symbol : "")], null, token)).FirstOrDefault();
            await LookAgain(life);
        }
        catch (OperationCanceledException) { trouble = L("Has parado antes de cambiar nada.", "You stopped before anything changed.", "已停止，未做任何更改。"); }
        catch (Exception ex) { vm.Engine.History.Log(ex); trouble = vm.Language.Friendly(ex); }
        finally { End(); }
        if (!ImageOpen || way != Way.Rings || ringLife?.Folder != life.Folder) return;
        if (done?.Record is not { } record)
        {
            // It may be another folder by now: what can be done with it is looked at again.
            ringsSaid = trouble ?? vm.Language.Error(done?.Error) ?? L("Has parado antes de cambiar nada.", "You stopped before anything changed.", "已停止，未做任何更改。");
            await DrawRings();
            return;
        }
        imageButtons.Clear();
        imageWords.Text = L("Puesto. Tu carpeta ya cuenta su vida.", "Done. Your folder now tells its life.", "已应用。文件夹开始讲述它的故事。");
        var undo = SideButton(L("Devolver lo de antes", "Put it back", "恢复原状"), "RingsUndo", () => _ = TakeRingsOff(record.Id));
        imageButtons.Children.Add(undo); undo.Focus();
    }

    // What the folder is now, after it has been changed.
    async Task LookAgain(RingLife life)
    {
        var (target, trouble) = await Task.Run(() => TargetOf(life.Folder));
        if (ReferenceEquals(ringLife, life)) ringLife = life with { Target = target, Trouble = trouble };
    }

    async Task TakeRingsOff(Guid id)
    {
        if (busy || ringLife is not { } life) return;
        Begin(L("Devolviendo…", "Putting back…", "正在恢复…"), out _);
        string? trouble = null;
        try { await Task.Run(() => vm.Engine.Undo(id)); await LookAgain(life); }
        catch (Exception ex) { vm.Engine.History.Log(ex); trouble = vm.Language.Friendly(ex); }
        finally { End(); }
        if (!ImageOpen || way != Way.Rings || ringLife?.Folder != life.Folder) return;
        // What has been undone is not undone again while it is drawn.
        imageButtons.Clear();
        await DrawRings();
        if (ImageOpen && way == Way.Rings && !busy) imageWords.Text = trouble ?? L("Todo como estaba.", "Everything as it was.", "一切恢复原样。");
    }
}
