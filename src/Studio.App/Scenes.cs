using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Studio.App;

/// <summary>What the time machine and the Ideas page share. They are laid out as the studio is: a canvas, a strip
/// under it and the inspector at its side, with the title, the choices and the main action where the studio has them.</summary>
internal partial class MainWindow
{
    // The history was number 6. It is not used again: the numbers of the others stay.
    internal const int RulesPage = 5, TimePage = 8;
    internal bool Working => busy;
    Action? leavePage;
    internal string PageName(int index) => Pages[index];
    // The air of the inspector, as the studio measures it.
    double Air => InspectorDensity switch { 0 => 5, 1 => 11, _ => 15 };

    /// <summary>The canvas, its strip and the inspector.</summary>
    Grid Scene(FrameworkElement actions, FrameworkElement canvas, FrameworkElement strip, FrameworkElement inspect)
    {
        var main = new DockPanel { Margin = M(24, 0, 20, 12) };
        main.Children.Add(Docked(Gap(Split(T(Pages[page], !Orbit ? 30 : 26, "Text", true), actions), 0, 16, 0, 12), Dock.Top));
        main.Children.Add(Docked(Gap(strip, 0, 18), Dock.Bottom));
        main.Children.Add(canvas);
        // As the inspector of each layout.
        var side = Box(inspect, "Panel", 0, Atelier, Atelier ? 19 : Orbit ? 16 : 0);
        side.Margin = Atelier ? M(0, 6, 12, 12) : default;
        Grid.SetColumn(side, 1);
        var column = new ColumnDefinition();
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(), column }, Children = { main, side } };
        void Fit() => column.Width = new GridLength(ActualWidth is > 0 and < 1140 ? 304 : 346);
        grid.SizeChanged += (_, _) => Fit();
        Fit();
        return grid;
    }

    /// <summary>The inspector from top to bottom: its title, what can be chosen and what is done with it. The keyboard goes in the same order.</summary>
    Grid Inspect(FrameworkElement head, FrameworkElement body, FrameworkElement foot)
    {
        var scroll = Scroll(body);
        Grid.SetRow(scroll, 1); Grid.SetRow(foot, 2);
        return new Grid { RowDefinitions = { new() { Height = GridLength.Auto }, new(), new() { Height = GridLength.Auto } }, Children = { Gap(head, 18, Air + 4, 12, Air), scroll, foot } };
    }

    /// <summary>What there is to know before deciding and, under it, the decision. Without words it takes no room.</summary>
    Border Foot(TextBlock words, FootButtons buttons) => new() { Child = Gap(Stack(words, buttons), 18, 14, 18, Air + 3), BorderBrush = C("Line"), BorderThickness = M(0, 1) };

    // What is said there is also said aloud: it is where the page asks, and where it tells what has been done.
#if !AVALONIA
    static Style? wordsStyle;
    static readonly DependencyProperty SaidProperty = DependencyProperty.RegisterAttached("Said", typeof(string), typeof(MainWindow),
        new PropertyMetadata("", (d, e) => { if (d is TextBlock { IsLoaded: true } words && e.NewValue is string { Length: > 0 }) Appearance.Announce(words); }));
