using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The training screen: takes keyboard input, feeds it to the TypingEngine
/// and provides the live numbers (WPM, accuracy, time, progress) for the View.
///
/// It runs a TrainingPlan: either a lesson (exercises in order, the lesson is
/// passed with ≥ 95 % accuracy over all exercises) or free practice (snippets).
/// </summary>
public partial class TrainingViewModel : ObservableObject, IKeyboardInputTarget
{
    /// <summary>A lesson is passed with at least this accuracy.</summary>
    public const double PassAccuracy = 95;

    private readonly KeyboardLayoutService _layout;
    private readonly ProgressService _progressService;
    private readonly StatsService _statsService;
    private readonly SettingsService _settingsService;
    private readonly TrainingPlan _plan;
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<int, ExerciseResult> _results = new(); // exercise index -> latest result
    private int _exerciseIndex;

    // ----- Properties the View binds to. [ObservableProperty] creates them. -----

    [ObservableProperty] private TypingEngine _engine = null!; // set in StartExercise()

    /// <summary>Increased after each key press so the text control repaints.</summary>
    [ObservableProperty] private int _version;

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _subtitle = "";

    // Options (loaded from and saved to the settings)
    [ObservableProperty] private bool _showKeyboard = true;
    [ObservableProperty] private bool _showWhitespace;
    [ObservableProperty] private bool _blockOnError;
    [ObservableProperty] private bool _autoIndent = true;
    [ObservableProperty] private double _textFontSize = 26;

    // Live statistics
    [ObservableProperty] private string _wpmText = "0";
    [ObservableProperty] private string _accuracyText = "100 %";
    [ObservableProperty] private string _errorsText = "0";
    [ObservableProperty] private string _timeLabel = "Zeit";
    [ObservableProperty] private string _timeText = "0:00";
    [ObservableProperty] private double _progress; // 0-100

    // Hints and states
    [ObservableProperty] private string _nextHint = "";
    [ObservableProperty] private bool _isDeadKeyPending;
    [ObservableProperty] private bool _isPaused;
    [ObservableProperty] private bool _isFinished;        // current exercise done
    [ObservableProperty] private bool _passed;
    [ObservableProperty] private string _resultMessage = "";

    // Lesson result (after the last exercise of a lesson)
    [ObservableProperty] private bool _isLessonFinished;
    [ObservableProperty] private bool _lessonPassed;
    [ObservableProperty] private string _lessonResultMessage = "";
    [ObservableProperty] private string _lessonStatsText = "";
    [ObservableProperty] private bool _canGoToNextLesson;

    public TrainingViewModel(KeyboardLayoutService layout, ProgressService progress, StatsService stats,
                             SettingsService settings, TrainingPlan plan)
    {
        if (plan.Exercises.Count == 0)
            throw new ArgumentException("At least one exercise is needed.", nameof(plan));

        _layout = layout;
        _progressService = progress;
        _statsService = stats;
        _settingsService = settings;

        // Start with your saved options.
        var s = settings.Settings;
        ShowKeyboard = s.ShowKeyboard;
        ShowWhitespace = s.ShowWhitespace;
        BlockOnError = s.BlockOnError;
        AutoIndent = s.AutoIndent;
        TextFontSize = s.TextFontSize;

        _plan = plan;
        Keyboard = new KeyboardViewModel(layout);

        // Refreshes time and WPM 5 times per second while you type.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => OnTimerTick();

        Title = plan.Title;
        StartExercise();
    }

    /// <summary>The user wants to go back to the lesson list.</summary>
    public event EventHandler? BackRequested;

    /// <summary>The user wants to start the next lesson.</summary>
    public event EventHandler? NextLessonRequested;

    /// <summary>The user wants to do the whole lesson again (with new drills).</summary>
    public event EventHandler? RepeatLessonRequested;

    /// <summary>An exercise was finished and saved (e.g. to update the daily goal).</summary>
    public event EventHandler? ExerciseCompleted;

    /// <summary>The on-screen keyboard with the highlighted next key.</summary>
    public KeyboardViewModel Keyboard { get; }

    /// <summary>Texts wrap at the window edge; code keeps its lines (and scrolls sideways if needed).</summary>
    public System.Windows.TextWrapping TextWrapping =>
        _plan.WrapText ? System.Windows.TextWrapping.Wrap : System.Windows.TextWrapping.NoWrap;

    public System.Windows.Controls.ScrollBarVisibility HorizontalScroll =>
        _plan.WrapText ? System.Windows.Controls.ScrollBarVisibility.Disabled : System.Windows.Controls.ScrollBarVisibility.Auto;

    public bool IsLessonMode => _plan.Lesson is not null;
    public bool IsFreeMode => !IsLessonMode;
    public bool HasNextLesson => _plan.HasNextLesson;

