using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Windows.Input;

namespace System.Windows
{
    public enum Visibility { Visible, Hidden, Collapsed }

    public static class ElementExtensions
    {
        sealed class Slot { public bool Hidden; public Avalonia.Media.Geometry? Clip; public bool TabStop; }
        static readonly AttachedProperty<Slot?> SlotProperty = AvaloniaProperty.RegisterAttached<Control, Slot?>("Slot", typeof(ElementExtensions));

        static void OnPress(Control c, MouseButtonEventHandler h, RoutingStrategies route) => c.AddHandler(InputElement.PointerPressedEvent, (s, e) =>
        {
            if (e.GetCurrentPoint(null).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed)
                h(s!, new MouseButtonEventArgs(e, MouseButton.Left, e.ClickCount));
        }, route);
        static void OnRelease(Control c, MouseButtonEventHandler h, RoutingStrategies route) => c.AddHandler(InputElement.PointerReleasedEvent, (s, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) h(s!, new MouseButtonEventArgs(e, MouseButton.Left, 1));
        }, route);
        static void OnRightRelease(Control c, MouseButtonEventHandler h, RoutingStrategies route) => c.AddHandler(InputElement.PointerReleasedEvent, (s, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Right) h(s!, new MouseButtonEventArgs(e, MouseButton.Right, 1));
        }, route);
        static void OnDrag(Control c, RoutedEvent<Avalonia.Input.DragEventArgs> type, DragEventHandler h, RoutingStrategies route) =>
            c.AddHandler(type, (s, e) => h(s!, new(e)), (type.RoutingStrategies & route) != 0 ? route : type.RoutingStrategies);
        static void OnChanged(Control c, AvaloniaProperty property, EventHandler h) =>
            c.PropertyChanged += (s, e) => { if (e.Property == property) h(s, EventArgs.Empty); };

        extension(Control c)
        {
            public Visibility Visibility
            {
                get => !c.IsVisible ? Visibility.Collapsed : c.GetValue(SlotProperty)?.Hidden == true ? Visibility.Hidden : Visibility.Visible;
                set
                {
                    c.IsVisible = value != Visibility.Collapsed;
                    var slot = c.GetValue(SlotProperty);
                    if (value == Visibility.Hidden)
                    {
                        // Hidden keeps its place. An empty clip hides it from view and from the pointer, and leaves Opacity alone.
                        if (slot is { Hidden: true }) return;
                        c.SetValue(SlotProperty, new Slot { Hidden = true, Clip = c.Clip, TabStop = KeyboardNavigation.GetIsTabStop(c) });
                        c.Clip = new Avalonia.Media.RectangleGeometry();
                        KeyboardNavigation.SetIsTabStop(c, false);
                    }
                    else if (slot is { Hidden: true })
                    {
                        c.Clip = slot.Clip;
                        KeyboardNavigation.SetIsTabStop(c, slot.TabStop);
                        slot.Hidden = false;
                    }
                }
            }
            public Avalonia.Controls.ITemplate<Control>? FocusVisualStyle { get => c.FocusAdorner; set => c.FocusAdorner = value; }
            public Hook<EventHandler<CancelRoutedEventArgs>> ToolTipOpening { get => new(h => Avalonia.Controls.ToolTip.AddToolTipOpeningHandler(c, h)); set { } }
            public object? ToolTip { get => Avalonia.Controls.ToolTip.GetTip(c); set => Avalonia.Controls.ToolTip.SetTip(c, value); }
            public ControlTheme? Style { get => c.Theme; set => c.Theme = value; }
            public double ActualWidth => c.Bounds.Width;
            public double ActualHeight => c.Bounds.Height;
            public Size RenderSize => c.Bounds.Size;
            public bool IsMouseOver => c.IsPointerOver;
            public bool IsKeyboardFocused => c.IsFocused;
            public bool IsMouseCaptured => Mouse.Captured == c;
            public bool SnapsToDevicePixels { get => true; set { } }
            public bool AllowDrop { get => DragDrop.GetAllowDrop(c); set => DragDrop.SetAllowDrop(c, value); }
            public bool CaptureMouse() { Mouse.Capture(c); return true; }
            public void ReleaseMouseCapture() => Mouse.Release(c);
            public object FindResource(string key) => c.TryFindResource(key, out var value) && value != null || Avalonia.Application.Current!.TryGetResource(key, null, out value) && value != null
                ? value : throw new KeyNotFoundException(key);
            public void BringIntoView() => Avalonia.Controls.ControlExtensions.BringIntoView(c);
            public Point TranslatePoint(Point p, Control to) => Avalonia.VisualExtensions.TranslatePoint(c, p, to) ?? new Point(double.NaN, double.NaN);

            public Hook<MouseEventHandler> MouseEnter { get => new(h => c.PointerEntered += (s, e) => h(s!, new(e))); set { } }
            public Hook<MouseEventHandler> MouseLeave { get => new(h => c.PointerExited += (s, e) => h(s!, new(e))); set { } }
            public Hook<MouseEventHandler> MouseMove { get => new(h => c.PointerMoved += (s, e) => h(s!, new(e))); set { } }
            public Hook<MouseEventHandler> PreviewMouseMove { get => new(h => c.AddHandler(InputElement.PointerMovedEvent, (s, e) => h(s!, new(e)), RoutingStrategies.Tunnel)); set { } }
            public Hook<MouseButtonEventHandler> MouseLeftButtonDown { get => new(h => OnPress(c, h, RoutingStrategies.Bubble)); set { } }
            public Hook<MouseButtonEventHandler> PreviewMouseLeftButtonDown { get => new(h => OnPress(c, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<MouseButtonEventHandler> MouseLeftButtonUp { get => new(h => OnRelease(c, h, RoutingStrategies.Bubble)); set { } }
            public Hook<MouseButtonEventHandler> PreviewMouseLeftButtonUp { get => new(h => OnRelease(c, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<MouseButtonEventHandler> MouseRightButtonDown { get => new(h => c.AddHandler(InputElement.PointerPressedEvent, (s, e) =>
            {
                if (e.GetCurrentPoint(null).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed) h(s!, new(e, MouseButton.Right, e.ClickCount));
            })); set { } }
            public Hook<MouseButtonEventHandler> MouseRightButtonUp { get => new(h => OnRightRelease(c, h, RoutingStrategies.Bubble)); set { } }
            public Hook<MouseButtonEventHandler> PreviewMouseRightButtonUp { get => new(h => OnRightRelease(c, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<MouseWheelEventHandler> MouseWheel { get => new(h => c.PointerWheelChanged += (s, e) => h(s!, new(e))); set { } }
            public Hook<MouseWheelEventHandler> PreviewMouseWheel { get => new(h => c.AddHandler(InputElement.PointerWheelChangedEvent, (s, e) => h(s!, new(e)), RoutingStrategies.Tunnel)); set { } }
            public Hook<EventHandler> LostMouseCapture { get => new(h => c.PointerCaptureLost += (s, _) => h(s, EventArgs.Empty)); set { } }
            public Hook<EventHandler<KeyEventArgs>> PreviewKeyDown { get => new(h => c.AddHandler(InputElement.KeyDownEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<EventHandler<KeyEventArgs>> PreviewKeyUp { get => new(h => c.AddHandler(InputElement.KeyUpEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<EventHandler> LostKeyboardFocus { get => new(h => c.LostFocus += (s, _) => h(s, EventArgs.Empty)); set { } }
            public Hook<EventHandler> GotKeyboardFocus { get => new(h => c.GotFocus += (s, _) => h(s, EventArgs.Empty)); set { } }
            public Hook<EventHandler> IsKeyboardFocusedChanged { get => new(h => OnChanged(c, InputElement.IsFocusedProperty, h)); set { } }
            public Hook<EventHandler> IsKeyboardFocusWithinChanged { get => new(h => OnChanged(c, InputElement.IsKeyboardFocusWithinProperty, h)); set { } }
            public Hook<EventHandler> IsVisibleChanged { get => new(h => OnChanged(c, Visual.IsVisibleProperty, h)); set { } }
            public Hook<DragEventHandler> PreviewDragOver { get => new(h => OnDrag(c, DragDrop.DragOverEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<DragEventHandler> PreviewDragEnter { get => new(h => OnDrag(c, DragDrop.DragEnterEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<DragEventHandler> PreviewDragLeave { get => new(h => OnDrag(c, DragDrop.DragLeaveEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<DragEventHandler> DragEnter { get => new(h => OnDrag(c, DragDrop.DragEnterEvent, h, RoutingStrategies.Bubble)); set { } }
            public Hook<DragEventHandler> DragLeave { get => new(h => OnDrag(c, DragDrop.DragLeaveEvent, h, RoutingStrategies.Bubble)); set { } }
            public Hook<DragEventHandler> PreviewDrop { get => new(h => OnDrag(c, DragDrop.DropEvent, h, RoutingStrategies.Tunnel)); set { } }
            public Hook<DragEventHandler> Drop { get => new(h => c.AddHandler(DragDrop.DropEvent, (s, e) => h(s!, new(e)))); set { } }
        }
        extension(Avalonia.Interactivity.Interactive target)
        {
            public void AddHandler(RoutedEvent routed, RoutedEventHandler handler, bool handledToo = false) =>
                target.AddHandler(routed, (Delegate)(EventHandler<RoutedEventArgs>)((s, e) => handler(s!, e)), RoutingStrategies.Direct | RoutingStrategies.Bubble, handledToo);
            public void AddHandler(RoutedEvent<VectorEventArgs> routed, DragStartedEventHandler handler, bool handledToo) =>
                target.AddHandler(routed, (s, e) => handler(s!, e), RoutingStrategies.Bubble, handledToo);
            public void AddHandler(RoutedEvent<VectorEventArgs> routed, DragCompletedEventHandler handler, bool handledToo) =>
                target.AddHandler(routed, (s, e) => handler(s!, e), RoutingStrategies.Bubble, handledToo);
        }
        extension(RoutedEventArgs e) { public object? OriginalSource => e.Source; }
        extension(VectorEventArgs e)
        {
            public double HorizontalChange => e.Vector.X;
            public double VerticalChange => e.Vector.Y;
        }
        extension(Panel panel)
        {
            public Avalonia.Controls.Controls InternalChildren => panel.Children;
            public static void SetZIndex(Control element, int value) => element.ZIndex = value;
        }
        extension(Button button)
        {
            public Hook<MouseButtonEventHandler> MouseDoubleClick
            {
                get => new(h => button.AddHandler(InputElement.PointerPressedEvent, (s, e) =>
                {
                    if (e.ClickCount == 2 && e.Properties.IsLeftButtonPressed) h(s!, new MouseButtonEventArgs(e, MouseButton.Left, 2));
                }, RoutingStrategies.Tunnel));
                set { }
            }
        }
        extension(ToggleButton box)
        {
            public Hook<RoutedEventHandler> Checked { get => new(h => box.IsCheckedChanged += (s, e) => { if (box.IsChecked == true) h(s!, e); }); set { } }
            public Hook<RoutedEventHandler> Unchecked { get => new(h => box.IsCheckedChanged += (s, e) => { if (box.IsChecked == false) h(s!, e); }); set { } }
        }
        extension(ScrollViewer view)
        {
            public bool CanContentScroll { get => false; set { } }
            public Controls.PanningMode PanningMode { get => default; set { } }
            public double HorizontalOffset => view.Offset.X;
            public double ViewportWidth => view.Viewport.Width;
            public double ScrollableWidth => Math.Max(0, view.Extent.Width - view.Viewport.Width);
            public double ExtentHeight => view.Extent.Height;
            public void ScrollToHorizontalOffset(double value) => view.Offset = view.Offset.WithX(value);
            public void ScrollToRightEnd() => view.ScrollToHorizontalOffset(view.ScrollableWidth);
            public double VerticalOffset => view.Offset.Y;
            public double ViewportHeight => view.Viewport.Height;
            public double ScrollableHeight => Math.Max(0, view.Extent.Height - view.Viewport.Height);
            // WPF queues the offset until the content has been measured.
            public void ScrollToVerticalOffset(double value)
            {
                view.Offset = view.Offset.WithY(value);
                if (Math.Abs(view.Offset.Y - value) > .5) Dispatcher.UIThread.Post(() => view.Offset = view.Offset.WithY(value), DispatcherPriority.Loaded);
            }
            public void ScrollToTop() => view.Offset = view.Offset.WithY(0);
        }
        extension(Avalonia.Controls.TextBox box)
        {
            public Hook<EventHandler> SelectionChanged
            {
                get => new(h => box.PropertyChanged += (s, e) =>
                {
                    if (e.Property == Avalonia.Controls.TextBox.SelectionStartProperty || e.Property == Avalonia.Controls.TextBox.SelectionEndProperty) h(s, EventArgs.Empty);
                });
                set { }
            }
            public void Select(int start, int length) { box.SelectionStart = start; box.SelectionEnd = start + length; }
            public Rect GetRectFromCharacterIndex(int index, bool trailingEdge = false)
            {
                var presenter = box.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.TextPresenter>().FirstOrDefault();
                if (presenter == null) return default;
                var hit = presenter.TextLayout.HitTestTextPosition(index);
                var edge = new Point(trailingEdge ? hit.Right : hit.Left, hit.Top);
                var position = Avalonia.VisualExtensions.TranslatePoint(presenter, edge, box) ?? edge;
                return new Rect(position, new Size(0, hit.Height));
            }
        }
        extension(ScrollChangedEventArgs e)
        {
            public double VerticalChange => e.OffsetDelta.Y;
            public double ViewportHeightChange => e.ViewportDelta.Y;
        }
        extension(Avalonia.Input.KeyboardNavigation)
        {
            public static void SetDirectionalNavigation(Control target, KeyboardNavigationMode mode)
            {
                if (mode == KeyboardNavigationMode.Cycle)
                    XYFocus.SetNavigationModes(target, XYFocusNavigationModes.Keyboard);
            }
        }
        extension(Dispatcher dispatcher)
        {
            public DispatcherOperation BeginInvoke(DispatcherPriority priority, Action action) => dispatcher.InvokeAsync(action, priority);
        }
        extension(Slider slider) { public bool IsMoveToPointEnabled { get => true; set { } } }
        extension(ListBox list)
        {
            public ControlTheme? ItemContainerStyle { get => list.ItemContainerTheme; set => list.ItemContainerTheme = value; }
        }
        extension(Avalonia.Controls.Templates.IControlTemplate template)
        {
            public object? FindName(string name, TemplatedControl owner) => owner.GetVisualDescendants().OfType<Control>().FirstOrDefault(x => x.Name == name);
        }
        extension(Avalonia.Controls.Shapes.Path path)
        {
            public Avalonia.Media.PenLineCap StrokeStartLineCap { get => path.StrokeLineCap; set => path.StrokeLineCap = value; }
            public Avalonia.Media.PenLineCap StrokeEndLineCap { get => path.StrokeLineCap; set => path.StrokeLineCap = value; }
            public Avalonia.Media.PenLineJoin StrokeLineJoin { get => path.StrokeJoin; set => path.StrokeJoin = value; }
        }
        extension(Avalonia.Controls.Shapes.Line line)
        {
            public Avalonia.Media.PenLineCap StrokeDashCap { get => line.StrokeLineCap; set => line.StrokeLineCap = value; }
            public double X1 { get => line.StartPoint.X; set => line.StartPoint = line.StartPoint.WithX(value); }
            public double Y1 { get => line.StartPoint.Y; set => line.StartPoint = line.StartPoint.WithY(value); }
            public double X2 { get => line.EndPoint.X; set => line.EndPoint = line.EndPoint.WithX(value); }
            public double Y2 { get => line.EndPoint.Y; set => line.EndPoint = line.EndPoint.WithY(value); }
        }
        extension(Dispatcher dispatcher)
        {
            public DispatcherOperation BeginInvoke(Action action, DispatcherPriority priority = default) => dispatcher.InvokeAsync(action, priority);
        }
        extension(Avalonia.Controls.Image image)
        {
            public Media.ImageSource? Picture => image.Source as Media.ImageSource;
        }
    }

    public delegate void DragEventHandler(object sender, DragEventArgs e);
    public sealed class DragEventArgs(Avalonia.Input.DragEventArgs inner)
    {
        public bool Handled { get => inner.Handled; set => inner.Handled = value; }
        public DragDropEffects Effects { get => inner.DragEffects; set => inner.DragEffects = value; }
        public Point GetPosition(Avalonia.Visual relativeTo) => inner.GetPosition(relativeTo);
        public DataObject Data { get; } = new(inner.DataTransfer);
    }
    public static class DataFormats { public const string FileDrop = "FileDrop", Bitmap = "Bitmap"; }
    public interface IDataObject
    {
        bool GetDataPresent(string format);
        object? GetData(string format);
    }
    public sealed class DataObject(IDataTransfer data) : IDataObject
    {
        public bool GetDataPresent(string format) => format == DataFormats.FileDrop && data.Contains(DataFormat.File);
        public object? GetData(string format)
        {
            if (format != DataFormats.FileDrop) return null;
            return LocalPaths(data.TryGetFiles());
        }
        public static string[]? LocalPaths(IEnumerable<Avalonia.Platform.Storage.IStorageItem>? files)
        {
            return files?.Select(f => f.Path is { IsAbsoluteUri: true, IsFile: true } uri ? uri.LocalPath : null)
                .OfType<string>().Select(p => p.Length > 1 ? IO.Path.TrimEndingDirectorySeparator(p) : p).ToArray();
        }
    }
    public delegate void DragStartedEventHandler(object sender, VectorEventArgs e);
    public delegate void DragCompletedEventHandler(object sender, VectorEventArgs e);
}

namespace System.Windows.Controls
{
    public enum PanningMode { None, VerticalOnly, HorizontalOnly }
    public static class ToolTipService
    {
        public static void SetShowOnDisabled(Control control, bool enabled) => Avalonia.Controls.ToolTip.SetShowOnDisabled(control, enabled);
    }

    // Source and Picture share the bitmap type used by the renderer.
    public class Image : Avalonia.Controls.Image
    {
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Image);
        protected override Size MeasureCore(Size available) => WpfLayout.Measure(this, available, MeasureOverride);
        protected override void ArrangeCore(Rect final) => Bounds = WpfLayout.Arrange(this, final, ArrangeOverride, Bounds);
        public new Media.ImageSource? Source { get => base.Source as Media.ImageSource; set => base.Source = value; }
    }

    /// <summary>An element that draws itself with the shared drawing context.</summary>
    public abstract class DrawnElement : Control
    {
        public sealed override void Render(Avalonia.Media.DrawingContext context)
        {
            var group = new Media.DrawingGroup();
            using (var dc = group.Open()) OnRender(dc);
            context.Custom(new Media.SkiaDrawing(group, new Rect(Bounds.Size), new Rect(Bounds.Size), new Rect(Bounds.Size)));
        }
        public double ActualWidth => Bounds.Width;
        public double ActualHeight => Bounds.Height;
        public object FindResource(string key) => ElementExtensions.FindResource(this, key);
        public object? ToolTip { get => Avalonia.Controls.ToolTip.GetTip(this); set => Avalonia.Controls.ToolTip.SetTip(this, value); }
        public bool IsKeyboardFocused => IsFocused;
        public bool IsMouseCaptured => Mouse.Captured == this;
        public bool CaptureMouse() { Mouse.Capture(this); return true; }
        public void ReleaseMouseCapture() => Mouse.Release(this);
        public Hook<EventHandler> IsKeyboardFocusedChanged { get => ElementExtensions.get_IsKeyboardFocusedChanged(this); set { } }
        protected abstract void OnRender(Media.DrawingContext dc);
        protected virtual void OnMouseLeftButtonDown(MouseButtonEventArgs e) { }
        protected virtual void OnMouseMove(MouseEventArgs e) { }
        protected virtual void OnMouseLeftButtonUp(MouseButtonEventArgs e) { }
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Properties.IsLeftButtonPressed) OnMouseLeftButtonDown(new(e, MouseButton.Left, e.ClickCount));
        }
        protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); OnMouseMove(new(e)); }
        protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); OnMouseLeftButtonUp(new(e, e.InitialPressMouseButton, 1)); }
        protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
        protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
    }
}

namespace System.Windows.Controls.Primitives
{
    public enum PlacementMode { Bottom, Top, Left, Right, MousePoint }
    public enum PopupAnimation { None, Fade }
    public class Popup : Avalonia.Controls.Primitives.Popup
    {
        public Popup() { IsLightDismissEnabled = true; WindowManagerAddShadowHint = false; }
        protected override Type StyleKeyOverride => typeof(Avalonia.Controls.Primitives.Popup);
        public bool AllowsTransparency { get; set; }
        public PopupAnimation PopupAnimation { get; set; }
        public bool StaysOpen { get => !IsLightDismissEnabled; set => IsLightDismissEnabled = !value; }
        // Bottom lines up the left edges in WPF. Avalonia would centre the popup.
        public new PlacementMode Placement
        {
            get;
            set
            {
                field = value;
                base.Placement = value switch
                {
                    PlacementMode.MousePoint => Avalonia.Controls.PlacementMode.Pointer,
                    PlacementMode.Top => Avalonia.Controls.PlacementMode.TopEdgeAlignedLeft,
                    PlacementMode.Left => Avalonia.Controls.PlacementMode.LeftEdgeAlignedTop,
                    PlacementMode.Right => Avalonia.Controls.PlacementMode.RightEdgeAlignedTop,
                    _ => Avalonia.Controls.PlacementMode.BottomEdgeAlignedLeft
                };
            }
        }
        public new bool IsOpen
        {
            get => base.IsOpen;
            set
            {
                // Styles and resources reach the content through the logical tree.
                if (value && Parent == null && PlacementTarget is { } target) ((Avalonia.Controls.ISetLogicalParent)this).SetParent(target);
                base.IsOpen = value;
                if (value && PopupAnimation == PopupAnimation.Fade && Child is { } child)
                    child.BeginAnimation(Visual.OpacityProperty, new Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { FillBehavior = Media.Animation.FillBehavior.Stop });
            }
        }
    }
}
