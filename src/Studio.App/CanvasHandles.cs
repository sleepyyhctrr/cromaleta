using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Studio.Art;
using KeyCode = System.Windows.Input.Key;

namespace Studio.App;

internal partial class MainWindow
{
    enum Handle { Move, Rotate, Resize }

    // Work in the renderer's 256-unit space regardless of monitor DPI or Viewbox scale.
    static Point Anchor(Layer target, Placement p) => target == Layer.Badge
        ? new Point(201 + p.X, 193 + p.Y) : new Point(128 + p.X, 151 + p.Y);

    static Placement TransformLayer(Handle handle, Layer target, Placement initial, Point from, Point to)
    {
        if (from == to) return initial;
        var center = Anchor(target, initial);
        var a = from - center;
        var b = to - center;
        if (handle == Handle.Move) return initial with
        {
            X = Math.Clamp(initial.X + to.X - from.X, -128, 128),
            Y = Math.Clamp(initial.Y + to.Y - from.Y, -128, 128)
        };
        if (a.Length < .1 || b.Length < .1) return initial;
        return handle == Handle.Rotate
            ? initial with { Angle = Math.IEEERemainder(initial.Angle + Vector.AngleBetween(a, b), 360) }
            : initial with { Scale = Math.Clamp(initial.Scale * b.Length / a.Length, .1, 3) };
    }

    // Button already owns mouse capture. A click keeps the automatic corner placement.
    // A longer drag only previews its new placement until the pointer is released over the art.
    void EnableStickerDrop(Button button, string symbol)
    {
        Point down = default;
        bool dragging = false;
        Design? proposed = null;
        void End(bool commit)
        {
            if (!dragging) return;
            dragging = false;
            cancelGesture = null;
            button.ReleaseMouseCapture();
            if (canvasPreview?.Parent is Grid board && board.Children.Count > 1)
                board.Children[^1].Visibility = Visibility.Visible;
            if (commit && proposed != null) Edit(proposed);
            else
            {
                if (canvasPreview != null) canvasPreview.Source = Painter.Draw(D, StudioResolution);
                refreshCanvas?.Invoke();
            }
            proposed = null;
        }

        void Preview(Point at, Image art)
        {
            var p = StickerPosition;
            if (ExtraIndex(D) < 0 && D.GlyphStyle != GlyphStyle.Sticker || !p.Visible) p = Corner(p, true, true);
            proposed = at.X >= 0 && at.X <= art.ActualWidth && at.Y >= 0 && at.Y <= art.ActualHeight
                ? StickerDesign(symbol, p with { X = at.X * 256 / art.ActualWidth - 128, Y = Math.Clamp(at.Y * 256 / art.ActualHeight - 151, -128, 128) })
                : null;
            art.Source = Painter.Draw(proposed ?? D, CanvasPixels);
        }
        button.PreviewMouseLeftButtonDown += (_, e) => down = e.GetPosition(this);
        button.PreviewMouseMove += (_, e) =>
        {
            if (!button.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || canvasPreview is not { IsLoaded: true } art) return;
            var diff = e.GetPosition(this) - down;
            if (!dragging && Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            if (!dragging)
            {
                dragging = true;
                sharpen.Stop();
                cancelGesture = () => End(false);
                if (art.Parent is Grid board && board.Children.Count > 1) board.Children[^1].Visibility = Visibility.Hidden;
            }
            Preview(e.GetPosition(art), art);
        };
        button.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (!dragging || canvasPreview == null) return;
            e.Handled = true;
            Preview(e.GetPosition(canvasPreview), canvasPreview);
            End(true);
        };
        button.LostMouseCapture += (_, _) => End(false);
    }

