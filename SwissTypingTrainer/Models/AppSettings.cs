namespace SwissTypingTrainer.Models;

/// <summary>Your settings, saved to %AppData%\SwissTypingTrainer\settings.json.</summary>
public sealed class AppSettings
{
    /// <summary>"Dark" or "Light".</summary>
    public string Theme { get; set; } = "Dark";

    public bool ShowKeyboard { get; set; } = true;
    public bool ShowWhitespace { get; set; }
    public bool BlockOnError { get; set; }
    public bool AutoIndent { get; set; } = true;

    /// <summary>Font size of the text to type.</summary>
    public double TextFontSize { get; set; } = 26;

    /// <summary>Daily goal in minutes (for the streak).</summary>
    public int DailyGoalMinutes { get; set; } = 15;
}
