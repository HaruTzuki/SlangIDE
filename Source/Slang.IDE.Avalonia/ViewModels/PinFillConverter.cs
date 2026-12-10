using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Slang.IDE.Avalonia.ViewModels;

/// <summary>Filled orange star for pinned projects, empty for the others.</summary>
public sealed class PinFillConverter : IValueConverter
{
    public static readonly PinFillConverter Instance = new();

    private static readonly IBrush Pinned = new SolidColorBrush(Color.Parse("#F2A22C"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Pinned : Brushes.Transparent;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
