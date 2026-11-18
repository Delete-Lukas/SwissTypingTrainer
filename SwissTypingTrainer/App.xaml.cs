using System.Windows;
using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer;

/// <summary>
/// Program start: creates the services and ViewModels and opens the main window.
/// This is the only place where things are "wired together".
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settings = new SettingsService();
        ThemeService.Apply(settings.Settings.Theme); // dark or light, as saved

        var snippets = new SnippetService();
        var main = new MainViewModel(
            new KeyboardLayoutService(),
            new LessonService(snippets: snippets),
            snippets,
            new ProgressService(),
            new StatsService(),
            settings);

        new MainWindow { DataContext = main }.Show();
    }
}
