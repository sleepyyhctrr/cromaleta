using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Studio.Art;
using Studio.Core;
using Studio.Lumen;

namespace Studio.App;

/// <summary>The page «In your image»: three ways of making a folder without knowing how to design. Each starts from what is already yours: your words,
/// your taste or the life of a folder. It is laid out as its sisters, and nothing leaves it until it is asked for.</summary>
internal partial class MainWindow
{
    internal const int ImagePage = 9;
    internal enum Way { Phrase, Family, Rings }
    Way way;
    Grid imageHost = new(), imageStrip = new();
    StackPanel imageActions = new(), imageBody = new();
    Border imageHead = new(), imageDrop = new();
    TextBlock imageWords = new();
    FootButtons imageButtons = new();
    int imageTurn;
    CancellationTokenSource? imaging;
    internal bool ImageOpen => page == ImagePage;
    /// <summary>What was asked for last is already in sight.</summary>
    internal bool ImageReady { get; private set; }
    internal Way ChosenWay => way;

    static readonly string[] WayIcons =
    [
        "M3 7 H21 M3 12 H14 M3 17 H9 M18 12 V20 M15.5 12 H20.5 M15.5 20 H20.5",
        "M12 3 A2.6 2.6 0 1 0 12 8.2 A2.6 2.6 0 1 0 12 3 M6 15.8 A2.6 2.6 0 1 0 6 21 A2.6 2.6 0 1 0 6 15.8 M18 15.8 A2.6 2.6 0 1 0 18 21 A2.6 2.6 0 1 0 18 15.8 M12 8.2 V12 M6 15.8 V12 H18 V15.8",
        "M12 2.5 A9.5 9.5 0 1 0 12 21.5 A9.5 9.5 0 1 0 12 2.5 M11.4 6.6 A5.6 5.6 0 1 0 11.4 17.8 A5.6 5.6 0 1 0 11.4 6.6 M11 10.4 A2 2 0 1 0 11 14.4 A2 2 0 1 0 11 10.4"
    ];
    string WayName(Way of) => of switch { Way.Phrase => L("Frase", "Phrase", "一句话"), Way.Family => L("Familia", "Family", "家族"), _ => L("Anillos", "Rings", "年轮") };

