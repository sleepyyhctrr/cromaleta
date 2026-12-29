using Avalonia;
using System.Windows.Media;

namespace Studio.App;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--apply" or "--reset" or "--remove-updates", ..])
        {
            Console.Error.WriteLine("This option belongs to the Windows Explorer integration. Use Cromaleta or cromactl on this platform.");
            return 2;
        }
        // "cromaleta ./Photos" from a terminal: the rest of the program works with absolute folders.
        args = [.. args.Select(a => a.Length > 0 && !a.StartsWith("--", StringComparison.Ordinal) && !Path.IsPathFullyQualified(a) && Directory.Exists(a) ? Path.GetFullPath(a) : a)];
        return Build().StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnLastWindowClose);
    }

    internal static AppBuilder Build() => AppBuilder.Configure<App>().UsePlatformDetect().WithCromaletaFonts();
}
