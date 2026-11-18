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

        var main = new MainViewModel(
            new KeyboardLayoutService(),
            new LessonService(),
            new SnippetService(),
            new ProgressService(),
            new StatsService());

        new MainWindow { DataContext = main }.Show();
    }
}
