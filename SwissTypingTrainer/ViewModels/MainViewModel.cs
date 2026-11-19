using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The main window's ViewModel: holds the services, decides which screen is
/// shown (lessons, training, statistics, settings, ...) and shows the daily goal.
/// MainWindow.xaml has a DataTemplate per screen type that picks the matching View.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly KeyboardLayoutService _layout;
    private readonly LessonService _lessons;
    private readonly SnippetService _snippets;
    private readonly ProgressService _progress;
    private readonly StatsService _stats;
    private readonly SettingsService _settings;

    [ObservableProperty] private object _currentViewModel;

    // Daily goal in the navigation bar
    [ObservableProperty] private string _dailyGoalText = "";
    [ObservableProperty] private double _dailyGoalProgress; // 0-1
    [ObservableProperty] private string _streakText = "";

    public MainViewModel(KeyboardLayoutService layout, LessonService lessons, SnippetService snippets,
                         ProgressService progress, StatsService stats, SettingsService settings)
    {
        _layout = layout;
        _lessons = lessons;
        _snippets = snippets;
        _progress = progress;
        _stats = stats;
        _settings = settings;

        LessonSelect = new LessonSelectViewModel(lessons, progress, layout, StartLesson);
        Statistics = new StatisticsViewModel(progress, stats, layout, StartWeakSpots);
        Practice = new PracticeViewModel(this, stats);
        CodeMode = new CodeModeViewModel(layout, StartPlan);
        Settings = new SettingsViewModel(settings, RefreshDailyGoal);

        _currentViewModel = LessonSelect;
        RefreshDailyGoal();
    }

    public LessonSelectViewModel LessonSelect { get; }
    public StatisticsViewModel Statistics { get; }
    public PracticeViewModel Practice { get; }
    public CodeModeViewModel CodeMode { get; }
    public SettingsViewModel Settings { get; }

    // ----- Navigation -----

    [RelayCommand]
    private void ShowLessons()
    {
        LessonSelect.Refresh();
        CurrentViewModel = LessonSelect;
    }

    [RelayCommand]
    private void ShowPractice()
    {
        Practice.Refresh();
        CurrentViewModel = Practice;
    }

    [RelayCommand]
    private void ShowStatistics()
    {
        Statistics.Refresh();
        CurrentViewModel = Statistics;
    }

    [RelayCommand]
    private void ShowSettings()
    {
        Settings.Refresh();
        CurrentViewModel = Settings;
    }

    [RelayCommand]
    private void ShowCodeMode() => CurrentViewModel = CodeMode;

    /// <summary>Free practice with all code snippets (Data/Snippets), no time limit.</summary>
    [RelayCommand]
    private void ShowSnippets()
    {
        var exercises = _snippets.LoadAll()
            .SelectMany(c => c.Snippets.Select(s => new Exercise { Title = c.Title, Text = s.Text }))
            .ToList();
        if (exercises.Count == 0) return;
        StartPlan(new TrainingPlan { Title = "Code-Snippets", Exercises = exercises, Mode = "Snippets" });
    }

    // ----- Starting exercises -----

    public void StartLesson(Lesson lesson)
    {
        StartPlan(new TrainingPlan
        {
            Title = $"Lektion {lesson.Number}: {lesson.Title}",
            Exercises = _lessons.CreateExercises(lesson),
            Lesson = lesson,
            HasNextLesson = _lessons.GetNextLesson(lesson) is not null,
            Mode = "Lektion",
            FocusText = lesson.NewCharacters.Length > 0 ? $"Neu: {Spaced(lesson.NewCharacters)}" : null,
        });
    }

    /// <summary>Symbol sprint: 1 minute of symbols and operators, as fast as possible.</summary>
    public void StartSymbolSprint()
    {
        var settings = new DrillSettings { Style = "tokens", Tokens = _lessons.GetAllTokens().ToList(), Lines = 14, LineLength = 40, ReviewShare = 0.4 };
        string text = new ExerciseGenerator().CreateDrill(settings, "", _lessons.GetAllSymbols());
        StartPlan(new TrainingPlan
        {
            Title = "Symbol-Sprint",
            Exercises = new[] { new Exercise { Title = "1 Minute", Text = text, TimeLimit = TimeSpan.FromMinutes(1) } },
            Mode = "Symbol-Sprint",
            FocusText = "Nur Symbole und Operatoren – so schnell wie möglich",
        });
    }

    /// <summary>Timed test: random code snippets for 1, 3 or 5 minutes.</summary>
    public void StartTimedTest(int minutes)
    {
        var snippets = _lessons.GetSnippetTexts();
        if (snippets.Count == 0) return;
        string text = new ExerciseGenerator().CreateSnippetText(snippets, minutes * 60 * 8);
        StartPlan(new TrainingPlan
        {
            Title = $"Zeittest: {minutes} {(minutes == 1 ? "Minute" : "Minuten")}",
            Exercises = new[] { new Exercise { Title = "Zufällige Snippets", Text = text, TimeLimit = TimeSpan.FromMinutes(minutes) } },
            Mode = $"Zeittest {minutes} min",
            FocusText = "Die Zeit startet mit dem ersten Tastendruck",
        });
    }

    /// <summary>
    /// Weak-spots mode: 5 exercises built from your weakest symbols, combinations
    /// and letters. Symbols become code-like drills, letters become real words.
    /// </summary>
    public void StartWeakSpots()
    {
        var weak = _stats.GetWeakSpots();
        if (!weak.Any)
            return; // nothing to train (the screens explain why)

        var generator = new ExerciseGenerator();
        var exercises = new List<Exercise>();

        // Split the 5 exercises: code drills for symbols, word drills for letters.
        int codeCount = weak.HasCode ? (weak.HasLetters ? 3 : 5) : 0;
        int letterCount = 5 - codeCount;

        string review = _lessons.GetAllSymbols();
        for (int i = 0; i < codeCount; i++)
            exercises.Add(new Exercise { Title = "Symbole", Text = generator.CreateWeakSpotDrill(weak.Symbols, weak.Pairs, review) });

        if (letterCount > 0)
        {
            // Words made of letters you know, focused on your weak letters.
            string allowed = _lessons.GetLearnedLetters(_progress.IsPassed) + weak.Letters;
            var words = _lessons.Words.FindWords(allowed);
            var letterDrill = new DrillSettings { Style = "letters", Lines = 3, LineLength = 44, ReviewShare = 0.4 };
            for (int i = 0; i < letterCount; i++)
            {
                string text = words.Count >= LessonService.MinWordsForWordDrill
                    ? generator.CreateWordDrill(words, weak.Letters, 3, 44)
                    : generator.CreateDrill(letterDrill, weak.Letters, allowed);
                exercises.Add(new Exercise { Title = "Buchstaben", Text = text });
            }
        }

        for (int i = 0; i < exercises.Count; i++)
            exercises[i] = new Exercise { Title = $"{exercises[i].Title} {i + 1}", Text = exercises[i].Text };

        StartPlan(new TrainingPlan
        {
            Title = "Schwachstellen-Training",
            Exercises = exercises,
            Mode = "Schwachstellen",
            FocusText = $"Fokus: {Spaced(weak.Symbols + weak.Letters)} {string.Join(" ", weak.Pairs)}".TrimEnd(),
        });
    }

    /// <summary>Words mode: real words made only of the letters you have learned.</summary>
    public void StartWords()
    {
        var (letters, words) = GetPracticeWords();
        if (words.Count == 0) return;

        var generator = new ExerciseGenerator();
        string focus = _lessons.GetNextLetters(_progress.IsPassed) is { Length: > 0 } next && letters.Contains(next[0])
            ? next   // the newest letters (when they were added because there were too few words)
            : "";
        var exercises = Enumerable.Range(1, 6)
            .Select(i => new Exercise { Title = $"Wörter {i}", Text = generator.CreateWordDrill(words, focus, 3, 44) })
            .ToList();

        StartPlan(new TrainingPlan
        {
            Title = "Wörter",
            Exercises = exercises,
            Mode = "Wörter",
            FocusText = $"Buchstaben: {Spaced(letters)}",
        });
    }

    /// <summary>Texts mode: longer German texts with capitals, umlauts and punctuation.</summary>
    public void StartTexts()
    {
        var texts = new TextService().Texts.OrderBy(_ => Random.Shared.Next()).ToList();
        if (texts.Count == 0) return;

        StartPlan(new TrainingPlan
        {
            Title = "Texte schreiben",
            Exercises = texts.Select(t => new Exercise { Title = t.Title, Text = t.Text }).ToList(),
            Mode = "Text",
            WrapText = true, // long paragraphs wrap like in a text editor
        });
    }

    /// <summary>
    /// Letters for the words mode: those of your passed lessons. If they make
    /// fewer than 30 words, the letters of the next lesson are added.
    /// </summary>
    private (string Letters, List<string> Words) GetPracticeWords()
    {
        string letters = _lessons.GetLearnedLetters(_progress.IsPassed);
        var words = _lessons.Words.FindWords(letters);
        if (words.Count < 30)
        {
            letters += _lessons.GetNextLetters(_progress.IsPassed);
            words = _lessons.Words.FindWords(letters);
        }
        return (letters, words);
    }

    /// <summary>Text for the Training screen: which letters and how many words.</summary>
    public string DescribeLearnedLetters()
    {
        var (letters, words) = GetPracticeWords();
        return $"{words.Count} Wörter mit deinen Buchstaben: {Spaced(letters)}";
    }

    /// <summary>Opens the training screen with this plan.</summary>
    public void StartPlan(TrainingPlan plan)
    {
        var training = new TrainingViewModel(_layout, _progress, _stats, _settings, plan);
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
        training.ExerciseCompleted += (_, _) => RefreshDailyGoal();
        CurrentViewModel = training;
    }

    // ----- Daily goal -----

    public void RefreshDailyGoal()
    {
        int goal = Math.Max(1, _settings.Settings.DailyGoalMinutes);
        double today = _progress.GetMinutesOn(DateTime.Now);
        int streak = _progress.GetStreak(goal, DateTime.Now);

        DailyGoalProgress = Math.Min(1, today / goal);
        DailyGoalText = today >= goal
            ? $"Tagesziel erreicht: {today:0} / {goal} min"
            : $"Heute: {today:0} / {goal} min";
        StreakText = streak == 1 ? "Serie: 1 Tag" : $"Serie: {streak} Tage";
    }

    private static string Spaced(string chars) => string.Join(" ", chars.ToCharArray());
}
