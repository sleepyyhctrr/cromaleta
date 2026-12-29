using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Size of the same labels in both toolkits.
internal static partial class Shots
{
    static void Metrics(string file)
    {
        using var w = new StreamWriter(file);
        foreach (double size in new[] { 11, 11.5, 12, 12.5, 13, 13.5, 14, 14.5, 15, 16, 17, 18, 19, 20, 21, 24, 26, 28, 30, 34, 40 })
            foreach (int weight in new[] { 400, 500, 600 })
                foreach (var text in new[] { "Biblioteca", "Buscar diseños, materiales o colores…", "iiiiiiiiii", "mmmmmmmmmm", "0123456789", "AVATAR To Ya", "\uE721" })
                {
                    var t = new TextBlock { Text = text, FontSize = size, FontWeight = weight == 400 ? FontWeights.Normal : weight == 500 ? FontWeights.Medium : FontWeights.SemiBold, FontFamily = text[0] == '\uE721' ? Studio.App.Platform.UiFonts.Icons : Studio.App.Platform.UiFonts.Text };
                    TextOptions.SetTextFormattingMode(t, TextFormattingMode.Display);
                    t.Measure(new Size(5000, 5000));
                    w.WriteLine(FormattableString.Invariant($"{size}|{weight}|{text}|{t.DesiredSize.Width:0.###}|{t.DesiredSize.Height:0.###}|{Baseline(t):0.###}"));
                }
    }
}
