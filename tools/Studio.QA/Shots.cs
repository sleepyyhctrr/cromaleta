using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Studio.Art;

internal static partial class Program
{
    static void ShotWindow(Window window, string output, string file)
    {
        window.UpdateLayout();
        var visual = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        File.WriteAllBytes(Path.Combine(output, file + ".png"), Painter.Png(bitmap));
        Console.WriteLine(file);
    }
}
