using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using Studio.App.Platform;
using Studio.Art;
using Button = System.Windows.Controls.Button;

namespace Studio.App;

internal partial class MainWindow
{
    static readonly FontFamily IconsFont = UiFonts.Icons;
    static readonly Brush SwatchStroke = Painter.Solid(Color.FromArgb(25, 128, 128, 128));
    static Brush C(string key) => App.BrushFor(key);
    static Thickness M(double left = 0, double top = 0, double right = 0, double bottom = 0) => new(left, top, right, bottom);
    static T Gap<T>(T el, double left = 0, double top = 0, double right = 0, double bottom = 0) where T : FrameworkElement
    { el.Margin = M(left, top, right, bottom); return el; }
    static TextBlock T(string content, double size = 13, string color = "Text", bool bold = false) => new()
    {
        Text = content,
        FontSize = size,
        Foreground = C(color),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    static TextBlock Body(string text)
    {
        var b = T(text, 13, "Muted"); b.TextWrapping = TextWrapping.Wrap; b.LineHeight = 20; return b;
    }
    static TextBlock I(string code, double size = 16, string color = "Text")
    {
        var t = T(code, size, color); t.FontFamily = IconsFont; t.TextAlignment = TextAlignment.Center;
        t.Width = Math.Ceiling(size + 3); return t;
    }
    static StackPanel Stack(params UIElement[] els)
    {
        var panel = new StackPanel();
        foreach (var el in els) panel.Children.Add(el);
        return panel;
    }
    static StackPanel H(params UIElement[] els)
    {
        var panel = Stack(els); panel.Orientation = Orientation.Horizontal; panel.VerticalAlignment = VerticalAlignment.Center; return panel;
    }
    static UIElement Docked(UIElement el, Dock side) { DockPanel.SetDock(el, side); return el; }
    static DockPanel Split(UIElement first, UIElement second, Dock side = Dock.Right)
    {
        var panel = new DockPanel();
        panel.Children.Add(Docked(side == Dock.Right ? second : first, side));
        panel.Children.Add(side == Dock.Right ? first : second);
        return panel;
    }
    static Border Box(UIElement? item, string color = "Card", double pad = 12, bool line = true, double radius = 10) => new()
    {
        Child = item,
        Background = C(color),
        Padding = new Thickness(pad),
        CornerRadius = new CornerRadius(radius),
        BorderBrush = C("Line"),
        BorderThickness = new Thickness(line ? 1 : 0)
    };
    static Image Pic(BitmapSource? image, double size) => new() { Source = image, Stretch = Stretch.Uniform, Height = size, Width = size };
    static Border RuleLine() => new() { Background = C("Line"), Height = 1, Margin = M(0, 14, 0, 14) };
    static TextBlock Heading(string name) => Gap(T(name, 14, "Text", true), 0, 17, 0, 9);
    static Button B(object content, Action click, string? tip = null, string? bg = null)
    {
        var button = new Button { Content = content, ToolTip = tip };
        if (bg != null) button.Background = C(bg);
        if (tip != null) AutomationProperties.SetName(button, tip);
        button.Click += (_, _) => click();
        return button;
    }
    static Button Key(string code, string tip, Action click, string color = "Muted")
    {
        var button = B(I(code, 15, color), click, tip); button.Padding = new Thickness(6); button.Height = 31; button.Width = 32; return button;
    }
    static Button ActionButton(string label, string code, Action click, bool primary = false)
        => ActionButton(label, code, click, primary, out _);
    static Button ActionButton(string label, string code, Action click, bool primary, out TextBlock caption)
    {
        var fg = primary ? "CtaFg" : "Text";
        caption = T(label, 13, fg, true);
        var button = B(new DockPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Docked(I(code, 15, fg), Dock.Left), Gap(caption, 7) } }, click, label, primary ? "CtaBg" : "Field");
        button.Foreground = C(fg);
        button.Height = 37;
        if (!primary) button.BorderBrush = C("Line");
        return button;
    }
    static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var box = new CheckBox { Content = text, IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
        box.Click += (_, _) => changed(box.IsChecked == true);
        return box;
    }
    static ScrollViewer Scroll(UIElement content) => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Content = content,
        CanContentScroll = false,
        PanningMode = PanningMode.VerticalOnly
    };
    static TextBox Field(string text, string name, Action<string>? commit = null)
    {
        var box = new TextBox { Text = text, ToolTip = name, MaxLength = 512, MinWidth = 30 };
        AutomationProperties.SetName(box, name);
        string previous = text;
        void Submit()
        {
            if (commit == null || box.Text == previous) return;
            var next = box.Text; box.Text = previous;
            commit(next);
            box.Text = previous = next;
        }
        box.LostKeyboardFocus += (_, _) => Submit();
        box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { Submit(); e.Handled = true; } };
        return box;
    }
    static Button Choice(string label, IEnumerable<string> options, Action<int> select, int selected = -1)
    {
        var caption = T(label); var button = B(Split(caption, Gap(I("\uE70D", 11, "Muted"), 10)), () => { }, label, "Field");
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.BorderBrush = C("Line");
        button.Height = 35;
        // Capture the option order now, but build the WPF rows only if the menu is opened.
        var labels = options as string[] ?? options.ToArray();
        Popup? menu = null;
        Popup CreateMenu()
        {
            Button? first = null;
            var popup = new Popup { PopupAnimation = Motion.Enabled ? PopupAnimation.Fade : PopupAnimation.None, PlacementTarget = button, Placement = PlacementMode.Bottom, AllowsTransparency = true, StaysOpen = false, VerticalOffset = 3 };
            var stack = Stack();
            foreach (var (index, opt) in labels.Index())
            {
                var row = B(T(opt, 13, selected == index ? "Accent" : "Text"), () => Pick(index), opt, selected == index ? "Tint" : null);
                row.HorizontalContentAlignment = HorizontalAlignment.Left;
                stack.Children.Add(row);
                if (first == null || selected == index) first = row;
            }
            KeyboardNavigation.SetDirectionalNavigation(stack, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetTabNavigation(stack, KeyboardNavigationMode.Cycle);
            var card = Box(Scroll(stack), "Panel", 5, true, 9); card.MaxHeight = 320;
            card.SetValue(TextElement.ForegroundProperty, C("Text"));
            popup.Child = card;
            card.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; button.Focus(); popup.IsOpen = false; } };
            // The menu is another window: the arrows only reach its rows once the focus is inside.
            popup.Opened += (_, _) => { if (InputManager.Current.MostRecentInputDevice is KeyboardDevice) first?.Focus(); };
            return popup;
        }
        void Pick(int index)
        {
            // While it fades out, a second click is not another choice.
            if (menu is not { IsOpen: true }) return;
            if (((FrameworkElement)menu.Child).IsKeyboardFocusWithin) button.Focus();
            menu.IsOpen = false;
            // Some pages stay as they are after choosing: the name and the marked row have to follow.
            string shown = caption.Text, opt = labels[index];
            caption.Text = opt;
            if (AutomationProperties.GetName(button) == shown) AutomationProperties.SetName(button, opt);
            if (button.ToolTip as string == shown) button.ToolTip = opt;
            selected = index; menu = null;
            select(index);
        }
        button.Click += (_, _) =>
        {
            menu ??= CreateMenu();
            ((FrameworkElement)menu.Child).MinWidth = button.ActualWidth;
            menu.IsOpen = true;
        };
        return button;
    }
    static UniformGrid Tabs(string[] labels, int active, Action<int> select)
    {
        var grid = new TabRow { Rows = 1 };
        foreach (var (index, label) in labels.Index())
        {
            bool on = active == index;
            var b = B(T(label, 12, on ? "Accent" : "Muted", on), () => select(index), label, on ? "ActivePill" : null);
            b.Padding = new Thickness(2, 6, 2, 6);
            if (on) b.BorderBrush = C("ActivePill");
            grid.Children.Add(b);
        }
        return grid;
    }
    /// <summary>Equal tabs, as always, while their words fit. If one does not, each takes the room that it needs.</summary>
    internal sealed class TabRow : UniformGrid
    {
        double[] natural = [];
        double[]? Shares(double width)
        {
            if (natural.Length == 0 || !double.IsFinite(width) || natural.Max() <= width / natural.Length) return null;
            double total = natural.Sum();
            return [.. natural.Select(w => total <= width ? w + (width - total) / natural.Length : w * width / total)];
        }
        protected override Size MeasureOverride(Size available)
        {
            var items = InternalChildren.Cast<UIElement>().ToArray();
            foreach (var item in items) item.Measure(new(double.PositiveInfinity, available.Height));
            natural = [.. items.Select(i => i.DesiredSize.Width)];
            var size = base.MeasureOverride(available);
            if (Shares(available.Width) is not { } shares) return size;
            foreach (var (item, share) in items.Zip(shares)) item.Measure(new(share, available.Height));
            return new(Math.Min(available.Width, natural.Sum()), items.Max(i => i.DesiredSize.Height));
        }
        protected override Size ArrangeOverride(Size size)
        {
            if (Shares(size.Width) is not { } shares) return base.ArrangeOverride(size);
            double at = 0;
            foreach (var (item, share) in InternalChildren.Cast<UIElement>().Zip(shares)) { item.Arrange(new(at, 0, share, size.Height)); at += share; }
            return size;
        }
    }
    static Ellipse Swatch(string hex, double diameter = 24)
        => new Ellipse { Width = diameter, Height = diameter, Fill = C(hex), Stroke = SwatchStroke, StrokeThickness = 1 };
    static TextBlock Count(int number) => T(number.ToString(), 12, "Muted", true);
}
