using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Views.Controls;

/// <summary>
/// Shows the target text of a TypingEngine: one "Run" (piece of text) per
/// character, colored by its state (green = correct, red = wrong, ...),
/// with a highlighted cursor.
///
/// The ViewModel increases "Version" after every key press; that tells this
/// control to repaint.
/// </summary>
public sealed class TypingTextBlock : TextBlock
{
    private readonly List<Run> _runs = new();
    private int _lastScrolledPosition = -1;

    public static readonly DependencyProperty EngineProperty = DependencyProperty.Register(
        nameof(Engine), typeof(TypingEngine), typeof(TypingTextBlock),
        new PropertyMetadata(null, (d, _) => ((TypingTextBlock)d).Rebuild()));

    public static readonly DependencyProperty VersionProperty = DependencyProperty.Register(
        nameof(Version), typeof(int), typeof(TypingTextBlock),
        new PropertyMetadata(0, (d, _) => ((TypingTextBlock)d).UpdateColors()));

    public static readonly DependencyProperty ShowWhitespaceProperty = DependencyProperty.Register(
        nameof(ShowWhitespace), typeof(bool), typeof(TypingTextBlock),
        new PropertyMetadata(false, (d, _) => ((TypingTextBlock)d).UpdateColors()));

    public TypingEngine? Engine
    {
        get => (TypingEngine?)GetValue(EngineProperty);
        set => SetValue(EngineProperty, value);
    }

    public int Version
    {
        get => (int)GetValue(VersionProperty);
        set => SetValue(VersionProperty, value);
    }

    /// <summary>Show · for spaces and → for tabs.</summary>
    public bool ShowWhitespace
    {
        get => (bool)GetValue(ShowWhitespaceProperty);
        set => SetValue(ShowWhitespaceProperty, value);
    }

    /// <summary>Creates one Run per character. Called when a new exercise starts.</summary>
    private void Rebuild()
    {
        Inlines.Clear();
        _runs.Clear();
        _lastScrolledPosition = -1;
        if (Engine is null) return;

        foreach (char c in Engine.Target)
        {
            var run = new Run();
            _runs.Add(run);
            Inlines.Add(run);
            if (c == '\n')
                Inlines.Add(new LineBreak()); // the ↵ symbol stays at the end of the line
        }
        UpdateColors();
    }

    /// <summary>Sets text and colors of every character according to the engine state.</summary>
    private void UpdateColors()
    {
        if (Engine is null || _runs.Count != Engine.Target.Length) return;

        // Look up the theme colors once per repaint.
        var text = GetBrush("TextBrush");
        var muted = GetBrush("MutedTextBrush");
        var correct = GetBrush("CorrectBrush");
        var corrected = GetBrush("CorrectedBrush");
        var wrong = GetBrush("WrongBrush");
        var wrongBack = GetBrush("WrongBackgroundBrush");
        var cursorBack = GetBrush("CursorBrush");

        for (int i = 0; i < _runs.Count; i++)
        {
            char c = Engine.Target[i];
            var state = Engine.GetState(i);
            var run = _runs[i];

            string display = GetDisplayText(c, showWhitespace: ShowWhitespace || state == CharState.Wrong);
            if (run.Text != display) run.Text = display;

            bool isWhitespaceSymbol = c is ' ' or '\t' or '\n';
            Brush? foreground = state switch
            {
                CharState.Correct => correct,
                CharState.Corrected => corrected,
                CharState.Wrong => wrong,
                CharState.AutoFilled => muted,
                _ => isWhitespaceSymbol ? muted : text,
            };
            Brush? background = state == CharState.Wrong ? wrongBack : null;
            if (i == Engine.Position && !Engine.IsFinished)
                background = cursorBack;

            if (!ReferenceEquals(run.Foreground, foreground)) run.Foreground = foreground;
            if (!ReferenceEquals(run.Background, background)) run.Background = background;
        }

        ScrollCursorIntoView();
    }

    private static string GetDisplayText(char c, bool showWhitespace) => c switch
    {
        ' ' => showWhitespace ? "·" : " ",
        '\t' => showWhitespace ? "→   " : "    ",
        '\n' => "↵",
        _ => c.ToString(),
    };

    /// <summary>For long code: scroll so the cursor stays visible.</summary>
    private void ScrollCursorIntoView()
    {
        if (Engine is null || _runs.Count == 0 || Engine.Position == _lastScrolledPosition) return;
        _lastScrolledPosition = Engine.Position;

        var run = _runs[Math.Min(Engine.Position, _runs.Count - 1)];
        // Wait until WPF has laid out the text, then ask the ScrollViewer to show the cursor.
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            Rect rect = run.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            if (rect.IsEmpty) return;
            rect.Inflate(60, 50); // keep some space around the cursor
            BringIntoView(rect);
        });
    }

    private Brush? GetBrush(string key) => TryFindResource(key) as Brush;
}
