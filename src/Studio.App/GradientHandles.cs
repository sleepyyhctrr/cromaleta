using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Studio.Art;
using KeyCode = System.Windows.Input.Key;
using Line = System.Windows.Shapes.Line;

namespace Studio.App;

internal partial class MainWindow
{
    Action<bool> AttachGradient(Grid board, Image art, TextBlock reading)
    {
        var plane = new Canvas { Visibility = Visibility.Collapsed };
        var shadow = new Line { Stroke = Brushes.Black, StrokeThickness = 4, Opacity = .52 };
        var axis = new Line { Stroke = Brushes.White, StrokeThickness = 1.8 };
        plane.Children.Add(shadow);
        plane.Children.Add(axis);
        board.Children.Add(plane);
        var grips = new Thumb[3];
        for (int i = 0; i < grips.Length; i++)
        {
            string label = i switch
            {
                0 => L("Inicio del degradado", "Gradient start", "渐变起点"),
                1 => L("Punto de color intermedio", "Middle color stop", "中间色标"),
                _ => L("Fin del degradado", "Gradient end", "渐变终点")
            };
            var grip = grips[i] = new Thumb
            {
                Template = (ControlTemplate)FindResource("LayerHandle"),
                Width = 27, Height = 27, Focusable = true, Cursor = Cursors.Hand,
                BorderBrush = Brushes.White, ToolTip = label,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Opacity = .6 }
            };
            AutomationProperties.SetAutomationId(grip, "Gradient-" + i);
            AutomationProperties.SetName(grip, label);
            Attach(grip, i);
            plane.Children.Add(grip);
        }

        Point OnBoard(Point p) => new(p.X * CanvasPixels, p.Y * CanvasPixels);
        void Draw(Design design)
        {
            reading.Text = $"{design.Angle:0.#}°" + (design.Middle == null ? "" : $"    {design.Stop * 100:0.#}%");
            var (start, end) = GradientAxis.Endpoints(design.Angle);
            var a = OnBoard(start);
            var b = OnBoard(end);
            axis.X1 = shadow.X1 = a.X; axis.Y1 = shadow.Y1 = a.Y;
            axis.X2 = shadow.X2 = b.X; axis.Y2 = shadow.Y2 = b.Y;
            void Set(int i, Point p, string hex)
            {
                var grip = grips[i];
                grip.Background = C(hex);
                Canvas.SetLeft(grip, p.X - grip.Width / 2);
                Canvas.SetTop(grip, p.Y - grip.Height / 2);
            }
            Set(0, a, design.Color);
            Set(2, b, design.End);
            grips[1].Visibility = design.Middle == null ? Visibility.Collapsed : Visibility.Visible;
            if (design.Middle != null)
            {
                var v = b - a;
                var position = a + v * design.Stop;
                // Separate tightly spaced handles without changing the projected stop.
                if (Math.Min(design.Stop, 1 - design.Stop) * v.Length < 31)
                    position += new Vector(-v.Y, v.X) * (31 / v.Length);
                Set(1, position, design.Middle);
            }
        }

        void Attach(Thumb grip, int index)
        {
            Point start = default, origin = default;
            Vector offset = default;
            Design? seed = null, draft = null;
            void Finish(bool cancelled)
            {
                if (seed == null) return;
                var result = !cancelled && D == seed ? draft : null;
                seed = draft = null;
                cancelGesture = null;
                if (result != null && result != D) vm.Edit(result);
                art.Source = Painter.Draw(D, StudioResolution);
                Draw(D);
            }
            grip.DragStarted += (_, _) =>
            {
                sharpen.Stop();
                seed = draft = D;
                selectedStop = index;
                refreshColors?.Invoke();
                syncHsl?.Invoke();
                start = Mouse.GetPosition(board);
                origin = new Point(Canvas.GetLeft(grip) + grip.Width / 2, Canvas.GetTop(grip) + grip.Height / 2);
                offset = default;
                cancelGesture = () => { if (grip.IsDragging) grip.CancelDrag(); Finish(true); };
            };
            grip.DragDelta += (_, e) =>
            {
                if (seed == null || draft == null) return;
                offset = grip.IsDragging ? Mouse.GetPosition(board) - start :
                    offset + new Vector(e.HorizontalChange, e.VerticalChange);
                var p = origin + offset;
                var normalized = new Point(p.X / CanvasPixels, p.Y / CanvasPixels);
                if (index == 0) normalized = new Point(1 - normalized.X, 1 - normalized.Y);
                draft = offset.Length < .1 ? seed : index == 1
                    ? seed with { Stop = GradientAxis.StopAt(normalized, seed.Angle) }
                    : seed with { Angle = GradientAxis.AngleAt(normalized, draft.Angle) };
                art.Source = Painter.Draw(draft, CanvasPixels);
                Draw(draft);
            };
            grip.DragCompleted += (_, e) => Finish(e.Canceled);
            var gesture = EditGesture.Of(grip);
            grip.KeyDown += (_, e) =>
            {
                int delta = e.Key switch { KeyCode.Left or KeyCode.Down => -1, KeyCode.Right or KeyCode.Up => 1, _ => 0 };
                if (delta == 0 || seed != null) return;
                vm.Edit(index == 1 ? D with { Stop = Math.Clamp(D.Stop + delta / 100.0, .01, .99) }
                    : D with { Angle = (D.Angle + delta + 720) % 360 }, !gesture.Continues);
                gesture.Record();
                e.Handled = true;
            };
        }

        return enabled =>
        {
            plane.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            if (enabled) Draw(D);
        };
    }

    FrameworkElement GradientControls()
    {
        bool hasMiddle = D.Middle != null;
        var mid = B(H(I(hasMiddle ? "\uE738" : "\uE710", 13, "Accent"),
            Gap(T(L("Punto intermedio", "Middle stop", "中间色标"), 12, "Text", true), 6)), () =>
        {
            selectedStop = hasMiddle ? 0 : 1;
            var middle = hasMiddle ? null : ColorsEx.Hex(ColorsEx.Mix(ColorsEx.Parse(D.Color), ColorsEx.Parse(D.End), .5));
            Edit(D with { Middle = middle });
        }, hasMiddle ? L("Quitar punto intermedio", "Remove middle stop", "移除中间色标") : L("Añadir punto intermedio", "Add middle stop", "添加中间色标"), hasMiddle ? "Tint" : "Field");
        AutomationProperties.SetAutomationId(mid, "ToggleMiddle");
        var flip = Key("\uE8AB", L("Invertir degradado", "Reverse gradient", "反转渐变"), () =>
        {
            selectedStop = 2 - ActiveStop;
            Edit(D with { Color = D.End, End = D.Color, Stop = D.Middle == null ? D.Stop : 1 - D.Stop });
        });
        flip.Content = StrokeIcon("M3 7 H21 L16 2 M21 17 H3 L8 22", 16, "Muted");
        AutomationProperties.SetAutomationId(flip, "ReverseGradient");
        return Split(mid, Gap(flip, 8));
    }
}
