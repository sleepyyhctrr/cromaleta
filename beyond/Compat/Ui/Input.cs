using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace System.Windows
{
    public delegate void RoutedEventHandler(object sender, RoutedEventArgs e);

    /// <summary>Lets an extension property accept <c>+=</c>, so WPF event names work on Avalonia controls.</summary>
    public readonly struct Hook<T>(Action<T> add)
    {
        readonly Action<T> add = add;
        public static Hook<T> operator +(Hook<T> hook, T handler) { hook.add(handler); return hook; }
    }

    public static class EventManager
    {
        public static void RegisterClassHandler(Type type, RoutedEvent routed, Delegate handler) =>
            routed.AddClassHandler(type, (sender, e) =>
            {
                if (handler is Input.MouseEventHandler mouse && e is PointerEventArgs p) mouse(sender!, new Input.MouseEventArgs(p));
                else if (handler is RoutedEventHandler plain) plain(sender!, e);
            }, RoutingStrategies.Direct | RoutingStrategies.Bubble, true);
    }
}

namespace System.Windows.Input
{
    public enum MouseButtonState { Released, Pressed }
    public delegate void MouseEventHandler(object sender, MouseEventArgs e);
    public delegate void MouseButtonEventHandler(object sender, MouseButtonEventArgs e);
    public delegate void MouseWheelEventHandler(object sender, MouseWheelEventArgs e);

    public class MouseEventArgs(PointerEventArgs inner)
    {
        internal PointerEventArgs Inner => inner;
        public bool Handled { get => inner.Handled; set => inner.Handled = value; }
        public object? OriginalSource => inner.Source;
        public object? Source => inner.Source;
        public Point GetPosition(Visual? relativeTo) => inner.GetPosition(relativeTo);
        public MouseButtonState LeftButton => inner.Properties.IsLeftButtonPressed ? MouseButtonState.Pressed : MouseButtonState.Released;
    }
    public class MouseButtonEventArgs(PointerEventArgs inner, MouseButton button, int clicks) : MouseEventArgs(inner)
    {
        public MouseButton ChangedButton => button;
        public int ClickCount => clicks;
    }
    public class MouseWheelEventArgs(PointerWheelEventArgs inner) : MouseEventArgs(inner)
    {
        // One notch is 120 units in WPF.
        public int Delta => (int)Math.Round(inner.Delta.Y * 120);
    }

    public static class Mouse
    {
        static PointerEventArgs? last;
        internal static PointerPressedEventArgs? Pressed { get; private set; }
        public static RoutedEvent MouseEnterEvent => InputElement.PointerEnteredEvent;
        public static RoutedEvent MouseLeaveEvent => InputElement.PointerExitedEvent;
        public static MouseButtonState LeftButton => last?.Properties.IsLeftButtonPressed == true ? MouseButtonState.Pressed : MouseButtonState.Released;
        public static IInputElement? Captured => last?.Pointer.Captured;
        public static Point GetPosition(Visual relativeTo) => last?.GetPosition(relativeTo) ?? default;
        internal static void Capture(InputElement element) => last?.Pointer.Capture(element);
        internal static void Release(InputElement element) { if (last?.Pointer is { } p && p.Captured == element) p.Capture(null); }

        // Class handlers run first: the most recent pointer event always answers "where is the mouse?".
        static Mouse()
        {
            InputElement.PointerMovedEvent.AddClassHandler<TopLevel>((_, e) => last = e, RoutingStrategies.Tunnel, true);
            InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>((_, e) => last = e, RoutingStrategies.Tunnel, true);
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, e) => { last = e; Pressed = e; }, RoutingStrategies.Tunnel, true);
        }
        internal static void Watch() { }
    }

    public static class Keyboard
    {
        static KeyModifiers modifiers;
        // Command is the primary modifier on a Mac, so every Ctrl shortcut answers to it as well.
        public static KeyModifiers Modifiers => OperatingSystem.IsMacOS() && modifiers.HasFlag(KeyModifiers.Meta)
            ? modifiers & ~KeyModifiers.Meta | KeyModifiers.Control : modifiers;
        static Key held, repeated;
        public static bool UsingKeyboard { get; private set; }
        internal static bool IsRepeat(Key key) => repeated == key;
        static WeakReference<TopLevel>? active;
        public static IInputElement? FocusedElement => active != null && active.TryGetTarget(out var root) ? root.FocusManager?.GetFocusedElement() : null;
        public static void Focus(IInputElement? element) => element?.Focus();
        // Class handlers run before those of any window, so a shortcut always sees the current modifiers.
        static Keyboard()
        {
            InputElement.KeyDownEvent.AddClassHandler<TopLevel>((_, e) => { UsingKeyboard = true; modifiers = e.KeyModifiers | Own(e.Key); repeated = held == e.Key ? e.Key : Key.None; held = e.Key; }, RoutingStrategies.Tunnel, true);
            InputElement.KeyUpEvent.AddClassHandler<TopLevel>((_, e) => { modifiers = e.KeyModifiers & ~Own(e.Key); held = repeated = Key.None; }, RoutingStrategies.Tunnel, true);
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, e) => { UsingKeyboard = false; modifiers = e.KeyModifiers; }, RoutingStrategies.Tunnel, true);
        }
        internal static void Watch(TopLevel root)
        {
            active ??= new(root);
            root.AddHandler(InputElement.GotFocusEvent, (_, _) => active = new(root), RoutingStrategies.Bubble, true);
            if (root is Avalonia.Controls.Window window) window.Activated += (_, _) => { active = new(root); modifiers = KeyModifiers.None; };
        }
        static KeyModifiers Own(Key key) => key switch
        {
            Key.LeftCtrl or Key.RightCtrl => KeyModifiers.Control, Key.LeftShift or Key.RightShift => KeyModifiers.Shift,
            Key.LeftAlt or Key.RightAlt => KeyModifiers.Alt, Key.LWin or Key.RWin => KeyModifiers.Meta, _ => KeyModifiers.None
        };
    }

    public static class Cursors
    {
        static Cursor Make(StandardCursorType type) => new(type);
        public static Cursor IBeam { get; } = Make(StandardCursorType.Ibeam);
        public static Cursor AppStarting { get; } = Make(StandardCursorType.AppStarting);
        public static Cursor Hand { get; } = Make(StandardCursorType.Hand);
        public static Cursor Cross { get; } = Make(StandardCursorType.Cross);
        public static Cursor Arrow { get; } = Make(StandardCursorType.Arrow);
        public static Cursor SizeAll { get; } = Make(StandardCursorType.SizeAll);
        public static Cursor SizeWE { get; } = Make(StandardCursorType.SizeWestEast);
        public static Cursor SizeNS { get; } = Make(StandardCursorType.SizeNorthSouth);
        public static Cursor SizeNWSE { get; } = Make(StandardCursorType.TopLeftCorner);
    }
}
