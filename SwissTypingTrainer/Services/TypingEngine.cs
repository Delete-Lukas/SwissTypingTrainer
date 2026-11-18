using System.Text;

namespace SwissTypingTrainer.Services;

/// <summary>State of one character in the target text.</summary>
public enum CharState
{
    Pending,     // not typed yet
    Correct,     // typed correctly on the first try (green)
    Wrong,       // typed wrong (red)
    Corrected,   // wrong at first, then fixed (counts as an error)
    AutoFilled,  // indentation filled in automatically (not counted)
}

public sealed class TypingOptions
{
    /// <summary>true: cursor stops at a wrong key until the right one is typed. false: Backspace mode.</summary>
    public bool BlockOnError { get; init; }

    /// <summary>true: after Enter, the indentation of the next line is filled in for you.</summary>
    public bool AutoIndent { get; init; }
}

/// <summary>One key press, saved for the statistics (slow keys, mix-ups, ...).</summary>
public sealed record KeystrokeRecord(
    int Index,              // position in the target text
    char Expected,
    char Typed,
    bool IsCorrect,
    TimeSpan Time,          // time since the exercise started
    TimeSpan SincePrevious); // time since the previous key press

/// <summary>
/// The heart of the trainer: compares what you type with the target text.
/// It knows nothing about WPF. It only receives characters, which makes it
/// easy to test.
///
/// Accuracy counts the FIRST try at each position. If you type a wrong
/// character and fix it with Backspace, it still counts as one error.
/// </summary>
public sealed class TypingEngine
{
    private readonly CharState[] _states;
    private readonly char?[] _typed;
    private readonly bool?[] _firstTryCorrect;   // null = not tried yet
    private readonly List<KeystrokeRecord> _keystrokes = new();
    private readonly Func<DateTime> _clock;

    private DateTime? _runningSince;            // null while paused / not started
    private TimeSpan _elapsedBeforePause;
    private TimeSpan _lastKeystrokeTime;

    /// <param name="target">The text to type.</param>
    /// <param name="options">Error mode and auto-indent.</param>
    /// <param name="clock">Returns the current time. Tests pass a fake clock here.</param>
    public TypingEngine(string target, TypingOptions? options = null, Func<DateTime>? clock = null)
    {
        Target = NormalizeTarget(target);
        if (Target.Length == 0)
            throw new ArgumentException("The target text is empty.", nameof(target));

        Options = options ?? new TypingOptions();
        _clock = clock ?? (() => DateTime.UtcNow);

        _states = new CharState[Target.Length];
        _typed = new char?[Target.Length];
        _firstTryCorrect = new bool?[Target.Length];
    }

    /// <summary>Raised once when the last character has been typed.</summary>
    public event EventHandler? Finished;

    public string Target { get; }
    public TypingOptions Options { get; }

    /// <summary>Index of the next character to type (the cursor).</summary>
    public int Position { get; private set; }

