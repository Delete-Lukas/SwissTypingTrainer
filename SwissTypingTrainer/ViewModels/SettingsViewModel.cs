using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>The settings screen. Every change is saved immediately.</summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _service;
    private readonly Action _changed;

    [ObservableProperty] private bool _isDarkTheme;
    [ObservableProperty] private bool _isLightTheme;
    [ObservableProperty] private bool _showKeyboard;
    [ObservableProperty] private bool _showWhitespace;
    [ObservableProperty] private bool _blockOnError;
    [ObservableProperty] private bool _autoIndent;
    [ObservableProperty] private double _textFontSize;
    [ObservableProperty] private int _dailyGoalMinutes;

    /// <param name="changed">Called after a change (the main window updates the daily goal).</param>
    public SettingsViewModel(SettingsService service, Action changed)
    {
        _service = service;
        _changed = () => { };
        Refresh();
        _changed = changed; // only report changes made by the user, not the initial load
    }

    public string DataFolder => _service.DataFolder;

    public IReadOnlyList<int> GoalChoices { get; } = new[] { 5, 10, 15, 20, 30, 45, 60 };

    /// <summary>Loads the current values (e.g. after they were changed on the training screen).</summary>
    public void Refresh()
    {
        var s = _service.Settings;
        IsDarkTheme = s.Theme != "Light";
        IsLightTheme = s.Theme == "Light";
        ShowKeyboard = s.ShowKeyboard;
        ShowWhitespace = s.ShowWhitespace;
        BlockOnError = s.BlockOnError;
        AutoIndent = s.AutoIndent;
        TextFontSize = s.TextFontSize;
        DailyGoalMinutes = s.DailyGoalMinutes;
    }

    partial void OnIsDarkThemeChanged(bool value) { if (value) SetTheme("Dark"); }
    partial void OnIsLightThemeChanged(bool value) { if (value) SetTheme("Light"); }
    partial void OnShowKeyboardChanged(bool value) => Save(s => s.ShowKeyboard = value);
    partial void OnShowWhitespaceChanged(bool value) => Save(s => s.ShowWhitespace = value);
    partial void OnBlockOnErrorChanged(bool value) => Save(s => s.BlockOnError = value);
    partial void OnAutoIndentChanged(bool value) => Save(s => s.AutoIndent = value);
    partial void OnTextFontSizeChanged(double value) => Save(s => s.TextFontSize = Math.Round(value));
    partial void OnDailyGoalMinutesChanged(int value) => Save(s => s.DailyGoalMinutes = value);

    [RelayCommand]
    private void OpenDataFolder() =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_service.DataFolder}\"") { UseShellExecute = true });

    private void SetTheme(string theme)
    {
        if (_service.Settings.Theme == theme && ThemeService.Current == theme) return;
        Save(s => s.Theme = theme);
        if (System.Windows.Application.Current is not null)
            ThemeService.Apply(theme);
    }

    private void Save(Action<Models.AppSettings> change)
    {
        change(_service.Settings);
        _service.Save();
        _changed();
    }
}
