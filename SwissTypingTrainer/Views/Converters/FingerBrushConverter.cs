using System.Globalization;
using System.Windows;
using System.Windows.Data;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Views.Converters;

/// <summary>
/// Turns a Finger into its theme color. Use ConverterParameter="Fill" for the
/// transparent key background, anything else for the solid color.
/// Example: Finger.RightPinky -> resource "FingerPinkyFill".
/// </summary>
public sealed class FingerBrushConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string type = value is Finger finger ? GetFingerType(finger) : "None";
        string suffix = parameter as string == "Fill" ? "Fill" : "Brush";
        return Application.Current?.TryFindResource($"Finger{type}{suffix}");
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    /// <summary>Left and right hand share a color: "Pinky", "Ring", "Middle", "Index", "Thumb".</summary>
    public static string GetFingerType(Finger finger) => finger switch
    {
        Finger.LeftPinky or Finger.RightPinky => "Pinky",
        Finger.LeftRing or Finger.RightRing => "Ring",
        Finger.LeftMiddle or Finger.RightMiddle => "Middle",
        Finger.LeftIndex or Finger.RightIndex => "Index",
        Finger.Thumbs or Finger.RightThumb => "Thumb",
        _ => "None",
    };
}
