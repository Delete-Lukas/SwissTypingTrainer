namespace SwissTypingTrainer.Models;

/// <summary>
/// One key press: which key, on which level, and which modifier must be held.
/// Example: '{' = key "AE" (ä), level AltGr, modifier AltGr.
/// </summary>
public sealed record KeyStroke(KeyDefinition Key, KeyLevel Level, ModifierKey Modifier)
{
    /// <summary>Finger for the main key.</summary>
    public Finger Finger => Key.Finger;

    /// <summary>Finger for the modifier key (None if no modifier).</summary>
    public Finger ModifierFinger => Modifier switch
    {
        ModifierKey.LeftShift => Finger.LeftPinky,
        ModifierKey.RightShift => Finger.RightPinky,
        ModifierKey.AltGr => Finger.RightThumb,
        _ => Finger.None,
    };
}

/// <summary>
/// Everything the trainer needs to know about how to type one character.
/// Most characters need one key stroke. Dead-key characters need two:
///   '^' = [^ key] then [Space]
///   'Ä' = [¨ key] then [Shift + a]
/// </summary>
public sealed class KeyInfo
{
    public KeyInfo(char character, IReadOnlyList<KeyStroke> strokes, CharCategory category)
    {
        if (strokes.Count == 0)
            throw new ArgumentException("A character needs at least one key stroke.", nameof(strokes));

        Character = character;
        Strokes = strokes;
        Category = category;
    }

    public char Character { get; }

    /// <summary>The key strokes in the order they must be pressed.</summary>
    public IReadOnlyList<KeyStroke> Strokes { get; }

    public CharCategory Category { get; }

    // Shortcuts for the first (main) stroke, which is what you need most of the time.
    public KeyStroke FirstStroke => Strokes[0];
    public KeyDefinition Key => FirstStroke.Key;
    public KeyLevel Level => FirstStroke.Level;
    public ModifierKey Modifier => FirstStroke.Modifier;
    public Finger Finger => FirstStroke.Finger;

    /// <summary>True if the first key is a dead key (needs a second key stroke).</summary>
    public bool StartsWithDeadKey => Strokes.Count > 1;

    public override string ToString() => $"'{Character}' ({Category})";
}