    public bool IsStarted { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsFinished { get; private set; }

    /// <summary>The character you have to type next, or null at the end.</summary>
    public char? ExpectedChar => Position < Target.Length ? Target[Position] : null;

    public IReadOnlyList<KeystrokeRecord> Keystrokes => _keystrokes;

    public CharState GetState(int index) => _states[index];

    /// <summary>What you actually typed at this position (null if nothing).</summary>
    public char? GetTyped(int index) => _typed[index];

    /// <summary>Number of positions where the first try was wrong.</summary>
    public int ErrorCount => _firstTryCorrect.Count(x => x == false);

    /// <summary>Number of wrong key presses in total (pressing 3 wrong keys at one spot = 3).</summary>
    public int WrongKeystrokes { get; private set; }

    /// <summary>Time spent typing. Starts with the first key press, pauses excluded.</summary>
    public TimeSpan Elapsed =>
        _elapsedBeforePause + (_runningSince is { } since ? _clock() - since : TimeSpan.Zero);

    /// <summary>0.0 to 1.0, for the progress bar.</summary>
    public double Progress => (double)Position / Target.Length;

    /// <summary>Positions that were typed at least once.</summary>
    public int TriedCount => _firstTryCorrect.Count(x => x != null);

    /// <summary>Positions that were right on the first try.</summary>
    public int FirstTryCorrectCount => _firstTryCorrect.Count(x => x == true);

    /// <summary>Characters that are correct right now (auto-filled indentation not counted).</summary>
    public int CorrectCharCount => _states.Count(s => s is CharState.Correct or CharState.Corrected);

    /// <summary>Accuracy in percent (0-100), based on first tries.</summary>
    public double Accuracy => TriedCount == 0 ? 100 : 100.0 * FirstTryCorrectCount / TriedCount;

    /// <summary>The numbers of this exercise, for saving and for lesson results.</summary>
    public Models.ExerciseResult GetResult() =>
        new(TriedCount, FirstTryCorrectCount, CorrectCharCount, Elapsed);

    /// <summary>
    /// Words per minute. One "word" = 5 characters (the usual definition).
    /// Only correctly typed characters count. Auto-filled indentation does not.
    /// </summary>
    public double Wpm
    {
        get
        {
            double minutes = Elapsed.TotalMinutes;
            if (minutes < 1.0 / 60) return 0; // less than a second: number would be meaningless
            return CorrectCharCount / 5.0 / minutes;
        }
    }

    /// <summary>Feed text from WPF's TextInput event. It can contain several characters,
    /// e.g. "^x" when a dead key is followed by a key it cannot combine with.</summary>
    public void TypeText(string text)
    {
        foreach (char c in text)
            TypeChar(c);
    }

    /// <summary>Process one typed character. Returns true if it was correct.</summary>
    public bool TypeChar(char typed)
    {
        if (IsFinished) return false;
        if (typed == '\r') typed = '\n'; // Enter in WPF produces '\r'

        if (IsPaused)
            Resume(); // typing ends a pause

        if (!IsStarted)
        {
            IsStarted = true;
            _runningSince = _clock(); // the clock starts with the first key press
        }

        char expected = Target[Position];
        bool correct = typed == expected;

        // Save the key press for statistics.
        var now = Elapsed;
        _keystrokes.Add(new KeystrokeRecord(Position, expected, typed, correct, now, now - _lastKeystrokeTime));
        _lastKeystrokeTime = now;

        // Only the first try at a position counts for accuracy.
        _firstTryCorrect[Position] ??= correct;
        _typed[Position] = typed;

        if (correct)
        {
            _states[Position] = _firstTryCorrect[Position] == true ? CharState.Correct : CharState.Corrected;
            Advance();
        }
        else
        {
            WrongKeystrokes++;
            _states[Position] = CharState.Wrong;
            if (!Options.BlockOnError)
                Advance(); // Backspace mode: move on, you can go back and fix it
        }

        return correct;
    }

    /// <summary>Delete the last typed character (move the cursor back).</summary>
    public void Backspace()
    {
        if (IsFinished) return;

        // Block mode: the cursor is still on a red (wrong) character. Backspace just clears the mark.
        if (Position < Target.Length && _states[Position] == CharState.Wrong)
        {
            _states[Position] = CharState.Pending;
            _typed[Position] = null;
            return;
        }

        // Step back over auto-filled indentation, then remove one real character.
        while (Position > 0)
        {
            Position--;
            bool wasAutoFilled = _states[Position] == CharState.AutoFilled;
            _states[Position] = CharState.Pending;
            _typed[Position] = null;
            if (!wasAutoFilled) break;
        }
    }

    /// <summary>End the exercise early, e.g. when the time limit is reached.</summary>
    public void Stop()
    {
        if (IsFinished) return;
        IsPaused = false;
        Finish();
    }

    public void Pause()
    {
        if (IsPaused || IsFinished) return;
        IsPaused = true;
        StopClock();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        if (IsStarted && !IsFinished)
            _runningSince = _clock();
    }

    /// <summary>
    /// Cleans up a target text: Windows line endings become '\n', trailing
    /// spaces at line ends and empty lines at the end are removed (you
    /// couldn't see them anyway), non-breaking spaces become normal spaces.
    /// </summary>
    public static string NormalizeTarget(string text)
    {
        text = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace(' ', ' ');

        var sb = new StringBuilder();
        foreach (string line in text.Split('\n'))
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(line.TrimEnd(' ', '\t'));
        }
        return sb.ToString().TrimEnd('\n');
    }

    private void Advance()
    {
        bool passedNewline = Target[Position] == '\n';
        Position++;

        // Auto-indent: after a line break, skip the spaces/tabs at the start of the next line.
        if (passedNewline && Options.AutoIndent)
        {
            while (Position < Target.Length && Target[Position] is ' ' or '\t')
            {
                _states[Position] = CharState.AutoFilled;
                _typed[Position] = Target[Position];
                Position++;
            }
        }

        if (Position >= Target.Length)
            Finish();
    }

    private void Finish()
    {
        StopClock();
        IsFinished = true;
        Finished?.Invoke(this, EventArgs.Empty);
    }

    private void StopClock()
    {
        if (_runningSince is { } since)
        {
            _elapsedBeforePause += _clock() - since;
            _runningSince = null;
        }
    }
}
