using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SwissTypingTrainer.Views.Converters;

/// <summary>
/// Error rate (0.0-1.0) -> key color for the heatmap. One color (red) from
/// faint (few errors) to strong (many errors). 20 % errors or more = full color.
/// </summary>
public sealed class HeatBrushConverter : IValueConverter
{
    private static readonly Color Hot = Color.FromRgb(0xFF, 0x6B, 0x6B);

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double rate = value is double d ? d : 0;
        double strength = Math.Clamp(rate / 0.20, 0, 1);
        byte alpha = (byte)(0x22 + strength * (0xF0 - 0x22));
        var brush = new SolidColorBrush(Color.FromArgb(alpha, Hot.R, Hot.G, Hot.B));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