    private Exercise CurrentExercise => _plan.Exercises[_exerciseIndex];
    private bool IsLastExercise => _exerciseIndex == _plan.Exercises.Count - 1;

    // ----- Commands (buttons and shortcuts) -----

    [RelayCommand]
    private void Restart() => StartExercise();

    [RelayCommand]
    private void Next()
    {
        if (IsLessonMode && IsLastExercise) return; // the lesson result screen takes over
        _exerciseIndex = (_exerciseIndex + 1) % _plan.Exercises.Count;
        StartExercise();
    }

    [RelayCommand]
    private void Previous()
    {
        _exerciseIndex = (_exerciseIndex - 1 + _plan.Exercises.Count) % _plan.Exercises.Count;
        StartExercise();
    }

    [RelayCommand]
    private void TogglePause()
    {
        if (IsFinished) return;
        if (Engine.IsPaused) Engine.Resume(); else Engine.Pause();
        IsPaused = Engine.IsPaused;
        RefreshStats();
    }

    [RelayCommand]
    private void BackToLessons() => BackRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void NextLesson() => NextLessonRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void RepeatLesson() => RepeatLessonRequested?.Invoke(this, EventArgs.Empty);

    // Option changes are saved, so they are the same next time.
    partial void OnShowKeyboardChanged(bool value) => SaveOption(s => s.ShowKeyboard = value);
    partial void OnShowWhitespaceChanged(bool value) => SaveOption(s => s.ShowWhitespace = value);

    // These two only make sense for a fresh start, so the exercise restarts.
    partial void OnBlockOnErrorChanged(bool value)
    {
        SaveOption(s => s.BlockOnError = value);
        if (Engine is not null) StartExercise(); // Engine is null while the constructor runs
    }

    partial void OnAutoIndentChanged(bool value)
    {
        SaveOption(s => s.AutoIndent = value);
        if (Engine is not null) StartExercise();
    }

    private void SaveOption(Action<AppSettings> change)
    {
        change(_settingsService.Settings);
        _settingsService.Save();
    }

    // ----- Keyboard input (called by MainWindow) -----

    public bool OnTextInput(string text)
    {
        if (IsFinished) return true;

        // Control characters (Enter, Tab, Backspace, Ctrl+letter) come through OnKeyDown instead.
        string printable = new(text.Where(c => !char.IsControl(c)).ToArray());
        if (printable.Length == 0) return false;

        IsDeadKeyPending = false;
        Engine.TypeText(printable);
        AfterInput();
        return true;
    }

    public bool OnKeyDown(Key key, ModifierKeys modifiers, bool isDeadKey)
    {
        if (isDeadKey)
        {
            // Do NOT mark this as handled, otherwise Windows can't combine it with the next key.
            IsDeadKeyPending = true;
            UpdateHint(); // the keyboard now shows the second step (e.g. Space)
            return false;
        }

        if (IsLessonFinished)
            return OnKeyDownInLessonResult(key, modifiers);

        // AltGr is reported as Ctrl+Alt, so check that ONLY Ctrl is held.
        if (key == Key.R && modifiers == ModifierKeys.Control)
        {
            StartExercise();
            return true;
        }

        switch (key)
        {
            case Key.Escape:
                TogglePause();
                return true;

            case Key.Enter when IsFinished:
                Next();
                return true;

            case Key.Enter:
                Engine.TypeChar('\n');
                AfterInput();
                return true;

            case Key.Tab:
                if (!IsFinished) { Engine.TypeChar('\t'); AfterInput(); }
                return true;

            case Key.Back:
                if (!IsFinished) { Engine.Backspace(); AfterInput(); }
                return true;
        }
        return false;
    }

    private bool OnKeyDownInLessonResult(Key key, ModifierKeys modifiers)
    {
        if (key == Key.Enter)
        {
            if (LessonPassed && HasNextLesson) NextLesson(); else RepeatLesson();
            return true;
        }
        if (key == Key.R && modifiers == ModifierKeys.Control)
        {
            RepeatLesson();
            return true;
        }
        if (key == Key.Escape)
        {
            BackToLessons();
            return true;
        }
        return false;
    }

    public void OnWindowDeactivated()
    {
        // Pause automatically when you switch to another window.
        if (Engine.IsStarted && !Engine.IsFinished && !Engine.IsPaused)
            TogglePause();
    }

    // ----- Internals -----

    private void StartExercise()
    {
        _timer.Stop();
        if (Engine is not null)
            Engine.Finished -= OnEngineFinished;

        var options = new TypingOptions { BlockOnError = BlockOnError, AutoIndent = AutoIndent };
        Engine = new TypingEngine(CurrentExercise.Text, options);
        Engine.Finished += OnEngineFinished;

        Subtitle = BuildSubtitle();
        IsFinished = false;
        IsPaused = false;
        IsDeadKeyPending = false;
        Passed = false;
        ResultMessage = "";

        Version++;
        RefreshStats();
        UpdateHint();
    }

