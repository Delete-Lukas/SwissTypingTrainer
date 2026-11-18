using System.Windows;
using SwissTypingTrainer.Models;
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

        var layout = new KeyboardLayoutService();
        var exercises = LoadSnippetExercises();

        var training = new TrainingViewModel(layout, exercises);
        var window = new MainWindow { DataContext = new MainViewModel(training) };
        window.Show();
    }

    /// <summary>Phase 2: every snippet becomes one exercise. Phase 4 replaces this with lessons.</summary>
    private static List<Exercise> LoadSnippetExercises()
    {
        var exercises = new List<Exercise>();
        foreach (var collection in new SnippetService().LoadAll())
        {
            foreach (var snippet in collection.Snippets)
                exercises.Add(new Exercise { Title = collection.Title, Text = snippet.Text });
        }

        if (exercises.Count == 0) // Data folder missing: at least something to type
            exercises.Add(new Exercise { Title = "Grundreihe", Text = "asdf jklö asdf jklö" });

        return exercises;
    }
}
