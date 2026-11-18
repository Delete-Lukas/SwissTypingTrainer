using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Switches between dark and light mode by swapping two resource dictionaries:
/// the Windows 11 "Fluent" control styles and our own colors (Themes/Dark.xaml
/// or Themes/Light.xaml). Everything uses DynamicResource, so it updates live.
/// </summary>
public static class ThemeService
{
    public static string Current { get; private set; } = "Dark";

    public static bool IsDark => Current == "Dark";

    /// <summary>theme = "Dark" or "Light".</summary>
    public static void Apply(string theme)
    {
        Current = theme == "Light" ? "Light" : "Dark";
        var dictionaries = Application.Current.Resources.MergedDictionaries;

        // App.xaml: [0] = Fluent styles, [1] = our colors
        dictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.{Current}.xaml"),
        };
        dictionaries[1] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SwissTypingTrainer;component/Themes/{Current}.xaml"),
        };

        foreach (Window window in Application.Current.Windows)
            ApplyTitleBar(window);
    }

    /// <summary>Makes the Windows title bar dark or light to match (Windows 10 20H1+ / 11).</summary>
    public static void ApplyTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return; // window not shown yet

        int useDark = IsDark ? 1 : 0;
        DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref useDark, sizeof(int));
    }

    private const int DwmUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