    private string BuildSubtitle()
    {
        string text = $"Übung {_exerciseIndex + 1} / {_plan.Exercises.Count}";
        if (!string.IsNullOrEmpty(CurrentExercise.Title))
            text += $" · {CurrentExercise.Title}";
        if (!string.IsNullOrEmpty(_plan.FocusText))
            text += $" · {_plan.FocusText}";
        return text;
    }

    private void AfterInput()
    {
        if (Engine.IsStarted && !Engine.IsFinished && !_timer.IsEnabled)
            _timer.Start();

        IsPaused = Engine.IsPaused; // typing ends a pause
        Version++;
        RefreshStats();
        UpdateHint();
    }

    private void OnTimerTick()
    {
        if (CurrentExercise.TimeLimit is { } limit && Engine.Elapsed >= limit)
            Engine.Stop(); // time is up -> OnEngineFinished
        RefreshStats();
    }

    private void OnEngineFinished(object? sender, EventArgs e)
    {
        _timer.Stop();
        var result = Engine.GetResult();
        _results[_exerciseIndex] = result;
        SaveExerciseResult(result);
        _statsService.Record(Engine.Target, Engine.Keystrokes); // details for heatmap, weak spots, ...
        ExerciseCompleted?.Invoke(this, EventArgs.Empty);

        Passed = result.Accuracy >= PassAccuracy;
        ResultMessage = Passed
            ? $"Sehr gut! Mindestens {PassAccuracy} % Genauigkeit."
            : $"Unter {PassAccuracy} % – wiederhole die Übung mit Ctrl+R oder mach weiter. Genauigkeit vor Tempo!";
        IsDeadKeyPending = false;
        Version++;
        RefreshStats();

        if (IsLessonMode && IsLastExercise)
            FinishLesson();
        else
            IsFinished = true;

        UpdateHint();
    }

    private void SaveExerciseResult(ExerciseResult result)
    {
        _progressService.AddResult(new SessionResult
        {
            Date = DateTime.Now,
            Mode = _plan.Mode,
            LessonNumber = _plan.Lesson?.Number,
            Title = CurrentExercise.Title,
            Wpm = result.Wpm,
            Accuracy = result.Accuracy,
            DurationSeconds = result.Duration.TotalSeconds,
            Characters = result.Tried,
            Errors = result.Errors,
        });
    }

    /// <summary>All exercises of the lesson are done: combine the results and save.</summary>
    private void FinishLesson()
    {
        var lesson = _plan.Lesson!;
        var total = ExerciseResult.Combine(_results.Values);
        bool allDone = _results.Count == _plan.Exercises.Count;

        LessonPassed = allDone && total.Accuracy >= PassAccuracy;
        CanGoToNextLesson = LessonPassed && HasNextLesson;
        _progressService.RecordLesson(lesson.Number, total.Accuracy, total.Wpm, LessonPassed);

        LessonStatsText = $"{total.Accuracy:0.0} % Genauigkeit  ·  {total.Wpm:0} WPM  ·  {total.Errors} Fehler";
        LessonResultMessage = LessonPassed
            ? HasNextLesson ? "Lektion bestanden! Die nächste Lektion ist freigeschaltet." : "Lektion bestanden!"
            : $"Noch nicht bestanden – du brauchst mindestens {PassAccuracy} % Genauigkeit. Lieber langsamer und sauber tippen.";

        IsFinished = true;
        IsLessonFinished = true;
    }

    private void RefreshStats()
    {
        WpmText = $"{Engine.Wpm:0}";
        AccuracyText = $"{Engine.Accuracy:0.0} %";
        ErrorsText = Engine.ErrorCount.ToString();
        Progress = Engine.Progress * 100;

        if (CurrentExercise.TimeLimit is { } limit)
        {
            var remaining = limit - Engine.Elapsed;
            if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
            TimeLabel = "Verbleibend";
            TimeText = FormatTime(remaining);
        }
        else
        {
            TimeLabel = "Zeit";
            TimeText = FormatTime(Engine.Elapsed);
        }
    }

    private void UpdateHint()
    {
        if (IsFinished || Engine.ExpectedChar is not { } next)
        {
            NextHint = "";
            Keyboard.Highlight(null);
            return;
        }

        if (!_layout.TryGetKeyInfo(next, out var info))
        {
            NextHint = $"'{next}' gibt es auf der Schweizer Tastatur nicht";
            Keyboard.Highlight(null);
            return;
        }

        NextHint = _layout.Describe(next);

        // Characters with a dead key need two strokes (^ = [^] then [Space]).
        // After the dead key was pressed, show the second stroke on the keyboard.
        bool secondStep = IsDeadKeyPending && info.StartsWithDeadKey;
        Keyboard.Highlight(info.Strokes[secondStep ? 1 : 0]);
    }

    private static string FormatTime(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";
}
