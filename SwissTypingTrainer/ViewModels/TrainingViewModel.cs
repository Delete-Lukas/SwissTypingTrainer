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
/// </summary>
public partial class TrainingViewModel : ObservableObject, IKeyboardInputTarget
{
    /// <summary>An exercise is passed with at least this accuracy.</summary>
    public const double PassAccuracy = 95;

    private readonly KeyboardLayoutService _layout;
    private readonly IReadOnlyList<Exercise> _exercises;
    private readonly DispatcherTimer _timer;
    private int _exerciseIndex;

    // ----- Properties the View binds to. [ObservableProperty] creates them. -----

    [ObservableProperty] private TypingEngine _engine = null!; // set in StartExercise()

    /// <summary>Increased after each key press so the text control repaints.</summary>
    [ObservableProperty] private int _version;

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _exerciseCounter = "";

    // Options (they move to the settings screen in phase 6)
    [ObservableProperty] private bool _showKeyboard = true;
    [ObservableProperty] private bool _showWhitespace;
    [ObservableProperty] private bool _blockOnError;
    [ObservableProperty] private bool _autoIndent = true;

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
    [ObservableProperty] private bool _isFinished;
    [ObservableProperty] private bool _passed;
    [ObservableProperty] private string _resultMessage = "";

    public TrainingViewModel(KeyboardLayoutService layout, IReadOnlyList<Exercise> exercises)
    {
        if (exercises.Count == 0)
            throw new ArgumentException("At least one exercise is needed.", nameof(exercises));

        _layout = layout;
        _exercises = exercises;
        Keyboard = new KeyboardViewModel(layout);

        // Refreshes time and WPM 5 times per second while you type.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => OnTimerTick();

        StartExercise();
    }

    /// <summary>The on-screen keyboard with the highlighted next key.</summary>
    public KeyboardViewModel Keyboard { get; }

    private Exercise CurrentExercise => _exercises[_exerciseIndex];

    // ----- Commands (buttons and shortcuts) -----

    [RelayCommand]
    private void Restart() => StartExercise();

    [RelayCommand]
    private void Next()
    {
        _exerciseIndex = (_exerciseIndex + 1) % _exercises.Count;
        StartExercise();
    }

    [RelayCommand]
    private void Previous()
    {
        _exerciseIndex = (_exerciseIndex - 1 + _exercises.Count) % _exercises.Count;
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

    // Changing these options only makes sense for a fresh start.
    partial void OnBlockOnErrorChanged(bool value) => StartExercise();
    partial void OnAutoIndentChanged(bool value) => StartExercise();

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

        Title = CurrentExercise.Title;
        ExerciseCounter = $"Übung {_exerciseIndex + 1} / {_exercises.Count}";
        IsFinished = false;
        IsPaused = false;
        IsDeadKeyPending = false;
        Passed = false;
        ResultMessage = "";

        Version++;
        RefreshStats();
        UpdateHint();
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
        Passed = Engine.Accuracy >= PassAccuracy;
        ResultMessage = Passed
            ? $"Bestanden! Genauigkeit mindestens {PassAccuracy} %."
            : $"Noch nicht bestanden. Ziel: {PassAccuracy} % Genauigkeit – Genauigkeit vor Tempo!";
        IsFinished = true;
        IsDeadKeyPending = false;
        Version++;
        RefreshStats();
        UpdateHint();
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
