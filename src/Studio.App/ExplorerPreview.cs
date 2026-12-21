using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    // A read-only simulation. The other folders are real designs, never a directory listing.
    void AtelierExplorer()
    {
        var current = D;
        string? path = Selected.FirstOrDefault();
        string name = path == null ? Lang.Title(current) : Path.GetFileName(path);
        var entries = new[] { current }.Concat(vm.Prefs.Presets.AsEnumerable().Reverse())
            .Concat(OrderedCatalog).DistinctBy(d => Lang.Title(d), StringComparer.OrdinalIgnoreCase).Take(5).ToArray();
        var body = Stack();
        bool dark = sampleBackground == 0;
        int view = 1;
        var theme = new Border();
        var mode = new Border();
        var preview = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(14) };
        AutomationProperties.SetAutomationId(preview, "ExplorerPreview");
        if (path != null)
        {
            var original = Pic(ShellIcon.Read(path), 38);
            var proposed = Pic(Painter.Draw(current, 48), 38);
            body.Children.Add(Gap(Split(T(name, 14, "Text", true),
                H(T(L("Antes", "Before", "之前"), 12, "Muted"), Gap(original, 10), Gap(I("\uE72A", 14, "Muted"), 14, 0, 14),
                    proposed, Gap(T(L("Diseño actual", "Current design", "当前设计"), 12, "Muted"), 10))), 0, 0, 0, 12));
        }
        void Draw()
        {
            var options = Tabs(Lang.Labels(["Oscuro", "Claro"], ["Dark", "Light"]), dark ? 0 : 1,
                index => { dark = index == 0; Draw(); });
            var modes = Tabs([L("Grandes", "Large", "大图标"), L("Medianos", "Medium", "中等图标"),
                L("Lista", "List", "列表"), L("Detalles", "Details", "详细信息")], view, index => { view = index; Draw(); });
            foreach (var (i, tab) in modes.Children.Cast<Button>().Index())
                AutomationProperties.SetAutomationId(tab, "ExplorerMode-" + i);
            foreach (var (i, tab) in options.Children.Cast<Button>().Index())
                AutomationProperties.SetAutomationId(tab, "ExplorerTheme-" + i);
            theme.Child = options;
            mode.Child = modes;
            preview.Background = C(dark ? "#191919" : "#FFFFFF");
            var ink = C(dark ? "#F5F5F7" : "#161618");
            var detail = C(dark ? "#C0C0C5" : "#58585D");
            var focus = C(dark ? "#343437" : "#E0EFFF");
            int px = view switch { 0 => 128, 1 => 48, 2 => 24, _ => 16 };
            bool grid = view < 2;
            int count = view == 0 ? 4 : 5;
            Panel rows = grid ? new UniformGrid { Rows = 1, Columns = count } : Stack();
            if (view == 3)
            {
                var column = T(L("Tipo", "Type"), 12);
                column.Width = 165;
                column.Foreground = detail;
                var filename = T(L("Nombre", "Name"), 12);
                filename.Foreground = detail;
                rows.Children.Add(Gap(Split(filename, column), 10, 0, 10, 6));
            }
            for (int i = 0; i < count; i++)
            {
                var icon = Pic(Painter.Draw(entries[i], px), px);
                AutomationProperties.SetAutomationId(icon, "ExplorerSample-" + i);
                var title = T(i == 0 ? name : Lang.Title(entries[i]), 12);
                title.Foreground = ink;
                var row = new Border { CornerRadius = new CornerRadius(5), Padding = grid ? M(5, 6, 5, 6) : M(10, 5, 10, 5) };
                if (i == 0) row.Background = focus;
                if (grid)
                {
                    title.TextAlignment = TextAlignment.Center;
                    row.Child = Stack(icon, Gap(title, 0, 6));
                }
                else
                {
                    var item = Split(Gap(icon, 0, 0, 10), title, Dock.Left);
                    if (view == 3)
                    {
                        var type = T(L("Carpeta", "Folder", "文件夹"), 12);
                        type.Width = 165;
                        type.Foreground = detail;
                        row.Child = Split(item, type);
                    }
                    else row.Child = item;
                }
                rows.Children.Add(row);
            }
            rows.VerticalAlignment = VerticalAlignment.Center;
            preview.Child = rows;
            Motion.Enter(rows, 4);
        }
        var toggle = Box(theme, "Field", 3, false, 9);
        toggle.Width = 160;
        body.Children.Add(Split(Box(mode, "Field", 3, false, 9), Gap(toggle, 20)));
        preview.MinHeight = 204;
        body.Children.Add(Gap(preview, 0, 14));
        body.Children.Add(Gap(T(L("Resoluciones del archivo ICO", "ICO resolutions"), 12, "Muted", true), 0, 18));
        var samples = H();
        foreach (int px in new[] { 16, 20, 24, 32, 40, 48, 64, 96, 128 })
        {
            var label = T($"{px} px", 11.5, "Muted");
            label.TextAlignment = TextAlignment.Center;
            var sample = Stack(Pic(Painter.Draw(current, px), Math.Min(px, 128)), Gap(label, 0, 3));
            sample.VerticalAlignment = VerticalAlignment.Bottom;
            samples.Children.Add(Gap(sample, 9, 0, 9));
        }
        samples.HorizontalAlignment = HorizontalAlignment.Center;
        body.Children.Add(Gap(samples, 0, 4, 0, 15));
        var export = H(ActionButton("PNG", "\uE74E", () => Export(false)), Gap(ActionButton("ICO", "\uE74E", () => Export(true)), 10));
        export.HorizontalAlignment = HorizontalAlignment.Right;
        body.Children.Add(export);
        Draw();
        Modal(L("Simulador del Explorador", "Explorer simulator", "资源管理器模拟器"), body, width: 712);
    }
}