#endif
    static TextBlock Words(string id)
    {
        var words = Body(""); words.Foreground = C("Text");
        Spoken(words);
#if AVALONIA
        words.Style = (Style)words.FindResource("SceneWords");
#else
        words.Style = wordsStyle ??= (Style)System.Windows.Markup.XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="TextBlock">
             <Setter Property="Margin" Value="0,0,0,12"/>
             <Style.Triggers><Trigger Property="Text" Value=""><Setter Property="Height" Value="0"/><Setter Property="Margin" Value="0"/></Trigger></Style.Triggers>
            </Style>
            """);
#endif
        AutomationProperties.SetAutomationId(words, id);
        return words;
    }
    /// <summary>A screen reader says it each time that it changes.</summary>
    static void Spoken(TextBlock text)
    {
#if AVALONIA
        text.PropertyChanged += (_, e) =>
        {
            if (e.Property == Avalonia.Controls.TextBlock.TextProperty && text.IsLoaded && text.Text is { Length: > 0 }) Appearance.Announce(text);
        };
#else
        text.SetBinding(SaidProperty, new Binding(nameof(TextBlock.Text)) { RelativeSource = RelativeSource.Self });
#endif
        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
    }

    /// <summary>The buttons of the foot stand side by side and the main one takes what is left. If they do not fit, one under the other.</summary>
    internal sealed class FootButtons : Panel
    {
        const double Between = 8;
        internal UIElement? Main { get; set; }
        internal void Clear() { Children.Clear(); Main = null; }
        double Row() => Children.Cast<UIElement>().Sum(c => c.DesiredSize.Width) + Between * Math.Max(0, Children.Count - 1);
        protected override Size MeasureOverride(Size available)
        {
            foreach (UIElement child in Children) child.Measure(new(double.PositiveInfinity, available.Height));
            if (Children.Count == 0) return default;
            bool row = Row() <= available.Width;
            double tall = row ? Children.Cast<UIElement>().Max(c => c.DesiredSize.Height) : Children.Cast<UIElement>().Sum(c => c.DesiredSize.Height) + Between * (Children.Count - 1);
#if AVALONIA
            // The parent rounds its final slot to pixels. Advertise enough width for the row after that rounding.
            return new(double.IsFinite(available.Width) ? available.Width : Math.Ceiling(Row()), tall);
#else
            return new(double.IsFinite(available.Width) ? available.Width : Row(), tall);
#endif
        }
        protected override Size ArrangeOverride(Size size)
        {
            if (Children.Count == 0) return size;
            double spare = size.Width - Row(), at = 0;
            foreach (UIElement child in Children)
            {
                if (spare < 0) { child.Arrange(new(0, at, size.Width, child.DesiredSize.Height)); at += child.DesiredSize.Height + Between; continue; }
                double wide = child.DesiredSize.Width + (Main == null ? spare / Children.Count : child == Main ? spare : 0);
                child.Arrange(new(at, 0, wide, size.Height)); at += wide + Between;
            }
            return size;
        }
    }

    /// <summary>What is done now and then, at the head of the page: as quiet as the focus mode of the studio.</summary>
    static Button HeadAction(FrameworkElement icon, string text, string name, string id, Action act)
    {
        var button = B(H(icon, Gap(T(text, 13, "Muted", true), 8)), act, name);
        button.Height = 31; button.Padding = M(10, 0, 10, 0);
        AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    /// <summary>A second action.</summary>
    static Button SideButton(string text, string id, Action act, double height = 42)
    {
        var button = B(T(text, 13, "Text", true), act, text, "Field");
        button.Height = height; button.Padding = M(14, 0, 14, 0); button.BorderBrush = C("Line"); button.ToolTip = null;
        AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    /// <summary>The main action of a page.</summary>
    static Button GoButton(string text, string id, Action act)
    {
        var button = ActionButton(text, "\uE73E", act, true);
        button.Height = 42; button.ToolTip = null;
        // The question comes where the button was. The second half of a double click is not an answer.
        button.PreviewMouseLeftButtonDown += (_, e) => e.Handled = e.ClickCount > 1;
        AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    /// <summary>A value that leads to more, inside a row of the inspector.</summary>
    static Button RowLink(string text, string name, string id, Action act, bool call = false, string glyph = "\uE76C")
    {
        var button = B(H(T(text, 12.5, call ? "Accent" : "Muted", call), Gap(I(glyph, 9, call ? "Accent" : "Muted"), 3)), act, name);
        button.Height = 28; button.Padding = M(8, 0, 5, 0);
        AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    /// <summary>One thing that can be left out: its name, what goes with it and its switch. What it is about is told on asking; only what changes a decision is in sight.</summary>
    FrameworkElement SwitchRow(string text, string id, string? help, string? note, bool on, bool can, FrameworkElement? extra, Action<CheckBox> act)
    {
        var box = new CheckBox { Content = text, IsChecked = on, IsEnabled = can, Style = (Style)FindResource("PreferenceSwitch"), Height = 38, ToolTip = help };
        if (!can) Dim(box);
        ToolTipService.SetShowOnDisabled(box, true);
        AutomationProperties.SetName(box, text); AutomationProperties.SetAutomationId(box, id); AutomationProperties.SetHelpText(box, note ?? help ?? "");
        box.Click += (_, _) => act(box);
        var row = new Grid { Children = { box } };
        if (extra != null) { extra.HorizontalAlignment = HorizontalAlignment.Right; extra.VerticalAlignment = VerticalAlignment.Center; extra.Margin = M(0, 0, 52); row.Children.Add(extra); }
        if (note == null) return row;
        var words = T(note, 12, "Muted"); words.TextWrapping = TextWrapping.Wrap; words.TextTrimming = TextTrimming.None; words.LineHeight = 17;
        return Stack(row, Gap(words, 9, -3, 52, 8));
    }

    // What cannot be chosen now steps back. In high contrast Windows has a colour for it.
    static void Dim(FrameworkElement row) { if (!Appearance.IsHighContrast) row.Opacity = .45; else Platform.Desktop.ControlForeground(row, C("Muted")); }

    static Style? dockPill;
    /// <summary>One tool of a dock, drawn as those of the studio.</summary>
    static RadioButton DockPill(string? stroke, string text, string group, string id, bool on, Action chosen)
    {
        var row = H();
        if (stroke != null)
        {
            var icon = (VectorPath)StrokeIcon(stroke, 15, "Muted");
#if AVALONIA
            icon.Bind(Avalonia.Controls.Shapes.Shape.StrokeProperty, new Avalonia.Data.Binding(nameof(Foreground)) { RelativeSource = new(Avalonia.Data.RelativeSourceMode.FindAncestor) { AncestorType = typeof(RadioButton) } });
#else
            icon.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RadioButton), 1) });
#endif
            row.Children.Add(Gap(icon, 0, 0, 6));
        }
        row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        var item = new RadioButton { Content = row, GroupName = group, IsChecked = on, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = M(1, 0, 1), Style = dockPill ??= PillStyle() };
        AutomationProperties.SetName(item, text); AutomationProperties.SetAutomationId(item, id);
        item.Checked += (_, _) => chosen();
        return item;
    }

    // Only the chosen one has a ground. The others are words, or icons, without a box around them.
#if AVALONIA
    static Style PillStyle() => (Style)App.Current!.Resources["DockPill"]!;
#else
    static Style PillStyle() => (Style)System.Windows.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="RadioButton">
         <Setter Property="Foreground" Value="{DynamicResource Muted}"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
         <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RadioButton">
          <Border x:Name="b" Height="37" Padding="9,0" Background="Transparent" BorderBrush="Transparent" BorderThickness="1" CornerRadius="12"><ContentPresenter VerticalAlignment="Center" HorizontalAlignment="Center"/></Border>
          <ControlTemplate.Triggers>
           <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="{DynamicResource Hover}"/></Trigger>
           <Trigger Property="IsChecked" Value="True"><Setter TargetName="b" Property="Background" Value="{DynamicResource Tint}"/><Setter Property="Foreground" Value="{DynamicResource Accent}"/></Trigger>
           <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
          </ControlTemplate.Triggers>
         </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);

#endif

    /// <summary>What does not fit in the width of the canvas is reached with the wheel or the arrows, and fades where it goes on.</summary>
    static ScrollViewer Shelf(FrameworkElement content, Action<double> fit)
    {
        var shelf = new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.HorizontalOnly, Focusable = false };
        shelf.PreviewMouseWheel += (_, e) => { if (shelf.ScrollableWidth < 2) return; shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset - e.Delta * .5); e.Handled = true; };
        void Fade()
        {
            double wide = shelf.ActualWidth, left = shelf.HorizontalOffset, right = shelf.ScrollableWidth - left;
            shelf.OpacityMask = shelf.ScrollableWidth < 2 || wide < 60 ? null : new LinearGradientBrush([new(left < 1 ? Colors.Black : Colors.Transparent, 0), new(Colors.Black, 36 / wide), new(Colors.Black, 1 - 36 / wide), new(right < 1 ? Colors.Black : Colors.Transparent, 1)], 0);
        }
        shelf.SizeChanged += (_, _) => { if (shelf.ActualWidth > 60) fit(shelf.ActualWidth); Fade(); };
        shelf.ScrollChanged += (_, _) => Fade();
        return shelf;
    }

    /// <summary>A strip or a few rows of things to choose are one stop for the tab key, which comes in by the chosen one, and the arrows walk along them.</summary>
    static T Walk<T>(T strip, int columns = 0) where T : Panel
    {
        KeyboardNavigation.SetTabNavigation(strip, KeyboardNavigationMode.Once);
        strip.PreviewKeyDown += (_, e) =>
        {
            var items = strip.Children.OfType<Button>().ToList();
            int at = items.FindIndex(c => c.IsKeyboardFocused), next = e.Key switch { KeyCode.Right => at + 1, KeyCode.Left => at - 1, KeyCode.Home => 0, KeyCode.End => items.Count - 1,
                KeyCode.Down when columns > 0 => at + columns, KeyCode.Up when columns > 0 => at - columns, _ => -1 };
            if (at < 0 || next < 0 || next >= items.Count) return;
            items[next].Focus(); items[next].BringIntoView(); e.Handled = true;
        };
        return strip;
    }
}
