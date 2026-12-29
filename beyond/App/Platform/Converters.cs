using Avalonia.Data.Converters;
using System.Globalization;
using System.Windows;

namespace Studio.App.Platform;

public sealed class VisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type target, object? parameter, CultureInfo culture) => value is not Visibility v || v == Visibility.Visible;
    public object ConvertBack(object? value, Type target, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
public sealed class VisibilityOpacityConverter : IValueConverter
{
    public object Convert(object? value, Type target, object? parameter, CultureInfo culture) => value is Visibility v && v != Visibility.Visible ? 0d : 1d;
    public object ConvertBack(object? value, Type target, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
