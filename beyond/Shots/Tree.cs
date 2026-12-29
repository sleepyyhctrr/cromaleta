using System.IO;
using System.Windows;
using System.Windows.Controls;

// Position and size of every element, in screen pixels, for a line by line comparison.
internal static partial class Shots
{
    static void Tree(FrameworkElement root, string file)
    {
        using var w = new StreamWriter(file);
        void Walk(object node, int depth)
        {
            string name = node switch { TextBlock t => "Text '" + t.Text + "'", Button => "Button", Border => "Border", StackPanel => "Stack", DockPanel => "Dock", Grid => "Grid", Image => "Image", TextBox => "TextBox", _ => node.GetType().Name };
            var (x, y, width, height, margin, desired) = Place(node, root);
            w.WriteLine(FormattableString.Invariant($"{new string(' ', depth)}{name} x={x * 1.5:0.##} y={y * 1.5:0.##} w={width * 1.5:0.##} h={height * 1.5:0.##} m={margin} d={desired * 1.5:0.##}"));
            foreach (var child in Children(node)) Walk(child, depth + 1);
        }
        Walk(root, 0);
    }
}
