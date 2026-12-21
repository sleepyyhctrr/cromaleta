using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    bool keepModelColors;
    int sampleBackground;

    FrameworkElement AtelierDock(bool floating)
    {
        var items = H();
        var labels = ToolNames;
        var captions = new List<(TextBlock Text, bool Primary)>();
        foreach (int i in new[] { 3, 0, 1, SizesTool, 2, 4, 5 })
        {
            bool primary = i is 3 or 0 or 1 or SizesTool;
            if (i == 2 && floating)
                items.Children.Add(new Border { Background = C("Line"), Width = 1, Height = 20, Margin = M(7, 0, 7) });
            bool active = i == studioTool;
            string color = active ? "Accent" : "Muted";
            var icon = StrokeIcon(ToolIcons[i], floating ? 17 : 15, color);
            var text = Gap(T(labels[i], 12.5, color, true), 7);
            captions.Add((text, primary));
            var button = B(H(icon, text), () => SelectTool(i), labels[i], active ? "Tint" : null);
            button.Height = floating ? 39 : 33;
            button.Padding = M(floating ? 10 : 6, 0, floating ? 10 : 6);
            AutomationProperties.SetAutomationId(button, "Tool-" + i);
            AutomationProperties.SetItemStatus(button, active ? L("Seleccionado", "Selected") : "");
            items.Children.Add(Gap(button, 1, 0, 1));
        }
        var card = Box(items, "Panel", floating ? 5 : 2, floating, 16);
        card.HorizontalAlignment = HorizontalAlignment.Center;
        AutomationProperties.SetAutomationId(card, floating ? "SmartDock" : "ToolStrip");
        var host = new Grid { Children = { card } };
        void Fit(double width)
        {
            foreach (var (text, primary) in captions)
                text.Visibility = floating && width >= (primary ? 550 : 724) ? Visibility.Visible : Visibility.Collapsed;
        }
        Fit(0);
        host.SizeChanged += (_, e) => Fit(e.NewSize.Width);
        return host;
    }

    void AtelierModels(StackPanel panel)
    {
        var options = new (Shape Shape, string Title)[]
        {
            (Shape.Pass, L("Viajes", "Travel", "旅行")),
            (Shape.CameraLens, L("Cámara", "Camera", "相机")),
            (Shape.Vinyl, L("Música", "Music", "音乐")),
            (Shape.LabFlask, L("Ciencia", "Science", "科学")),
            (Shape.Calendar, L("Agenda", "Planner", "日程")),
            (Shape.Polaroid, L("Fotos", "Photos", "照片"))
        };
        bool shortView = InspectorDensity == 0;
        var grid = new UniformGrid { Columns = shortView ? 3 : 2 };
        foreach (var (shape, label) in options)
        {
            var model = Catalog.All.First(d => d.Shape == shape);
            var preview = keepModelColors ? model with
            {
                Color = D.Color, End = D.End, Middle = D.Middle, Stop = D.Stop, Angle = D.Angle, Fill = D.Fill
            } : model;
            bool on = D.Shape == shape && !D.FullImage;
            var caption = T(label, 12, on ? "Accent" : "Muted", on);
            caption.TextAlignment = TextAlignment.Center;
            int width = InspectorDensity switch { 0 => 58, 1 => 78, _ => 99 };
            var art = Pic(Painter.Draw(preview, 192), width);
            var button = B(Stack(art, Gap(caption, 0, 2)), () =>
            {
                // Keep all user layers, including the sticker, even when changing to a tactile shape.
                var next = D with
                {
                    Name = model.Name, English = model.English, Collection = model.Collection,
                    Shape = shape, FullImage = false, Rear = new(), Front = new(), Flap = 0, Tab = 0,
                    Paper = model.Paper, Finish = model.Finish, Texture = model.Texture
                };
                if (!keepModelColors)
                    next = next with { Color = model.Color, End = model.End, Middle = model.Middle,
                        Angle = model.Angle, Stop = model.Stop, Fill = model.Fill };
                Edit(next);
            }, label, on ? "Tint" : null);
            button.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            button.Padding = M(2, 5, 2, 7);
            AutomationProperties.SetAutomationId(button, "Model-" + shape);
            grid.Children.Add(Gap(button, 3, 3, 3, 3));
        }
        panel.Children.Add(grid);
        var keep = Check(L("Conservar mis colores", "Keep my colors", "保留我的配色"), keepModelColors,
            on => { keepModelColors = on; RebuildEditor(); });
        keep.Style = (Style)FindResource("PreferenceSwitch");
        AutomationProperties.SetAutomationId(keep, "KeepModelColors");
        panel.Children.Add(Gap(keep, 0, 10));
        var all = ActionButton(L("Todas las siluetas", "All shapes", "全部造型"), "\uE80A", () => ShowShapes(true));
        AutomationProperties.SetAutomationId(all, "AllShapes");
        panel.Children.Add(Gap(all, 0, 10));
    }

    void ShowShapes(bool advanced)
    {
        advancedModels = advanced;
        BuildInspector();
        refreshCanvas?.Invoke();
        if (toolsScroll != null) Motion.Enter(toolsScroll);
    }

    FrameworkElement TexturePreviews(string[] labels)
    {
        var row = new UniformGrid { Rows = 1 };
        foreach (var texture in new[] { Texture.Smooth, Texture.Grain, Texture.Brushed, Texture.Leather })
        {
            var sample = D with { Texture = texture, FullImage = false, Image = null, Label = "", Badge = "",
                Positions = [new(Visible: false), new(), new(), new()] };
            var image = Pic(Painter.Draw(sample, 128), InspectorDensity == 0 ? 44 : 52);
            bool on = texture == D.Texture;
            var pick = B(image, () => Edit(D with { Texture = texture }), labels[(int)texture], on ? "Tint" : null);
            pick.Padding = new Thickness(1);
            pick.BorderBrush = on ? C("Accent") : Brushes.Transparent;
            AutomationProperties.SetAutomationId(pick, "Texture-" + texture);
            row.Children.Add(Gap(pick, 1, 1, 1, 1));
        }
        return row;
    }

    void AtelierSizes(StackPanel panel)
    {
        var buttons = Tabs(Lang.Labels(["Oscuro", "Claro"], ["Dark", "Light"]), sampleBackground,
            i => { sampleBackground = i; RebuildEditor(); });
        panel.Children.Add(Gap(Box(buttons, "Field", 3, false, 10), 0, 2, 0, 12));
        var sheet = Stack();
        var ink = C(sampleBackground == 0 ? "#ECECF1" : "#1C1C1E");
        FrameworkElement Cell(int size, double height)
        {
            var icon = Pic(Painter.Draw(D, size), size);
            samples.Add(icon);
            AutomationProperties.SetAutomationId(icon, "Raster-" + size);
            var caption = T($"{size} px", 11.5, "Muted", true);
            caption.Foreground = ink;
            caption.TextAlignment = TextAlignment.Center;
            return Stack(new Grid { Height = height, Children = { icon } }, Gap(caption, 0, 4));
        }
        sheet.Children.Add(Cell(128, 128));
        var small = new UniformGrid { Rows = 1 };
        foreach (int px in new[] { 16, 24, 32, 48 }) small.Children.Add(Cell(px, 50));
        var row = new UniformGrid { Rows = 1, Children = { Cell(64, 96), Cell(96, 96) } };
        sheet.Children.Add(Gap(row, 0, 14));
        sheet.Children.Add(Gap(small, 0, 14));
        var frame = Box(sheet, sampleBackground == 0 ? "#19191B" : "#F5F6F8", 10, true, 12);
        panel.Children.Add(frame);
        panel.Children.Add(Gap(ActionButton(L("Comparar y ver tamaños", "Compare and view sizes"), "\uE740", Compare), 0, 12));
    }
}