    Action AttachHandles(Grid board, Image art)
    {
        var plane = new Canvas();
        board.Children.Add(plane);
        const double factor = CanvasPixels / 256d;
        Layer Target() => studioTool == PhotoTool ? PhotoIn(D) < 0 ? Layer.Image : Layer.Symbol : studioTool == 1 ? Layer.Symbol : layer;
        art.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (!StickersOpen || D.Stickers.Length == 0) return;
            if (StickerAt(Spot(e)) is not { } i || stickerIndex == i) return;
            stickerIndex = i;
            RebuildEditor();
            e.Handled = true;
        };
        Point Spot(MouseEventArgs e) { var at = e.GetPosition(board); return new Point(at.X / factor, at.Y / factor); }
        // The handles are above the picture, so it is the board who listens.
        board.PreviewMouseRightButtonUp += (_, e) =>
        {
            if (!InStudio || studioTool is not (1 or 4) || closeViewer != null || cancelGesture != null) return;
            var under = StickerAt(Spot(e));
            if (under == null && !StickersOpen) return;
            e.Handled = true;
            if (under is { } i && (i != stickerIndex || !StickersOpen))
            {
                stickerIndex = i;
                if (StickersOpen) RebuildEditor(); else SelectTool(1);
            }
            OpenMenu(board, PlacementMode.MousePoint, StickerMenu(under != null));
        };
        Action<Design>? sync = null;
        var move = Grip(Handle.Move, L("Arrastrar para mover", "Drag to move", "拖动以移动"), Cursors.SizeAll);
        var rotate = Grip(Handle.Rotate, L("Girar", "Rotate", "旋转"), Cursors.Hand, "M4 10 A8 8 0 1 1 5 17 M4 4 V10 H10");
        var resize = Grip(Handle.Resize, L("Cambiar tamaño", "Resize", "调整大小"), Cursors.SizeNWSE, "M4 11 V4 H11 M4 4 L20 20 M13 20 H20 V13");
        sync = design =>
        {
            var target = Target();
            var p = PositionOf(design, target);
            bool shown = !Pinned(design, target) && p.Visible && target switch
            {
                Layer.Text => !string.IsNullOrWhiteSpace(design.Label),
                Layer.Image => design.Image != null && !design.FullImage && !design.CoverArt,
                Layer.Badge => design.Badge.Length > 0,
                _ => true
            };
            plane.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (!shown) return;
            var center = Anchor(target, p);
            double radius = Math.Clamp(p.Scale * (target == Layer.Badge ? 39 : target == Layer.Image ? 64 : 56), 17, 91);
            double x = Math.Clamp(center.X, 18, 238);
            double y = Math.Clamp(center.Y, 18, 238);
            var (wide, tall) = studioTool == PhotoTool && target == Layer.Image ? PhotoReach(design, p) : (radius, radius);
            move.Width = 2 * wide * factor;
            move.Height = 2 * tall * factor;
            Canvas.SetLeft(move, (x - wide) * factor);
            Canvas.SetTop(move, (y - tall) * factor);
            double right = Math.Min(x + wide, 253);
            Canvas.SetLeft(rotate, right * factor - 16);
            Canvas.SetTop(rotate, Math.Max(0, y - tall) * factor - 16);
            Canvas.SetLeft(resize, right * factor - 16);
            Canvas.SetTop(resize, Math.Min(y + tall, 256) * factor - 16);
        };

        Thumb Grip(Handle handle, string label, Cursor cursor, string? symbol = null)
        {
            var thumb = new Thumb
            {
                Template = (ControlTemplate)FindResource("LayerHandle"),
                Cursor = cursor, ToolTip = label, Focusable = true,
                BorderBrush = C(symbol == null ? "Accent" : "Panel"),
                Background = symbol == null ? Brushes.Transparent : C("CtaBg"),
                Width = 32, Height = 32
            };
            AutomationProperties.SetAutomationId(thumb, "Handle-" + handle);
            AutomationProperties.SetName(thumb, label);
            plane.Children.Add(thumb);
            if (symbol != null) thumb.Tag = StrokeIcon(symbol, 14, "CtaFg");

            Design? seed = null;
            Layer target = default;
            Point origin = default, at = default;
            Placement draft = new();
            Point Pointer()
            {
                var pt = Mouse.GetPosition(board);
                return new Point(pt.X / factor, pt.Y / factor);
            }
            void End(bool cancel)
            {
                if (seed == null) return;
                var before = seed;
                seed = null;
                cancelGesture = null;
                if (!cancel && D == before && draft != PositionOf(before, target))
                    Place(target, draft, true);
                else
                {
                    art.Source = Painter.Draw(D, StudioResolution);
                    sync!(D);
                }
            }
            thumb.DragStarted += (_, e) =>
            {
                sharpen.Stop();
                target = Target();
                seed = D;
                draft = PositionOf(seed, target);
                at = origin = thumb.IsDragging ? Pointer() :
                    new Point((Canvas.GetLeft(thumb) + e.HorizontalOffset) / factor, (Canvas.GetTop(thumb) + e.VerticalOffset) / factor);
                cancelGesture = () => { if (thumb.IsDragging) thumb.CancelDrag(); End(true); };
            };
            thumb.DragDelta += (_, e) =>
            {
                if (seed == null) return;
                // The handle itself moves. Read a stable coordinate on the board to avoid drift.
                at = thumb.IsDragging ? Pointer() : at + new Vector(e.HorizontalChange / factor, e.VerticalChange / factor);
                draft = TransformLayer(handle, target, PositionOf(seed, target), origin, at);
                var preview = WithPlacement(seed, target, draft);
                art.Source = Painter.Draw(preview, CanvasPixels);
                sync!(preview);
            };
            thumb.DragCompleted += (_, e) => End(e.Canceled);
            var gesture = EditGesture.Of(thumb);
            thumb.KeyDown += (_, e) =>
            {
                int dx = e.Key == KeyCode.Left ? -1 : e.Key == KeyCode.Right ? 1 : 0;
                int dy = e.Key == KeyCode.Up ? -1 : e.Key == KeyCode.Down ? 1 : 0;
                if (dx == 0 && dy == 0 || seed != null) return;
                var key = Target();
                var p = PositionOf(D, key);
                var next = handle switch
                {
                    Handle.Move => TransformLayer(handle, key, p, new Point(), new Point(dx, dy)),
                    Handle.Rotate => p with { Angle = Math.IEEERemainder(p.Angle + dx - dy, 360) },
                    _ => p with { Scale = Math.Clamp(p.Scale + (dx - dy) * .01, .1, 3) }
                };
                if (next != p)
                {
                    continueSliderEdit = gesture.Continues;
                    try { Place(key, next, true); }
                    finally { continueSliderEdit = false; }
                    gesture.Record();
                }
                e.Handled = true;
            };
            return thumb;
        }

        return () => sync(D);
    }
}
