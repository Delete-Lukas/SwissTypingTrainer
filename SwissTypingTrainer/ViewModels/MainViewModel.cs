using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The main window's ViewModel: holds the services and decides which screen
/// is shown (lesson list, training, statistics, later settings).
/// MainWindow.xaml has a DataTemplate per screen type that picks the matching View.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly KeyboardLayoutService _layout;
    private readonly LessonService _lessons;
    private readonly SnippetService _snippets;
    private readonly ProgressService _progress;
    private readonly StatsService _stats;

    [ObservableProperty]
    private object _currentViewModel;

    public MainViewModel(KeyboardLayoutService layout, LessonService lessons, SnippetService snippets,
                         ProgressService progress, StatsService stats)
    {
        _layout = layout;
        _lessons = lessons;
        _snippets = snippets;
        _progress = progress;
        _stats = stats;

        LessonSelect = new LessonSelectViewModel(lessons, progress, layout, StartLesson);
        Statistics = new StatisticsViewModel(progress, stats, layout, StartWeakSpots);
        _currentViewModel = LessonSelect;
    }

    public LessonSelectViewModel LessonSelect { get; }
    public StatisticsViewModel Statistics { get; }

    [RelayCommand]
    private void ShowLessons()
    {
        LessonSelect.Refresh();
        CurrentViewModel = LessonSelect;
    }

    [RelayCommand]
    private void ShowStatistics()
    {
        Statistics.Refresh();
        CurrentViewModel = Statistics;
    }

    /// <summary>Free practice with all code snippets (Data/Snippets).</summary>
    [RelayCommand]
    private void ShowSnippets()
    {
        var exercises = _snippets.LoadAll()
            .SelectMany(c => c.Snippets.Select(s => new Exercise { Title = c.Title, Text = s.Text }))
            .ToList();
        if (exercises.Count == 0) return;

        var plan = new TrainingPlan { Title = "Code-Snippets", Exercises = exercises, Mode = "Snippets" };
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
            Mode = "Lektion",
            FocusText = lesson.NewCharacters.Length > 0 ? $"Neu: {Spaced(lesson.NewCharacters)}" : null,
        };
        CurrentViewModel = CreateTraining(plan);
    }

    /// <summary>
    /// Weak-spots mode: 5 drills built from your weakest symbols and combinations,
    /// mixed with other symbols you know.
    /// </summary>
    public void StartWeakSpots()
    {
        string symbols = _stats.GetWeakSymbols(6);
        var pairs = _stats.GetWeakPairs(4);
        if (symbols.Length == 0 && pairs.Count == 0)
            return; // nothing to train (the statistics screen explains why)

        string review = new(_lessons.Lessons.SelectMany(l => l.NewCharacters)
            .Where(ExerciseGenerator.IsSymbol).Distinct().ToArray());
        var generator = new ExerciseGenerator();
        var exercises = Enumerable.Range(1, 5)
            .Select(i => new Exercise { Title = $"Schwachstellen {i}", Text = generator.CreateWeakSpotDrill(symbols, pairs, review) })
            .ToList();

        var plan = new TrainingPlan
        {
            Title = "Schwachstellen-Training",
            Exercises = exercises,
            Mode = "Schwachstellen",
            FocusText = $"Fokus: {Spaced(symbols)} {string.Join(" ", pairs)}".TrimEnd(),
        };
        CurrentViewModel = CreateTraining(plan);
    }

    private TrainingViewModel CreateTraining(TrainingPlan plan)
    {
        var training = new TrainingViewModel(_layout, _progress, _stats, plan);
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

    private static string Spaced(string chars) => string.Join(" ", chars.ToCharArray());
}
