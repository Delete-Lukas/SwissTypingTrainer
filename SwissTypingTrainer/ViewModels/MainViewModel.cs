using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The main window's ViewModel: holds the services and decides which screen
/// is shown (lesson list, training, later statistics and settings).
/// MainWindow.xaml has a DataTemplate per screen type that picks the matching View.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly KeyboardLayoutService _layout;
    private readonly LessonService _lessons;
    private readonly SnippetService _snippets;
    private readonly ProgressService _progress;

    [ObservableProperty]
    private object _currentViewModel;

    public MainViewModel(KeyboardLayoutService layout, LessonService lessons,
                         SnippetService snippets, ProgressService progress)
    {
        _layout = layout;
        _lessons = lessons;
        _snippets = snippets;
        _progress = progress;

        LessonSelect = new LessonSelectViewModel(lessons, progress, layout, StartLesson);
        _currentViewModel = LessonSelect;
    }

    public LessonSelectViewModel LessonSelect { get; }

    [RelayCommand]
    private void ShowLessons()
    {
        LessonSelect.Refresh();
        CurrentViewModel = LessonSelect;
    }

    /// <summary>Free practice with all code snippets (Data/Snippets).</summary>
    [RelayCommand]
    private void ShowSnippets()
    {
        var exercises = _snippets.LoadAll()
            .SelectMany(c => c.Snippets.Select(s => new Exercise { Title = c.Title, Text = s.Text }))
            .ToList();
        if (exercises.Count == 0) return;

        var plan = new TrainingPlan { Title = "Code-Snippets", Exercises = exercises };
        CurrentViewModel = CreateTraining(plan);
    }

    public void StartLesson(Lesson lesson)
    {
        var plan = new TrainingPlan
        {
            Title = $"Lektion {lesson.Number}: {lesson.Title}",
            Exercises = _lessons.CreateExercises(lesson),
            Lesson = lesson,
            HasNextLesson = _lessons.GetNextLesson(lesson) is not null,
        };
        CurrentViewModel = CreateTraining(plan);
    }

    private TrainingViewModel CreateTraining(TrainingPlan plan)
    {
        var training = new TrainingViewModel(_layout, _progress, plan);
        training.BackRequested += (_, _) => ShowLessons();
        training.NextLessonRequested += (_, _) =>
        {
            if (plan.Lesson is not null && _lessons.GetNextLesson(plan.Lesson) is { } next)
                StartLesson(next);
        };
        training.RepeatLessonRequested += (_, _) =>
        {
            if (plan.Lesson is not null)
                StartLesson(plan.Lesson); // new random drills each time
        };
        return training;
    }
}
