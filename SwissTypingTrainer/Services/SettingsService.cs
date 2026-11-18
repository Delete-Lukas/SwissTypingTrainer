using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>Loads and saves AppSettings (settings.json in %AppData%\SwissTypingTrainer).</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _file;

    /// <param name="folder">Default: %AppData%\SwissTypingTrainer. Tests use a temp folder.</param>
    public SettingsService(string? folder = null)
    {
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SwissTypingTrainer");
        Directory.CreateDirectory(folder);
        DataFolder = folder;
        _file = Path.Combine(folder, "settings.json");
        Settings = Load();
    }

    /// <summary>The folder with all saved files (progress, statistics, settings).</summary>
    public string DataFolder { get; }

    /// <summary>The current settings. Change them, then call Save().</summary>
    public AppSettings Settings { get; }

    public void Save() => File.WriteAllText(_file, JsonSerializer.Serialize(Settings, JsonOptions));

    private AppSettings Load()
    {
        try
        {
            return File.Exists(_file)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_file)) ?? new AppSettings()
                : new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings(); // damaged file: just use the defaults
        }
    }
}
