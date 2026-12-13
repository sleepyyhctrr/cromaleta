using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Studio.App;

// Animate rendered pixels only. Never rebuild a panel or rasterize an icon on an animation tick.
internal static class Motion
{
    internal static int Mode { get; set; }
    internal static bool Allowed(bool systemAnimation, bool highContrast, int mode = 0)
        => !highContrast && (mode == 1 || (mode == 0 && systemAnimation));
    internal static bool Enabled => Allowed(SystemParameters.ClientAreaAnimation, SystemParameters.HighContrast, Mode);

    static DoubleAnimation Tween(double from, double to, int milliseconds)
        => new(from, to, TimeSpan.FromMilliseconds(milliseconds))
        {
            DecelerationRatio = .8, FillBehavior = FillBehavior.Stop
        };

    internal static void Register()
    {
        EventManager.RegisterClassHandler(typeof(CheckBox), CheckBox.ClickEvent, new RoutedEventHandler((sender, _) =>
        {
            if (sender is CheckBox { IsLoaded: true } check && check.Template?.FindName("box", check) is Border mark)
                Select(mark);
        }));
        EventManager.RegisterClassHandler(typeof(Button), Mouse.MouseEnterEvent, new MouseEventHandler(Hover));
        EventManager.RegisterClassHandler(typeof(Button), Mouse.MouseLeaveEvent, new MouseEventHandler(Hover));
    }
    static void Hover(object sender, MouseEventArgs e)
    {
        if (sender is Button { IsLoaded: true } b && b.Template?.FindName("hover", b) is Border layer)
            Fade(layer, b.IsMouseOver ? 1 : 0, b.IsMouseOver ? 85 : 105);
    }
    internal static void Fade(UIElement element, double target, int milliseconds)
    {
        double from = element.Opacity;
        element.Opacity = target;
        element.BeginAnimation(UIElement.OpacityProperty, Enabled && from != target ? Tween(from, target, milliseconds) : null);
    }

    internal static void Enter(UIElement visual, int distance = 5)
    {
        if (!Enabled) return;
        var offset = new TranslateTransform();
        visual.RenderTransform = offset;
        offset.BeginAnimation(TranslateTransform.YProperty, Tween(distance, 0, 140));
        visual.BeginAnimation(UIElement.OpacityProperty, Tween(.64, 1, 125));
    }
    internal static void Select(UIElement visual)
    {
        if (!Enabled) return;
        var transform = new ScaleTransform();
        visual.RenderTransformOrigin = new Point(.5, .5);
        visual.RenderTransform = transform;
        var scale = Tween(.86, 1, 130);
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
    }
    internal static void Blend(Image ghost, ImageSource previous)
    {
        if (!Enabled) return;
        ghost.Source = previous;
        ghost.Visibility = Visibility.Visible;
        var fade = Tween(1, 0, 145);
        fade.Completed += (_, _) =>
        {
            if (ReferenceEquals(ghost.Source, previous))
            {
                ghost.Visibility = Visibility.Collapsed;
                ghost.Source = null;
            }
        };
        ghost.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    internal static void Leave(UIElement visual, Action done)
    {
        if (!Enabled) { done(); return; }
        var fade = Tween(visual.Opacity, .1, 85);
        fade.Completed += (_, _) => done();
        visual.BeginAnimation(UIElement.OpacityProperty, fade);
    }
}