    void BuildImage()
    {
        imageActions = H(); imageHost = new Grid(); imageStrip = new Grid { Height = 68 }; imageHead = new Border(); imageBody = Stack();
        imageWords = Words("ImageWords"); imageButtons = new();
        var ground = new Border { Background = Appearance.IsHighContrast ? C("Canvas") : Pattern(), CornerRadius = new(Desk.Round), BorderBrush = C("Line"), BorderThickness = new(Appearance.IsHighContrast ? 2 : 0) };
        // Where something is about to be dropped.
        imageDrop = new Border { CornerRadius = new(Desk.Round), BorderBrush = C("Accent"), BorderThickness = new(2), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var tools = H();
        foreach (var one in Enum.GetValues<Way>()) tools.Children.Add(DockPill(WayIcons[(int)one], WayName(one), "ImageWay", "Way-" + one, one == way, () => ChooseWay(one)));
        // One stop for the tab key, which comes in by the chosen one; the arrows go along them.
        KeyboardNavigation.SetTabNavigation(tools, KeyboardNavigationMode.Once); KeyboardNavigation.SetDirectionalNavigation(tools, KeyboardNavigationMode.Cycle);
        foreach (RadioButton pill in tools.Children) { pill.TabIndex = pill.IsChecked == true ? 0 : 1; pill.Checked += (_, _) => pill.TabIndex = 0; pill.Unchecked += (_, _) => pill.TabIndex = 1; }
        var dock = Box(tools, "Panel", 3, true, 16);
        dock.HorizontalAlignment = HorizontalAlignment.Center; dock.VerticalAlignment = VerticalAlignment.Bottom; dock.Margin = M(0, 0, 0, 18);
        var stage = new Grid { Children = { ground, imageHost, imageDrop, dock }, Background = Brushes.Transparent };
        var scene = Scene(imageActions, stage, imageStrip, Inspect(imageHead, Gap(imageBody, 9, 0, 9, 9), Foot(imageWords, imageButtons)));
        // The keyboard goes as the eye does: what is made, what else it could be, and what is known of it.
        KeyboardNavigation.SetTabNavigation(scene.Children[0], KeyboardNavigationMode.Local);
        foreach (var (part, order) in new (UIElement, int)[] { (imageActions, 1), (stage, 2), (imageStrip, 3) }) { KeyboardNavigation.SetTabNavigation(part, KeyboardNavigationMode.Local); KeyboardNavigation.SetTabIndex(part, order); }
        // A dropped folder opens its life in Rings.
        scene.Background = Brushes.Transparent; scene.AllowDrop = true;
        scene.DragEnter += (_, _) => imageDrop.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        scene.DragLeave += (_, e) => { var at = e.GetPosition(scene); if (at.X <= 0 || at.Y <= 0 || at.X >= scene.ActualWidth || at.Y >= scene.ActualHeight) imageDrop.Visibility = Visibility.Collapsed; };
        scene.Drop += (_, e) =>
        {
            imageDrop.Visibility = Visibility.Collapsed;
            if (busy || overlay.IsVisible || e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
            e.Handled = true; TakeIn(paths[0]);
        };
        center.Child = scene;
        leavePage = () => { imageTurn++; imaging?.Cancel(); shelving?.Cancel(); phraseTimer?.Stop(); LeaveRings(); };
        // The design on the table can change under the page: it is where the phrase and the family start from.
        refreshCanvas = () => { if (ImageOpen && !busy && way is Way.Phrase or Way.Family) ShowWay(); };
        ShowWay();
    }

    internal void ChooseWay(Way next)
    {
        if (busy) return;
        way = next;
        foreach (var pill in Pills()) if (AutomationProperties.GetAutomationId(pill) == "Way-" + next) pill.IsChecked = true;
        ShowWay();
        IEnumerable<RadioButton> Pills() => ((imageHost.Parent as Grid)?.Children[^1] as Border)?.Child is Panel panel ? panel.Children.OfType<RadioButton>() : [];
    }

    void ShowWay()
    {
        NewTurn(); shelving?.Cancel(); phraseTimer?.Stop(); LeaveRings();
        imageHost.Children.Clear(); imageStrip.Children.Clear(); imageBody.Children.Clear(); imageActions.Children.Clear(); imageButtons.Clear(); imageHead.Child = null; imageWords.Text = "";
        switch (way) { case Way.Phrase: BuildPhrase(); break; case Way.Family: BuildFamily(); break; default: BuildRings(); break; }
        Motion.Enter(imageHost, 3);
    }

    /// <summary>What was being made is no longer wanted.</summary>
    (int Turn, CancellationToken Stop) NewTurn()
    {
        imaging?.Cancel(); imaging = new();
        ImageReady = false;
        return (++imageTurn, imaging.Token);
    }
    // After any wait: somebody may have left, asked for another thing or started to change folders.
    bool Late(int turn) => turn != imageTurn || !ImageOpen || busy;

    internal void TakeIn(string path)
    {
        if (busy || !Directory.Exists(path)) return;
        ChooseWay(Way.Rings); _ = ReadRings(path);
    }

    /// <summary>The title of the inspector and, under it, what goes with it.</summary>
    TextBlock ImageTitle(string text, string? under = null, UIElement? side = null)
    {
        var title = T(text, 21, "Text", true); title.ToolTip = text;
        AutomationProperties.SetAutomationId(title, "ImageTitle"); AutomationProperties.SetLiveSetting(title, AutomationLiveSetting.Polite);
        var head = under == null ? (UIElement)title : Stack(title, Gap(T(under, 12.5, "Muted"), 0, 3));
        imageHead.Child = side == null ? head : Split(head, side);
        return title;
    }

    // Words of the inspector that are only read. They stand in line with its title.
    static TextBlock Said(string text, double top = 0) => Gap(Body(text), 9, top, 9, 0);

    Button OfferImage(string text, string id, string help, bool can, Action act)
    {
        var go = GoButton(text, id, act);
        go.IsEnabled = can; go.ToolTip = help; ToolTipService.SetShowOnDisabled(go, true); AutomationProperties.SetHelpText(go, help);
        imageButtons.Children.Add(go); imageButtons.Main = go;
        return go;
    }

    // The studio receives it as any other change of the design: one step back returns to what there was.
    void TakeToStudio(Design made)
    {
        if (busy) return;
        refreshCanvas = null;
        vm.Edit(made); Navigate(3);
    }

    // Before the shortcuts of the window, which would act on the design of the table without its owner seeing it.
    bool ImageKey(KeyEventArgs e)
    {
        if (busy || overlay.IsVisible) return false;
        if (e.Key == KeyCode.Escape && way == Way.Rings && StopRings()) return true;
        if (Keyboard.Modifiers != ModifierKeys.Control) return false;
        // Held down, it would also answer yes to what the first press asks.
        if (e.Key == KeyCode.Enter) { if (!e.IsRepeat && imageButtons.Main is Button { IsEnabled: true } go) go.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return true; }
        if (e.Key is not (KeyCode.Z or KeyCode.Y) || Keyboard.FocusedElement is TextBox && way != Way.Phrase) return false;
        if (way == Way.Phrase && phraseBox.IsKeyboardFocused) return false;
        if (way == Way.Phrase) { if (e.Key == KeyCode.Z) phraseBox.Undo(); else phraseBox.Redo(); }
        if (way == Way.Family) GoToBrood(broodAt + (e.Key == KeyCode.Z ? -1 : 1));
        return true;
    }

    /// <summary>A picture that replaces the whole folder leaves nothing to be made of anything. As a picture on the folder it stays, and so does the rest.</summary>
    static Design Ground(Design d) => !d.FullImage || d.Image == null ? d : d with { FullImage = false, CoverArt = false, Positions = [d.Positions[0], d.Positions[1], d.Positions[2] with { Visible = true }, d.Positions[3]] };

    /// <summary>One picture over another, so that nothing blinks when it changes.</summary>
    static (Grid Board, Action<BitmapSource> Show) Easel()
    {
        Image art = new() { Stretch = Stretch.Uniform }, before = new() { Stretch = Stretch.Uniform, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(art, "ImageArt");
        return (new Grid { Children = { art, before } }, picture =>
        {
            if (ReferenceEquals(art.Source, picture)) return;
            if (art.Source is { } previous) Motion.Blend(before, previous);
            art.Source = picture;
        });
    }

    // ---- A phrase

    /// <summary>What was understood of some words, together with the «a bit» or the «no» that goes before them.</summary>
    internal sealed record Heard(PhraseItem Item, PhraseItem[] All, string Words, string Key);

    string phrase = "";
    Design? phraseFrom, phraseMade;
    readonly HashSet<string> phraseOff = new(StringComparer.Ordinal);
    Heard[] heard = [];
    string? phraseAt, phraseShelf;
    CancellationTokenSource? shelving;
    TextBox phraseBox = new();
    Canvas phraseLit = new();
    readonly HashSet<string> lit = [];
    Action<BitmapSource> showPhrase = _ => { };
    FrameworkElement phraseArt = new Grid();
    DispatcherTimer? phraseTimer;
    DispatcherTimer phraseRest => phraseTimer ??= MakePhraseRest();
    DispatcherTimer MakePhraseRest() { var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) }; timer.Tick += (_, _) => { timer.Stop(); if (ImageOpen && way == Way.Phrase) _ = DrawPhrase(); }; return timer; }

    internal static Heard[] Gather(string text, IReadOnlyList<PhraseItem> items)
    {
        var all = new List<Heard>(); var waiting = new List<PhraseItem>(); var seen = new Dictionary<string, int>();
        foreach (var item in items)
        {
            waiting.Add(item);
            if (item.Part is PhrasePart.Intensity or PhrasePart.Negation) continue;
            string words = string.Join(" ", waiting.Select(i => text.Substring(i.Span.Start, i.Span.Length)));
            if (words.Any(c => c >= '\u3400')) words = words.Replace(" ", "");
            // The same words, said again, are the same: also when something is written before them.
            string key = PhraseWords.Fold(words) + "|" + item.Part; int again = seen[key] = seen.GetValueOrDefault(key) + 1;
            all.Add(new(item, [.. waiting], char.ToUpperInvariant(words[0]) + words[1..], key + again));
            waiting.Clear();
        }
        return [.. all];
    }

    string PartName(PhrasePart part) => part switch
    {
        PhrasePart.Matter => L("Material", "Material", "材质"), PhrasePart.Color => L("Color", "Color", "颜色"), PhrasePart.Mood => L("Ánimo", "Mood", "情绪"), PhrasePart.Shape => L("Forma", "Shape", "造型"),
        PhrasePart.Symbol => L("Símbolo", "Symbol", "符号"), PhrasePart.Light => L("Brillo", "Shine", "光泽"), PhrasePart.Lamp => L("Luz", "Light", "光照"), PhrasePart.Label => L("Texto", "Text", "文字"),
        PhrasePart.Finish => L("Acabado", "Finish", "表面"), _ => L("Relleno", "Fill", "填充")
    };

    /// <summary>What else could have been said. These are the words that are written in the phrase, so each of them is one that it understands.</summary>
    internal static string[] Instead(PhrasePart part, UiLanguage language) => (part, Spoken(language)) switch
    {
        (PhrasePart.Matter, UiLanguage.Spanish) => ["satinado", "cristal", "acero", "cuero", "magma", "cera", "madera", "porcelana", "papel"],
        (PhrasePart.Matter, UiLanguage.English) => ["satin", "glass", "steel", "leather", "magma", "wax", "wood", "porcelain", "paper"],
        (PhrasePart.Matter, _) => ["缎面", "玻璃", "钢铁", "皮革", "熔岩", "蜡质", "木纹", "陶瓷", "纸张"],
        (PhrasePart.Color, UiLanguage.Spanish) => ["rojo", "naranja", "amarillo", "verde", "turquesa", "azul", "azul marino", "morado", "rosa", "marrón", "dorado", "plateado", "gris", "negro", "blanco"],
        (PhrasePart.Color, UiLanguage.English) => ["red", "orange", "yellow", "green", "turquoise", "blue", "navy", "purple", "pink", "brown", "gold", "silver", "gray", "black", "white"],
        (PhrasePart.Color, _) => ["红色", "橙色", "黄色", "绿色", "青绿色", "蓝色", "深蓝色", "紫色", "粉色", "棕色", "金色", "银色", "灰色", "黑色", "白色"],
        (PhrasePart.Mood, UiLanguage.Spanish) => ["triste", "alegre", "sereno", "nocturno", "vivo", "cálido", "frío"],
        (PhrasePart.Mood, UiLanguage.English) => ["sad", "happy", "calm", "nocturnal", "vivid", "warm", "cold"],
        (PhrasePart.Mood, _) => ["忧伤", "快乐", "宁静", "夜晚", "活力", "温暖", "冰冷"],
        (PhrasePart.Shape, UiLanguage.Spanish) => ["clásica", "suave", "tarjeta", "sobre", "espiral", "maletín", "maleta", "calendario", "polaroid", "vinilo", "cámara", "pasaporte", "cesta", "matraz", "hucha", "reloj"],
        (PhrasePart.Shape, UiLanguage.English) => ["classic", "soft", "card", "envelope", "spiral", "briefcase", "suitcase", "calendar", "polaroid", "vinyl", "lens", "passport", "basket", "flask", "piggy bank", "clock"],
        (PhrasePart.Shape, _) => ["经典", "圆角", "卡片", "信封", "螺旋", "公文包", "行李箱", "日历", "拍立得", "黑胶", "相机", "护照", "篮子", "烧瓶", "存钱罐", "时钟"],
        (PhrasePart.Symbol, UiLanguage.Spanish) => ["estrella", "corazón", "hoja", "flor", "lluvia", "nieve", "sol", "luna", "montaña", "océano", "música", "foto", "libro", "café", "código", "juego", "viaje", "casa", "regalo", "cohete"],
        (PhrasePart.Symbol, UiLanguage.English) => ["star", "heart", "leaf", "flower", "rain", "snow", "sun", "moon", "mountain", "ocean", "music", "photo", "book", "coffee", "code", "game", "travel", "home", "gift", "rocket"],
        (PhrasePart.Symbol, _) => ["星星", "心", "叶子", "花", "雨", "雪", "太阳", "月亮", "山", "海洋", "音乐", "照片", "书", "咖啡", "代码", "游戏", "旅行", "家", "礼物", "火箭"],
        (PhrasePart.Light, UiLanguage.Spanish) => ["brillante", "tenue", "apagado"], (PhrasePart.Light, UiLanguage.English) => ["bright", "dim", "dull"], (PhrasePart.Light, _) => ["明亮", "暗淡", "暗"],
        (PhrasePart.Lamp, UiLanguage.Spanish) => ["arriba", "derecha", "abajo", "izquierda"], (PhrasePart.Lamp, UiLanguage.English) => ["above", "right", "below", "left"], (PhrasePart.Lamp, _) => ["上方", "右侧", "下方", "左侧"],
        (PhrasePart.Finish, UiLanguage.Spanish) => ["mate", "semimate", "metalizado"], (PhrasePart.Finish, UiLanguage.English) => ["matte", "metallic"], (PhrasePart.Finish, _) => ["哑光", "半哑光", "金属光"],
        (PhrasePart.Fill, UiLanguage.Spanish) => ["sólido", "degradado", "radial"], (PhrasePart.Fill, UiLanguage.English) => ["solid", "gradient", "radial"], (PhrasePart.Fill, _) => ["纯色", "渐变", "径向"],
        _ => []
    };

    // Phrases are understood in three languages. In the others they are written in English.
    static UiLanguage Spoken(UiLanguage language) => language.IsFile() ? UiLanguage.English : language;

    internal static string[] PhraseExamples(UiLanguage language) => Spoken(language) switch
    {
        UiLanguage.Spanish => ["Cristal verde con lluvia, un poco triste", "Cuero marrón para fotos, muy alegre", "Magma naranja, nocturno"],
        UiLanguage.English => ["Green glass with rain, a bit sad", "Brown leather for photos, very happy", "Orange magma, nocturnal"],
        _ => ["绿色玻璃，雨，有点忧伤", "棕色皮革，照片，很快乐", "橙色岩浆，夜晚"]
    };

#if !AVALONIA
    static ControlTemplate? bareField;
#endif
#if AVALONIA
    static ControlTemplate BareField() => (ControlTemplate)App.Current!.Resources["PhraseInput"]!;
#else
    static ControlTemplate BareField() => bareField ??= (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"TextBox\"><Grid Background=\"Transparent\"><ScrollViewer x:Name=\"PART_ContentHost\" Focusable=\"False\" VerticalAlignment=\"Center\"/></Grid></ControlTemplate>");
#endif

    void BuildPhrase()
    {
        // What was already taken to the studio is not told again over itself. Over anything else, a new phrase begins.
        if (phraseFrom == null || D != phraseFrom && D != phraseMade) { phraseFrom = D; phraseMade = null; phrase = ""; phraseOff.Clear(); phraseAt = null; }
        lit.Clear(); phraseShelf = null;
        (var board, showPhrase) = Easel(); phraseArt = board;
        phraseLit = new Canvas { IsHitTestVisible = false, UseLayoutRounding = false, SnapsToDevicePixels = false };
        phraseBox = new TextBox { Text = phrase, MaxLength = Phrase.MaxLength, Template = BareField(), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Foreground = C("Quiet"), CaretBrush = C("Accent"), Background = Brushes.Transparent, BorderThickness = default, Padding = default, CaretIndex = phrase.Length };
        AutomationProperties.SetAutomationId(phraseBox, "Phrase"); AutomationProperties.SetName(phraseBox, L("Describe tu carpeta", "Describe your folder", "描述你的文件夹"));
        var ask = T(L("¿Cómo la imaginas?", "How do you picture it?", "你想象中的它是什么样？"), 28, "Quiet"); ask.HorizontalAlignment = HorizontalAlignment.Center; ask.IsHitTestVisible = false; ask.TextTrimming = TextTrimming.None;
        var line = new Grid { Children = { ask, phraseBox, phraseLit }, MaxWidth = 700, MinHeight = 44, Background = Brushes.Transparent, Cursor = Cursors.IBeam };
        void Size()
        {
            bool empty = phraseBox.Text.Length == 0;
            phraseBox.FontSize = phraseBox.Text.Length switch { <= 52 => 28, <= 104 => 23, _ => 19 };
            ask.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            // The question is read whole: the caret waits before it.
            phraseBox.TextAlignment = empty ? TextAlignment.Left : TextAlignment.Center;
            phraseBox.Margin = empty && line.ActualWidth > 0 ? new(Math.Max(0, Math.Round((line.ActualWidth - ask.ActualWidth) / 2) - 5), 0, 0, 0) : default;
        }
        Size();
        line.MouseLeftButtonDown += (_, _) => phraseBox.Focus();
        Grid.SetRow(line, 1);
        imageHost.Children.Add(new Grid { RowDefinitions = { new(), new() { Height = GridLength.Auto }, new() { Height = new(78) } }, Children = { Gap(board, 24, 18, 24, 8), Gap(line, 28, 0, 28, 6) } });
        phraseBox.TextChanged += (_, _) => { phrase = phraseBox.Text; Size(); Listen(); phraseRest.Stop(); phraseRest.Start(); };
        phraseBox.SelectionChanged += (_, _) => Attend();
        phraseBox.PreviewKeyDown += (_, e) => { if (e.Key == KeyCode.Enter && Keyboard.Modifiers == ModifierKeys.None) e.Handled = true; };
        line.SizeChanged += (_, _) => { Size(); LightWords(); };
        Listen();
        _ = DrawPhrase();
        if (IsLoaded) phraseBox.Focus();
    }

    // Reading some words takes no time. Drawing what they say does, and waits for a pause.
    void Listen()
    {
        var reading = Phrase.Read(phrase, Ground(phraseFrom!));
        heard = Gather(reading.Text, reading.Understood);
        phraseOff.IntersectWith(heard.Select(h => h.Key));
        PhraseRows(reading.Unknown);
        Attend();
        Dispatcher.BeginInvoke(LightWords, DispatcherPriority.Loaded);
    }
    IEnumerable<Heard> Meant => heard.Where(h => !phraseOff.Contains(h.Key));
    Design PhraseDesign(IEnumerable<Heard> meant) { var items = meant.SelectMany(h => h.All).ToArray(); return items.Length == 0 ? phraseFrom! : Phrase.Apply(Ground(phraseFrom!), items); }

    /// <summary>The words that say something light up, and what is not known is told by some dots under it.</summary>
    void LightWords()
    {
        if (!ImageOpen || way != Way.Phrase || !phraseBox.IsLoaded) return;
        phraseLit.Children.Clear();
        var now = new HashSet<string>();
        foreach (var h in Meant)
            foreach (var item in h.All)
                foreach (var (text, at) in Pieces(item.Span))
                {
                    var word = new TextBlock { Text = text, FontSize = phraseBox.FontSize, Foreground = C("Text"), TextTrimming = TextTrimming.None, UseLayoutRounding = false };
                    Canvas.SetLeft(word, at.X); Canvas.SetTop(word, at.Y); phraseLit.Children.Add(word);
                    string key = h.Key + text; now.Add(key);
                    if (Motion.Enabled && !lit.Contains(key)) word.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
                }
        lit.Clear(); lit.UnionWith(now);
        foreach (var span in Phrase.Read(phrase, phraseFrom!).Unknown.Where(s => !Itself.Contains(PhraseWords.Fold(phrase.Substring(s.Start, s.Length)))))
            foreach (var (_, at) in Pieces(span))
                phraseLit.Children.Add(new Line { X1 = at.X + 1, X2 = at.Right - 1, Y1 = Math.Round(at.Bottom) - 1, Y2 = Math.Round(at.Bottom) - 1, Stroke = C("Quiet"), StrokeThickness = 2, StrokeDashArray = [.1, 2.4], StrokeDashCap = PenLineCap.Round });
        if (heard.FirstOrDefault(h => h.Key == phraseAt) is { } here && Meant.Contains(here) && phraseBox.Text.Length > 0)
            foreach (var (_, at) in Pieces(new(here.All[0].Span.Start, here.Item.Span.Start + here.Item.Span.Length - here.All[0].Span.Start)))
                phraseLit.Children.Add(new Rectangle { Width = Math.Max(4, at.Width), Height = 2, RadiusX = 1, RadiusY = 1, Fill = C("Accent") }.At(at.X, Math.Round(at.Bottom)));
    }

    // Some words can be cut between two lines.
    IEnumerable<(string Text, Rect At)> Pieces(PhraseSpan span)
    {
        int start = span.Start, end = Math.Min(span.Start + span.Length, phraseBox.Text.Length);
        for (int i = start; i < end; i++)
        {
            var from = phraseBox.GetRectFromCharacterIndex(start);
            if (from.IsEmpty) yield break;
            bool last = i == end - 1;
            if (!last && Math.Abs(phraseBox.GetRectFromCharacterIndex(i + 1).Top - from.Top) < 1) continue;
            var to = phraseBox.GetRectFromCharacterIndex(i, true);
            yield return (phraseBox.Text[start..(i + 1)].TrimEnd(), new(from.TopLeft, new Point(Math.Max(from.X, to.X), from.Bottom)));
            start = i + 1;
        }
    }

    // The word where the caret is, or the last one before it, is the one that can be said in another way.
    void Attend()
    {
        int caret = phraseBox.CaretIndex;
        var here = heard.LastOrDefault(h => h.All[0].Span.Start <= caret) ?? heard.FirstOrDefault();
        if (here?.Key == phraseAt && phraseShelf != null) return;
        phraseAt = here?.Key;
        if (ImageOpen && way == Way.Phrase && phraseBox.IsLoaded) { LightWords(); _ = DrawPhraseShelf(); }
    }

    // Words for the folder itself, or for asking, are neither understood nor strange.
    static readonly HashSet<string> Itself = ["carpeta", "carpetas", "icono", "quiero", "quisiera", "que", "sea", "mi", "folder", "folders", "icon", "want", "i", "my", "it", "be", "to", "图标", "我", "我要", "想要", "一个"];

    void PhraseRows(IReadOnlyList<PhraseSpan> unknown)
    {
        ImageTitle(heard.Length > 0 ? L("Entendido", "Understood", "已理解") : L("Tu carpeta", "Your folder", "你的文件夹"));
        imageBody.Children.Clear();
        foreach (var h in heard)
        {
            string part = PartName(h.Item.Part), key = h.Key;
            FrameworkElement extra = h.Item.Part == PhrasePart.Label ? T(part, 12.5, "Muted") : RowLink(part, L($"Cambiar «{h.Words}» por otro", $"Change “{h.Words}” for another", $"替换“{h.Words}”"), "PhraseChange-" + h.Item.Part, () => { phraseBox.CaretIndex = h.Item.Span.Start + h.Item.Span.Length; _ = DrawPhraseShelf(true); });
            imageBody.Children.Add(SwitchRow(h.Words, "PhrasePart-" + h.Item.Part, part, null, !phraseOff.Contains(key), true, extra, box =>
            {
                if (box.IsChecked == true) phraseOff.Remove(key); else phraseOff.Add(key);
                LightWords(); _ = DrawPhrase();
            }));
        }
        if (heard.Length == 0) imageBody.Children.Add(Said(L("Di de qué está hecha, de qué color, qué lleva y cómo se siente.", "Say what it is made of, its color, what it carries and how it feels.", "说说它的材质、颜色、图案和心情。")));
        string[] strange = [.. unknown.Select(s => phrase.Substring(s.Start, s.Length)).Where(s => !Itself.Contains(PhraseWords.Fold(s))).Distinct(StringComparer.CurrentCultureIgnoreCase).Take(3)];
        if (strange.Length == 0) return;
        var told = T(L("No conozco ", "I do not know ", "不认识") + string.Join(L(" ni ", " or ", "、"), strange.Select(s => L($"«{s}»", $"“{s}”", $"“{s}”"))) + L(".", ".", "。"), 12, "Muted"); told.TextWrapping = TextWrapping.Wrap; told.LineHeight = 17;
        AutomationProperties.SetAutomationId(told, "PhraseUnknown");
        imageBody.Children.Add(Gap(told, 9, heard.Length > 0 ? 10 : 14, 9, 0));
    }

    async Task DrawPhrase()
    {
        phraseRest.Stop();
        var (turn, stop) = NewTurn();
        var meant = Meant.ToArray(); int size = StudioResolution;
        try
        {
            var (made, art) = await Task.Run(() => { var d = PhraseDesign(meant); stop.ThrowIfCancellationRequested(); return (d, Painter.Draw(d, size)); }, stop);
            if (Late(turn)) return;
            showPhrase(art);
            phraseMade = made;
            AutomationProperties.SetName(phraseArt, meant.Length == 0 ? L("Tu carpeta", "Your folder", "你的文件夹") : string.Join(", ", meant.Select(h => h.Words)));
            if (meant.Length > 0 && phraseArt.IsLoaded) Appearance.Announce(phraseArt);
            imageButtons.Clear();
            OfferImage(L("Llevar al Estudio", "Take it to the Studio", "带到工作室"), "PhraseGo", made == D ? L("Escribe cómo la quieres.", "Write how you want it.", "写下你想要的样子。") : L("Tu diseño de ahora vuelve con Ctrl Z.", "Your current design comes back with Ctrl Z.", "按 Ctrl Z 可恢复当前设计。"), made != D, TakePhrase);
            await DrawPhraseShelf();
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex) { vm.Engine.History.Log(ex); if (!Late(turn)) imageWords.Text = vm.Language.Friendly(ex); }
        if (!Late(turn)) ImageReady = true;
    }

    // What is written now, which may be newer than what has been drawn.
    void TakePhrase()
    {
        var now = PhraseDesign(Meant);
        if (busy || now == D) return;
        phraseMade = now; TakeToStudio(now);
    }

    /// <summary>Under the canvas, the same folder with the word that is being looked at said in other ways. Before the first word, some whole phrases.</summary>
    async Task DrawPhraseShelf(bool focus = false)
    {
        var here = heard.FirstOrDefault(h => h.Key == phraseAt);
        string shelf = here == null ? "examples" : here.Key + "|" + string.Join("|", Meant.Select(h => h.Key));
        if (shelf != phraseShelf)
        {
            phraseShelf = shelf;
            shelving?.Cancel(); var stop = (shelving = new()).Token;
            var made = new List<(Image Face, Func<Design> Design)>();
            imageStrip.Children.Clear();
            if (here == null)
            {
                var row = Walk(new UniformGrid { Rows = 1 });
                foreach (string text in PhraseExamples(vm.Language))
                {
                    var face = Pic(null, 50); var words = T(text, 12.5, "Muted"); words.TextWrapping = TextWrapping.Wrap; words.LineHeight = 17; words.MaxHeight = 51;
                    var button = B(Split(Gap(face, 0, 0, 10), words, Dock.Left), () => { phraseBox.Text = text; phraseBox.CaretIndex = text.Length; phraseBox.Focus(); }, text);
                    button.HorizontalContentAlignment = HorizontalAlignment.Left; button.Padding = M(8, 4, 8, 4); button.Height = 64; button.ToolTip = null;
                    AutomationProperties.SetAutomationId(button, "PhraseExample-" + row.Children.Count);
                    row.Children.Add(button); made.Add((face, () => Phrase.Read(text, Ground(phraseFrom!)).Design));
                }
                imageStrip.Children.Add(row);
            }
            else
            {
                string own = phrase.Substring(here.Item.Span.Start, here.Item.Span.Length);
                var words = Instead(here.Item.Part, vm.Language).Select(w => (Word: w, Item: Phrase.Read(w, Catalog.All[0]).Understood.FirstOrDefault())).Where(w => w.Item != null).ToList();
                if (words.Count > 0 && !words.Any(w => w.Item!.Value == here.Item.Value)) words.Insert(0, (own, here.Item));
                var name = T("", 12, "Text", true); var names = new Canvas { Height = 17, IsHitTestVisible = false, Children = { name } };
                var line = Walk(new UniformGrid { Rows = 1 }); Button? on = null;
                foreach (var (word, item) in words)
                {
                    bool chosen = item!.Value == here.Item.Value;
                    string title = char.ToUpper(word[0]) + word[1..];
                    var face = Pic(null, 40); var button = B(face, () => SayInstead(here, word), title);
                    button.Padding = new(0); button.Height = 48; button.TabIndex = chosen ? 0 : 1; button.ToolTip = null;
                    button.Background = chosen ? C("Tint") : Brushes.Transparent; if (chosen && Appearance.IsHighContrast) button.BorderBrush = C("Accent");
                    AutomationProperties.SetAutomationId(button, "PhraseWord-" + line.Children.Count); AutomationProperties.SetItemStatus(button, chosen ? L("Elegido", "Selected", "已选") : "");
                    void Name(bool over)
                    {
                        var under = over ? button : on; if (under == null || under.ActualWidth == 0) return;
                        name.Text = over ? title : AutomationProperties.GetName(under); name.Foreground = C(over && !chosen ? "Muted" : "Text");
                        name.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
                        Canvas.SetLeft(name, Math.Round(Math.Clamp(under.TranslatePoint(new(under.ActualWidth / 2, 0), names).X - name.DesiredSize.Width / 2, 0, Math.Max(0, names.ActualWidth - name.DesiredSize.Width))));
                    }
                    button.MouseEnter += (_, _) => Name(true); button.MouseLeave += (_, _) => Name(false); button.GotKeyboardFocus += (_, _) => Name(true); button.LostKeyboardFocus += (_, _) => Name(false);
                    if (chosen) { on = button; button.Loaded += (_, _) => { Name(false); button.BringIntoView(); }; }
                    line.Children.Add(button);
                    var with = Meant.Append(here).DistinctBy(h => h.Key).OrderBy(h => h.Item.Span.Start).Select(h => h.Key != here.Key ? h : h with { All = [.. h.All[..^1], h.Item with { Value = item.Value }] }).ToArray();
                    made.Add((face, () => PhraseDesign(with)));
                }
                imageStrip.Children.Add(Shelf(Stack(line, Gap(names, 0, 2)), room => line.Width = names.Width = Math.Floor(Math.Clamp(room / Math.Max(1, line.Children.Count), 48, 96)) * line.Children.Count));
                if (focus) on?.Focus();
            }
            await DrawFaces(made, stop);
        }
        else if (focus) (imageStrip.Children.OfType<ScrollViewer>().FirstOrDefault()?.Content as Panel)?.Children.OfType<UniformGrid>().FirstOrDefault()?.Children.OfType<Button>().FirstOrDefault(b => b.TabIndex == 0)?.Focus();
    }

    /// <summary>Small pictures, each in its place as soon as it is drawn.</summary>
    async Task DrawFaces(IReadOnlyList<(Image Face, Func<Design> Design)> faces, CancellationToken stop, int size = 128)
    {
        try
        {
            await Task.Run(() => Parallel.For(0, faces.Count, new ParallelOptions { CancellationToken = stop, MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) }, i =>
            {
                var art = Painter.Draw(faces[i].Design(), size);
                Dispatcher.BeginInvoke(() => { if (!stop.IsCancellationRequested && ImageOpen) { faces[i].Face.Source = art; if (Motion.Enabled) faces[i].Face.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))); } });
            }), stop);
            // Until the last one is in its place.
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        }
        catch (OperationCanceledException) { }
        catch (AggregateException ex) { vm.Engine.History.Log(ex); }
    }

    // It is changed in the phrase itself, which is always what the folder is. The field can undo it.
    void SayInstead(Heard here, string word)
    {
        // What is offered may have been drawn before something else was written: the word is where it is now.
        if (heard.FirstOrDefault(h => h.Key == here.Key) is not { } still) return;
        here = still;
        var span = here.Item.Span; string own = phrase.Substring(span.Start, span.Length);
        // «Roja» becomes «verde» or «morada», not «morado».
        if (PhraseWords.Fold(own).EndsWith('a') && word.EndsWith('o') && Phrase.Read(word[..^1] + "a", phraseFrom!) is { Unknown.Count: 0, Understood: [var same] } && same.Value == Phrase.Read(word, phraseFrom!).Understood[0].Value) word = word[..^1] + "a";
        if (char.IsUpper(own[0])) word = char.ToUpper(word[0]) + word[1..];
        phraseBox.Select(span.Start, span.Length); phraseBox.SelectedText = word;
        phraseBox.CaretIndex = span.Start + word.Length;
        Dispatcher.BeginInvoke(() => { if (ImageOpen && way == Way.Phrase) _ = DrawPhraseShelf(true); }, DispatcherPriority.Input);
    }

    // ---- A family

    /// <summary>Some children, where they come from and which of them are liked.</summary>
    sealed class Brood(Design[] parents, Design[] loved, int seed)
    {
        internal Design[] Parents { get; } = parents;
        internal Design[] Loved { get; } = loved;
        internal int Seed { get; } = seed;
        internal Design[] Young { get; set; } = [];
        internal List<int> Liked { get; } = [];
        internal Design? Chosen => Liked.Count > 0 ? Young[Liked[^1]] : null;
    }
    const int Litter = 12, MostBroods = 40;
    readonly List<Brood> broods = [];
    int broodAt;
    Design? familyOver;
    Design[] familyParents = [];
    readonly List<Button> youngTiles = [];
    readonly ConcurrentDictionary<Design, BitmapSource> familyArt = new();

    /// <summary>A picture of the family. The ones already seen are there at once, and the window never waits for the others.</summary>
    Image Portrait(Design d, double side)
    {
        var face = Pic(familyArt.GetValueOrDefault(d), side);
        if (face.Source != null) return face;
        if (familyArt.Count > 360) familyArt.Clear();
        _ = Task.Run(() => familyArt.GetOrAdd(d, _ => Painter.Draw(d, 256))).ContinueWith(t => { if (t.IsCompletedSuccessfully) face.Source = t.Result; else if (t.Exception?.InnerException is { } ex) vm.Engine.History.Log(ex); }, TaskScheduler.FromCurrentSynchronizationContext());
        return face;
    }
    internal IReadOnlyList<Design> Children => broods.Count == 0 ? [] : broods[broodAt].Young;

    /// <summary>What is inherited, over the design it starts from: its stickers, texts, pictures and their places are not in the genes and stay.</summary>
    internal static Design Over(Design start, Design child) => start with
    {
        Matter = child.Matter, Color = child.Color, End = child.End, Middle = child.Middle, Stop = child.Stop, Ink = child.Ink, SymbolInk = child.SymbolInk, Fill = child.Fill, Angle = child.Angle,
        Texture = child.Texture, Shape = child.Shape, Symbol = child.Symbol, Finish = child.Finish, Effect = child.Effect, GlyphStyle = child.GlyphStyle, Light = child.Light, Shadow = child.Shadow, Edge = child.Edge, Lamp = child.Lamp, Paper = child.Paper
    };

    /// <summary>The first children of a single design. Alone it would only have small echoes of itself, so three distant cousins marry into the family:
    /// other hues, sometimes another material. The same seed always brings the same ones.</summary>
    internal static Design[] FirstBrood(Design[] parents, int count, ulong seed)
    {
        if (parents.Length != 1) return Breeding.Populate(parents, count, seed);
        Design Cousin(int which)
        {
            var d = parents[0];
            for (int i = 0; i < 5; i++) d = Breeding.Mutate(d, seed * 31 + (ulong)(which * 100 + i), 1);
            string Turned(string hex) { var s = Oklch.Of(ColorsEx.Parse(hex)); return Oklch.Hex(s.L, Math.Max(s.C, .09), (s.H + 90 * which + 360) % 360); }
            return d with { Color = Turned(d.Color), End = Turned(d.End), Middle = null, Shape = which == 2 ? d.Shape : parents[0].Shape, Symbol = which == 1 ? parents[0].Symbol : d.Symbol };
        }
        return Breeding.Populate([parents[0], parents[0], Cousin(1), Cousin(2), Cousin(3)], count, seed);
    }

    void BuildFamily()
    {
        if (familyOver == null || D != familyOver && !broods.Any(b => b.Young.Contains(D))) { familyOver = D; familyParents = [D]; broods.Clear(); }
        if (broods.Count == 0) { broods.Add(new(familyParents, [], Random.Shared.Next(1, 90000))); broodAt = 0; }
        ShowBrood();
    }

    void GoToBrood(int at)
    {
        if (busy || at < 0 || at >= broods.Count || at == broodAt) return;
        broodAt = at; ShowBrood();
    }

    void ShowBrood()
    {
        var (turn, stop) = NewTurn();
        var brood = broods[broodAt];
        imageHost.Children.Clear(); youngTiles.Clear();
        var grid = Walk(new UniformGrid { Columns = 4, Rows = 3 }, 4);
        AutomationProperties.SetAutomationId(grid, "Family");
        var faces = new Image[Litter];
        for (int i = 0; i < Litter; i++)
        {
            int index = i;
            faces[i] = new Image { Stretch = Stretch.Uniform, Margin = M(10, 6, 10, 6) };
            var tile = B(faces[i], () => Like(index), L($"Cría {i + 1}", $"Child {i + 1}", $"后代 {i + 1}"));
            tile.Padding = default; tile.Margin = M(3, 3, 3, 3); tile.ToolTip = null; tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            AutomationProperties.SetAutomationId(tile, "Child-" + i);
            tile.GotKeyboardFocus += (_, _) => tile.BorderThickness = new(2); tile.LostKeyboardFocus += (_, _) => tile.BorderThickness = new(1);
            youngTiles.Add(tile); grid.Children.Add(tile);
        }
        imageHost.Children.Add(Gap(grid, 14, 12, 14, 74));
        FamilyWords(); FamilyLine();
        _ = Breed();
        async Task Breed()
        {
            try
            {
                var from = Ground(familyOver!);
                if (brood.Young.Length == 0) brood.Young = await Task.Run(() => (brood.Loved.Length > 0 ? Breeding.Evolve(brood.Parents, brood.Loved, Litter, (ulong)brood.Seed) : FirstBrood(brood.Parents, Litter, (ulong)brood.Seed)).Select(c => Over(from, c)).ToArray(), stop);
                if (Late(turn)) return;
                await DrawFaces([.. brood.Young.Select((d, i) => (faces[i], (Func<Design>)(() => d)))], stop, 256);
                if (Late(turn)) return;
                for (int i = 0; i < brood.Young.Length; i++) if (faces[i].Source is BitmapSource seen) familyArt[brood.Young[i]] = seen;
                FamilyWords();
                ImageReady = true;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { vm.Engine.History.Log(ex); if (!Late(turn)) imageWords.Text = vm.Language.Friendly(ex); }
        }
    }

    internal void Like(int index)
    {
        var brood = broods[broodAt];
        if (busy || index >= brood.Young.Length) return;
        if (!brood.Liked.Remove(index)) brood.Liked.Add(index);
        FamilyWords(); FamilyLine();
    }

    void FamilyWords()
    {
        var brood = broods[broodAt];
        ImageTitle(L($"Generación {broodAt + 1}", $"Generation {broodAt + 1}", $"第 {broodAt + 1} 代"));
        for (int i = 0; i < youngTiles.Count; i++)
        {
            bool on = brood.Liked.Contains(i);
            youngTiles[i].Background = on ? C("Tint") : Brushes.Transparent; youngTiles[i].BorderBrush = on ? C("Accent") : Brushes.Transparent;
            AutomationProperties.SetItemStatus(youngTiles[i], on ? L("Te gusta", "Liked", "喜欢") : "");
            if (i < brood.Young.Length) AutomationProperties.SetHelpText(youngTiles[i], Looks(brood.Young[i]));
        }
        imageBody.Children.Clear();
        var parents = H(Gap(T(L("De", "From", "来自"), 12.5, "Muted"), 0, 0, 8));
        for (int i = 0; i < 2; i++)
        {
            int slot = i; var parent = i < familyParents.Length ? familyParents[i] : null;
            var button = parent == null ? Key("\uE710", L("Añadir otro diseño", "Add another design", "添加另一个设计"), () => ChooseParent(slot)) : B(Portrait(parent, 40), () => ChooseParent(slot), Lang.Title(parent));
            button.Width = button.Height = 48; button.Padding = default;
            AutomationProperties.SetAutomationId(button, "Parent-" + i); parents.Children.Add(button);
        }
        imageBody.Children.Add(Gap(parents, 9, 0, 9, 0));
        if (brood.Chosen is { } chosen)
        {
            var art = Portrait(chosen, 150); AutomationProperties.SetAutomationId(art, "FamilyChosen"); AutomationProperties.SetName(art, Looks(chosen));
            imageBody.Children.Add(Gap(art, 0, 16, 0, 6));
        }
        else imageBody.Children.Add(Said(L("Toca las que te gusten.", "Touch the ones you like.", "点选你喜欢的。"), 16));
        imageButtons.Clear();
        OfferImage(L("Llevar al Estudio", "Take it to the Studio", "带到工作室"), "FamilyGo", brood.Chosen == null ? L("Toca una primero.", "Touch one first.", "请先点选一个。") : L("Tu diseño de ahora vuelve con Ctrl Z.", "Your current design comes back with Ctrl Z.", "按 Ctrl Z 可恢复当前设计。"), brood.Chosen != null, () => { if (broods[broodAt].Chosen is { } d) TakeToStudio(d); });
    }

    // What it looks like, for those who do not see it.
    string Looks(Design d) => string.Join(", ", new[] { MatterName(d.Matter), Lang.Labels(Localization.ShapesEs, Localization.Shapes)[(int)d.Shape], d.Positions[0].Visible ? Lang.Symbol(d.Symbol) : "", d.Color }.Where(s => s.Length > 0));

    // The generations are a line that only grows. Going back loses nothing.
    void FamilyLine()
    {
        imageStrip.Children.Clear();
        var line = Walk(H()); var numbers = H();
        for (int i = 0; i < broods.Count; i++)
        {
            int index = i; bool on = i == broodAt; var brood = broods[i];
            var face = Portrait(brood.Chosen ?? brood.Parents[0], 40);
            string name = L($"Generación {i + 1}", $"Generation {i + 1}", $"第 {i + 1} 代");
            var button = B(face, () => { GoToBrood(index); }, name);
            button.Width = 48; button.Height = 48; button.Padding = default; button.ToolTip = null; button.TabIndex = on ? 0 : 1; button.Background = on ? C("Tint") : Brushes.Transparent; if (on && Appearance.IsHighContrast) button.BorderBrush = C("Accent");
            AutomationProperties.SetAutomationId(button, "Brood-" + i); AutomationProperties.SetItemStatus(button, on ? L("Elegido", "Selected", "已选") : "");
            var number = T((i + 1).ToString(), 12, on ? "Text" : "Muted", on); number.HorizontalAlignment = HorizontalAlignment.Center;
            numbers.Children.Add(new Border { Width = 48, Child = number });
            line.Children.Add(button);
        }
        bool liked = broods[broodAt].Liked.Count > 0;
        var next = SideButton(liked ? L("Siguiente generación", "Next generation", "下一代") : L("Otras crías", "Other children", "换一批"), "FamilyNext", NextBrood);
        next.VerticalAlignment = VerticalAlignment.Top; next.Margin = M(12, 3); next.IsEnabled = broods.Count < MostBroods;
        KeyboardNavigation.SetTabIndex(line, 1); next.TabIndex = 2;
        var shelf = Shelf(Stack(line, Gap(numbers, 0, 2)), _ => { });
        imageStrip.Children.Add(Split(shelf, next));
        if (broodAt == broods.Count - 1) shelf.ScrollToRightEnd();
    }

    internal void NextBrood()
    {
        if (busy || broods.Count >= MostBroods) return;
        var now = broods[broodAt]; Design[] liked = [.. now.Liked.Select(i => now.Young[i])];
        broods.Add(liked.Length == 0 ? new(now.Parents, now.Loved, broods[^1].Seed + 1) : new(liked, [.. now.Loved, .. liked], broods[^1].Seed + 1));
        broodAt = broods.Count - 1;
        ShowBrood();
    }

    void StartFamily(Design[] parents, int? seed = null)
    {
        familyParents = parents; broods.Clear(); broods.Add(new(parents, [], seed ?? Random.Shared.Next(1, 90000))); broodAt = 0;
        ShowBrood();
    }

    void ChooseParent(int slot)
    {
        var grid = new UniformGrid { Columns = 6 };
        var faces = new List<(Image, Func<Design>)>();
        foreach (var d in new[] { D }.Concat(vm.Prefs.Presets).Concat(vm.Prefs.Personal).Concat(OrderedCatalog))
        {
            var face = Pic(null, 72); var pick = B(face, () => { Dismiss(); StartFamily(slot < familyParents.Length ? [.. familyParents.Select((p, i) => i == slot ? d : p)] : [.. familyParents, d]); }, Lang.Title(d));
            pick.Padding = M(4, 4, 4, 4); grid.Children.Add(pick); faces.Add((face, () => d));
        }
        UIElement body = grid;
        if (familyParents.Length > 1) { var alone = SideButton(L("Quitarlo", "Take it away", "移除"), "ParentRemove", () => { Dismiss(); StartFamily([.. familyParents.Where((_, i) => i != slot)]); }, 35); alone.HorizontalAlignment = HorizontalAlignment.Left; body = Stack(Gap(alone, 0, 0, 0, 10), grid); }
        Modal(L("¿De quién?", "From which one?", "选择来源"), body, width: 596);
        _ = DrawFaces(faces, imaging!.Token);
    }

    /// <summary>What a way needs before it can start. It is dropped or chosen.</summary>
    void Invite(Func<Design> piece, string words, string button, string id, Action act, string go)
    {
        var art = Pic(null, 168); art.IsHitTestVisible = false;
        var (turn, _) = NewTurn();
        _ = Task.Run(() => Painter.Draw(piece(), 256)).ContinueWith(t => { if (t.IsCompletedSuccessfully && turn == imageTurn) { art.Source = t.Result; Motion.Enter(art, 6); } ImageReady |= turn == imageTurn; }, TaskScheduler.FromCurrentSynchronizationContext());
        OfferImage(go, id + "Go", words, false, () => { });
        var choose = SideButton(button, id, act); choose.HorizontalAlignment = HorizontalAlignment.Center;
        var said = T(words, 21, "Text"); said.HorizontalAlignment = HorizontalAlignment.Center;
        imageHost.Children.Add(Gap(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { art, Gap(said, 0, 10, 0, 18), choose } }, 24, 0, 24, 70));
        AutomationProperties.SetName(choose, words + ". " + button);
    }
}

internal static class CanvasPlace
{
    internal static T At<T>(this T element, double x, double y) where T : UIElement { Canvas.SetLeft(element, x); Canvas.SetTop(element, y); return element; }
}
