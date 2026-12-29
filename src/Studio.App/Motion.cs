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
            Fade(layer, b.IsMouseOver ? 1 : 0, b.IsMouseOver ? 125 : 140);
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
        visual.RenderTransformOrigin = Platform.Desktop.Middle;
        visual.RenderTransform = transform;
        var scale = new DoubleAnimation(.91, 1, TimeSpan.FromMilliseconds(195))
        {
            EasingFunction = new BackEase { Amplitude = 1.5, EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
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
        var fade = Tween(visual.Opacity, .1, 120);
        fade.Completed += (_, _) => done();
        visual.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    internal static void Lift(UIElement visual, bool raised)
    {
        if (!Enabled)
        {
            if (visual.RenderTransform is TransformGroup) visual.RenderTransform = Transform.Identity;
            return;
        }
        ScaleTransform sc;
        TranslateTransform tr;
        if (visual.RenderTransform is TransformGroup { Children.Count: 2 } g &&
            g.Children[0] is ScaleTransform s0 && g.Children[1] is TranslateTransform t0)
        {
            sc = s0; tr = t0;
        }
        else
        {
            sc = new ScaleTransform(1, 1);
            tr = new TranslateTransform(0, 0);
            var group = new TransformGroup();
            group.Children.Add(sc);
            group.Children.Add(tr);
            visual.RenderTransformOrigin = Platform.Desktop.Middle;
            visual.RenderTransform = group;
        }
        double targetScale = raised ? 1.055 : 1.0;
        double targetY = raised ? -3.5 : 0;
        int ms = raised ? 140 : 160;
        sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(targetScale, TimeSpan.FromMilliseconds(ms)) { DecelerationRatio = .85 });
        sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(targetScale, TimeSpan.FromMilliseconds(ms)) { DecelerationRatio = .85 });
        tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(ms)) { DecelerationRatio = .85 });
    }

    internal static void SlideWidth(FrameworkElement element, double target, int milliseconds = 195)
    {
        double from = double.IsNaN(element.Width) ? element.ActualWidth : element.Width;
        if (!Enabled || from <= 0 || Math.Abs(from - target) < 1)
        {
            element.BeginAnimation(FrameworkElement.WidthProperty, null);
            element.Width = target;
            return;
        }
        // The final width stays underneath. An animation that was replaced still completes, and must not undo the new one.
        element.Width = target;
        element.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(milliseconds))
        {
            DecelerationRatio = .85,
            FillBehavior = FillBehavior.Stop
        });
    }
}
