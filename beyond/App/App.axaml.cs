using Avalonia.Markup.Xaml;

namespace Studio.App;

public partial class App
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Theme(0, 0);
    }
}
