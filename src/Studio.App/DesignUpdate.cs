using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Studio.Art;

namespace Studio.App;

internal partial class MainWindow
{
    internal void ShowDesignUpdate()
    {
        if (!vm.OfferDesignUpdate || busy || page == 6 || overlay.IsVisible) return;

        void Choose(bool atelier)
        {
            vm.CompleteDesignUpdate(atelier);
            Dismiss();
            if (!atelier) return;
            page = 0;
            RefreshAll();
        }

        StackPanel Feature(Shape shape, string title, string description)
        {
            var model = Catalog.All.FirstOrDefault(d => d.Shape == shape) ?? D;
            var art = Pic(Painter.Draw(model, 256), 116);
            var label = T(title, 14, "Text", true);
            var summary = Body(description);
            label.TextAlignment = summary.TextAlignment = TextAlignment.Center;
            return Gap(Stack(art, Gap(label, 0, 7, 0, 5), summary), 8, 0, 8);
        }

        var features = new UniformGrid { Rows = 1, Columns = 3 };
        features.Children.Add(Feature(Shape.Calendar, L("Inicio", "Home", "主页"),
            L("Retoma tus diseños y encuentra tus presets.", "Resume a design and browse your saved presets.", "继续设计，浏览已保存的预设。")));
        features.Children.Add(Feature(Shape.Vinyl, L("Lienzo en vivo", "Live canvas", "实时画布"),
            L("Ajusta degradados y materiales sobre la carpeta.", "Adjust gradients and materials on the folder itself.", "直接在文件夹上调整渐变与材质。")));
        features.Children.Add(Feature(Shape.Pass, L("Stickers", "Stickers", "贴纸"),
            L("Coloca, colorea y bloquea hasta ocho stickers.", "Place, color and lock up to eight stickers.", "最多可放置、上色并锁定八张贴纸。")));

        var keep = B(L("Mantener mi interfaz", "Keep my layout", "保留我的布局"), () => Choose(false));
        var explore = ActionButton(L("Explorar Atelier", "Explore Atelier", "探索 Atelier"), "\uE72A", () => Choose(true), true);
        var actions = H(keep, Gap(explore, 10));
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        Modal(L("Descubre Atelier", "Meet Atelier", "认识 Atelier"), Stack(
            Body(L("Prueba el nuevo espacio de trabajo o conserva tu interfaz. Puedes cambiar en Ajustes.",
                "Try the new workspace or keep your layout. You can switch anytime in Settings.",
                "试用全新工作区，或保留现有布局。随时可在设置中切换。")),
            Gap(features, 0, 16, 0, 24), actions), width: 640);
    }
}
