using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    void ColorPicker(string hex, Action<string> commit, Func<string, Design>? preview = null)
        => ColorLab(hex, commit, preview);
    void Palettes() => ColorLab(D.Color, hex => Edit(Palette.Tint(D, hex)), null, true);

    void ColorLab(string initial, Action<string> commit, Func<string, Design>? preview, bool paletteMode = false)
    {
        var wheel = new HueWheel(L("Flechas para cambiar tono y saturación", "Arrow keys change hue and saturation"));
        var field = Field(initial, "HEX"); field.MaxLength = 7; field.Width = 108;
        var chip = Box(null, initial, 0); chip.Width = 32; chip.Height = 32;
        var sample = Pic(null, 76);
        var body = Stack();
        var sliders = Stack();
        var channels = new Slider[3];
        var mode = Box(null, "Field", 2); mode.Height = 36; mode.VerticalAlignment = VerticalAlignment.Center;
        var swatches = new UniformGrid { Columns = 6 };
        var harmony = Harmony.Analogous;
        int count = 5, index = 0;
        var colors = Palette.Generate(initial, harmony, count);
        var name = Field("", L("Nombre de la paleta", "Palette name"));
        name.MaxLength = 60;
        var saved = Stack();
        bool rgb = false, updating = false;
        string current = initial;
        var values = new double[3];
        bool pendingFrame = false;
        void PaintPreview()
        {
            if (pendingFrame) return;
            pendingFrame = true;
            void Draw(object? sender, EventArgs args)
            {
                CompositionTarget.Rendering -= Draw;
                pendingFrame = false;
                if (sample.IsLoaded) sample.Source = Painter.Draw(preview?.Invoke(current) ?? Palette.Tint(D, current), 128);
            }
            CompositionTarget.Rendering += Draw;
        }
        void Paint(bool fromText = false)
        {
            var c = ColorsEx.FromHsl(wheel.Hue, wheel.Saturation, wheel.Lightness);
            current = ColorsEx.Hex(c);
            updating = true;
            if (!fromText) field.Text = current;
            field.BorderBrush = C("Line"); chip.Background = C(current);
            if (rgb) { values[0] = c.R; values[1] = c.G; values[2] = c.B; }
            else { values[0] = wheel.Hue; values[1] = 100 * wheel.Saturation; values[2] = 100 * wheel.Lightness; }
            for (int i = 0; i < 3; i++) channels[i].Value = Math.Round(values[i]);
            updating = false;
            if (sample.IsLoaded) PaintPreview();
            else sample.Source = Painter.Draw(preview?.Invoke(current) ?? Palette.Tint(D, current), 128);
            if (!paletteMode) return;
            colors[index] = current;
            if (swatches.Children.Count > index)
            {
                var cell = (Button)swatches.Children[index];
                cell.Background = C(current);
                cell.ToolTip = current;
                System.Windows.Automation.AutomationProperties.SetName(cell, $"{index + 1} · {current}");
            }
        }
        void Pick(string hex, bool fromText = false)
        {
            var (h, s, l) = ColorsEx.Hsl(ColorsEx.Parse(hex));
            wheel.Set(s == 0 ? wheel.Hue : h, s, l);
            Paint(fromText);
        }
        void ShowChannels()
        {
            sliders.Children.Clear();
            mode.Child = Tabs(["HSL", "RGB"], rgb ? 1 : 0, i => { rgb = i == 1; ShowChannels(); Paint(); });
            string[] labels = rgb ? ["R", "G", "B"] : En ? ["Hue", "Saturation", "Lightness"] : ["Tono", "Saturación", "Luminosidad"];
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                var row = (StackPanel)Range(labels[i], 0, rgb ? 255 : i == 0 ? 360 : 100, 0, 1, v =>
                {
                    if (updating) return;
                    values[n] = v;
                    if (rgb) Pick(ColorsEx.Hex(Color.FromRgb((byte)values[0], (byte)values[1], (byte)values[2])));
                    else { wheel.Set(values[0], values[1] / 100, values[2] / 100); Paint(); }
                });
                channels[n] = (Slider)row.Children[1];
                sliders.Children.Add(row);
            }
        }
        void ShowSwatches()
        {
            swatches.Children.Clear();
            swatches.Columns = colors.Length <= 6 ? colors.Length : (colors.Length + 1) / 2;
            foreach (var (i, hex) in colors.Index())
            {
                var check = I("\uE73E", 15, "#FFFFFF");
                var tick = Box(check, "#242331", 2, false, 11);
                tick.Width = tick.Height = 22;
                var b = B(i == index ? tick : "", () => { index = i; ShowSwatches(); Pick(colors[i]); }, hex, hex);
                b.Padding = new Thickness(0);
                b.Height = 40;
                b.BorderBrush = C(i == index ? "Text" : "Line");
                b.BorderThickness = new Thickness(i == index ? 2 : 1);
                swatches.Children.Add(Gap(b, 2, 2, 2, 2));
            }
        }
        bool Valid()
        {
            try { ColorsEx.Parse(field.Text); return true; }
            catch (FormatException) { Alert(L("Escribe un color como #7254FF.", "Enter a color like #7254FF."), true); return false; }
        }
        wheel.Changed += () => Paint();
        field.TextChanged += (_, _) =>
        {
            if (updating) return;
            try { Pick(field.Text, true); } catch (FormatException) { field.BorderBrush = C("Danger"); }
        };
        ShowChannels(); Pick(initial);
        var code = H(Split(Gap(chip, 0, 0, 6), field, Dock.Left));
        code.HorizontalAlignment = HorizontalAlignment.Center;
        var left = Stack(wheel, code);
        var right = Stack(Split(mode, Gap(sample, 10)), sliders);
        body.Children.Add(Split(Gap(left, 0, 0, 27), right, Dock.Left));
        if (paletteMode)
        {
            string[] types = En ? ["Monochromatic", "Analogous", "Complementary", "Triadic", "Tetradic"] :
                ["Monocromática", "Análoga", "Complementaria", "Triádica", "Tetrádica"];
            var type = Choice(types[1], types, i => harmony = (Harmony)i, 1);
            var amount = Box(null, "Field", 0, false); amount.Width = 68;
            void UpdateCount()
            {
                var choice = Choice(count.ToString(), Enumerable.Range(2, 11).Select(i => i.ToString()), i => count = i + 2, count - 2);
                System.Windows.Automation.AutomationProperties.SetName(choice, L("Número de colores", "Color count"));
                amount.Child = choice;
            }
            UpdateCount();
            var generate = ActionButton(L("Generar", "Generate"), "\uE945", () =>
            {
                if (!Valid()) return;
                colors = Palette.Generate(current, harmony, count);
                index = 0; ShowSwatches(); Paint(); Motion.Enter(swatches, 3);
            });
            body.Children.Add(RuleLine());
            body.Children.Add(Split(type, H(Gap(amount, 8, 0, 8), generate)));
            body.Children.Add(Gap(Body(L("Elige una muestra para editarla. Generar toma esa muestra como base.",
                "Select a swatch to edit it. Generate uses it as the base.")), 1, 8));
            body.Children.Add(Gap(swatches, 0, 6, 0, 9));
            ShowSwatches();
            var storage = ActionButton(L("Guardar paleta", "Save palette"), "\uE74E", () =>
            {
                if (!Valid()) return;
                string label = name.Text.Trim();
                if (label.Length == 0 || vm.Prefs.Palettes.Any(p => p.Name.Equals(label, StringComparison.OrdinalIgnoreCase)))
                { Alert(L("Introduce un nombre único.", "Enter a unique name."), true); return; }
                vm.Change(vm.Prefs.Palettes, new Palette(label, [.. colors]).Validate());
                SavedList(); name.Clear();
                Alert(L("Paleta guardada", "Palette saved"));
            });
            name.ToolTip = L("Nombre de la paleta", "Palette name");
            body.Children.Add(Split(Gap(T(L("Nombre", "Name"), 12, "Muted"), 0, 0, 8), Split(name, Gap(storage, 8)), Dock.Left));
            void SavedList()
            {
                saved.Children.Clear();
                var palettes = vm.Prefs.Palettes;
                if (palettes.Count == 0) return;
                int selected = -1;
                var remove = Key("\uE74D", L("Eliminar paleta", "Delete palette"), () =>
                {
                    if (selected < 0) return;
                    var item = palettes[selected];
                    saved.Children.Clear();
                    saved.Children.Add(Gap(Split(T(item.Name, 13, "Text", true),
                        H(B(L("Cancelar", "Cancel"), SavedList),
                        B(L("Confirmar eliminación", "Confirm deletion"), () =>
                        {
                            vm.Change(palettes, item, true); SavedList();
                            Alert(L("Paleta eliminada", "Palette removed"));
                        }, null, "Tint"))), 0, 8));
                });
                remove.IsEnabled = false;
                var load = Choice(L("Mis paletas", "My palettes") + $" · {palettes.Count}", palettes.Select(p => p.Name), i =>
                {
                    selected = i; remove.IsEnabled = true;
                    colors = [.. palettes[i].Colors]; count = colors.Length; UpdateCount();
                    index = 0; ShowSwatches(); Pick(colors[0]);
                    name.Text = "";
                });
                saved.Children.Add(Gap(Split(load, Gap(remove, 5)), 0, 8));
            }
            SavedList(); body.Children.Add(saved);
            body.Children.Add(Gap(ActionButton(L("Repartir entre carpetas…", "Distribute across folders…"), "\uE8B7", () =>
            {
                if (!Valid()) return;
                Dismiss(); Apply(false, colors);
            }), 0, 10));
        }
        Modal(paletteMode ? L("Rueda y paletas", "Wheel & palettes") : L("Elegir color", "Choose color"), body,
            () => { if (!Valid()) return; Dismiss(); commit(current); }, L("Usar color", "Use color"), 548);
        field.Focus(); field.SelectAll();
    }
}
