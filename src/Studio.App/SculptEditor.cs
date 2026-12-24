using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    bool rear;
    int stampIndex = -1;
    void SculptControls(StackPanel panel)
    {
        void Add(UIElement el) => panel.Children.Add(el);
        Face CurrentFace() => rear ? D.Rear : D.Front;
        void SetFace(Face face, bool redraw = false) => Edit(rear ? D with { Rear = face } : D with { Front = face }, redraw);
        Add(Heading(L("Geometría por panel", "Panel geometry")));
        Add(Box(Tabs(Lang.Labels(["Frontal", "Posterior"], ["Front", "Back"]), rear ? 1 : 0, i => { rear = i == 1; RebuildEditor(); }), "Field", 3));
        Add(Range(L("Inclinación (°)", "Tilt (°)"), -12, 12, CurrentFace().Tilt, 1, v => SetFace(CurrentFace() with { Tilt = v })));
        if (D.Shape <= Shape.Custom && (rear || D.Shape != Shape.Custom))
        {
            Add(Gap(Check(L("Ajustar cada esquina", "Individual corners"), CurrentFace().Corners != null,
                on => SetFace(CurrentFace() with { Corners = on ? [22, 22, 22, 22] : null }, true)), 0, 10));
            if (CurrentFace().Corners != null)
            {
                Add(Gap(Check(L("Bisel recto", "Chamfer"), CurrentFace().Bevel, v => SetFace(CurrentFace() with { Bevel = v })), 0, 10));
                string[] corners = Lang.Labels(["Superior izquierda", "Superior derecha", "Inferior derecha", "Inferior izquierda"], ["Top left", "Top right", "Bottom right", "Bottom left"]);
                foreach (var (index, name) in corners.Index())
                    Add(Range(name, 0, 36, CurrentFace().Corners![index], 1, v =>
                    {
                        var r = CurrentFace().Corners!.ToArray(); r[index] = v;
                        SetFace(CurrentFace() with { Corners = r });
                    }));
            }
        }
        Add(Range(L("Borde frontal", "Front edge"), 0, 12, D.Edge, 1, v => Edit(D with { Edge = v }, false)));
        Add(Heading(L("Formas superpuestas", "Shape operations")));
        var insert = ActionButton(L("Añadir forma al panel", "Add shape to panel"), "\uE710", () =>
        {
            stampIndex = D.Stamps.Length;
            var stamp = new Stamp(rear, ToolMode.Cut, StampShape.Circle, rear ? 56 : 189, rear ? 47 : 79, rear ? 18 : 42);
            Edit(D with { Stamps = [.. D.Stamps, stamp] });
        });
        insert.IsEnabled = D.Stamps.Length < 8;
        Add(insert);
        if (D.Stamps.Length == 0) return;
        stampIndex = Math.Clamp(stampIndex, 0, D.Stamps.Length - 1);
        string[] shapes = Lang.Labels(["Círculo", "Cuadrado", "Estrella", "Corazón", "Rayo", "Hexágono"], ["Circle", "Square", "Star", "Heart", "Bolt", "Hexagon"]);
        string[] modes = Lang.Labels(["Recortar", "Unir", "Relieve", "Grabar"], ["Cut", "Add", "Emboss", "Engrave"]);
        var labels = D.Stamps.Select((s, i) => $"{i + 1} · {(s.Rear ? L("Posterior", "Back") : L("Frontal", "Front"))} · {shapes[(int)s.Shape]}").ToArray();
        Stamp S() => D.Stamps[stampIndex];
        void Change(Stamp stamp, bool refresh = false)
        {
            var set = D.Stamps.ToArray(); set[stampIndex] = stamp; Edit(D with { Stamps = set }, refresh);
        }
        var picker = Choice(labels[stampIndex], labels, i => { stampIndex = i; RebuildEditor(); }, stampIndex);
        var remove = Key("\uE74D", L("Quitar forma", "Remove shape"), () => Edit(D with { Stamps = D.Stamps.Where((_, i) => i != stampIndex).ToArray() }));
        Add(Gap(Split(picker, Gap(remove, 6)), 0, 10));
        Add(Gap(Choice(shapes[(int)S().Shape], shapes, i => Change(S() with { Shape = (StampShape)i }, true), (int)S().Shape), 0, 10));
        Add(Gap(Box(Tabs(modes, (int)S().Mode, i => Change(S() with { Mode = (ToolMode)i }, true)), "Field", 3), 0, 10));
        Add(Range("X", 0, 256, S().X, 1, v => Change(S() with { X = v })));
        Add(Range("Y", 0, 256, S().Y, 1, v => Change(S() with { Y = v })));
        Add(Range(L("Tamaño", "Size"), 8, 200, S().Size, 1, v => Change(S() with { Size = v })));
        Add(Range(L("Giro (°)", "Rotation (°)"), -180, 180, S().Rotation, 1, v => Change(S() with { Rotation = v })));
    }
    void DirectShape(Image art, Grid board, Func<bool>? enabled = null)
    {
        if (enabled == null && D.Shape > Shape.Native) return;
        art.Cursor = D.Shape >= Shape.Custom ? Cursors.SizeWE : Cursors.SizeAll;
        if (enabled == null) art.ToolTip = D.Shape >= Shape.Custom ? L("Arrastra la pestaña en horizontal.", "Drag the tab sideways.") : L("Arrastra la pestaña en horizontal o el frente en vertical.", "Drag the tab sideways or the front up and down.");
        Point origin = default;
        bool tab = false, dragging = false;
        var seed = D;
        Design Move(Point pt) => tab ?
            seed with { Tab = Math.Clamp(seed.Tab + (pt.X - origin.X) * 256 / art.Width, -40, 50) } :
            seed with { Flap = Math.Clamp(seed.Flap + (pt.Y - origin.Y) * 256 / art.Height, -20, 25) };
        // Only releasing the button keeps the shape. Losing the mouse or pressing Escape puts back the one there was.
        void End(Design? kept)
        {
            if (!dragging) return;
            dragging = false;
            cancelGesture = null;
            art.ReleaseMouseCapture();
            if (kept != null) Edit(kept);
            else art.Source = Painter.Draw(D, StudioResolution);
        }
        art.MouseLeftButtonDown += (_, e) =>
        {
            if (D.Shape > Shape.Native || enabled?.Invoke() == false) return;
            tab = e.GetPosition(art).Y * 256 / art.Height < 70;
            if (!tab && D.Shape >= Shape.Custom) return;
            origin = e.GetPosition(board); seed = D; e.Handled = true;
            if (!art.CaptureMouse()) return;
            dragging = true;
            cancelGesture = () => End(null);
        };
        art.MouseMove += (_, e) => { if (dragging) art.Source = Painter.Draw(Move(e.GetPosition(board)), 256); };
        art.MouseLeftButtonUp += (_, e) =>
        {
            if (!dragging) return;
            End(Move(e.GetPosition(board))); e.Handled = true;
        };
        art.LostMouseCapture += (_, _) => End(null);
    }
}
