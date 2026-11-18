namespace SwissTypingTrainer.Models;

/// <summary>
/// One character printed on a key. IsDead = true means it is a dead key:
/// pressing it produces nothing until the next key is pressed.
/// </summary>
public sealed record KeyOutput(char Character, bool IsDead = false);

/// <summary>
/// A physical key on the Swiss keyboard, with its position, finger
/// and the characters on its three levels (normal / Shift / AltGr).
/// </summary>
public sealed class KeyDefinition
{
    /// <summary>Unique name, e.g. "A", "D8" (digit 8), "AE" (ä), "Space".</summary>
    public required string Id { get; init; }

    public KeyKind Kind { get; init; } = KeyKind.Character;

    /// <summary>Row 0 = number row ... row 4 = Space row. Set by the layout service.</summary>
    public int Row { get; set; }

    /// <summary>Left edge in "key units" (1 = width of a normal key). Set by the layout service.</summary>
    public double X { get; set; }

    /// <summary>Width in key units (Backspace is 2, Space is 6.25, ...).</summary>
    public double Width { get; init; } = 1;

    /// <summary>The Swiss (ISO) Enter key is two rows high.</summary>
    public int RowSpan { get; init; } = 1;

    public Finger Finger { get; init; }

    /// <summary>Text for keys without a character, e.g. "Shift" or "Enter".</summary>
    public string? Label { get; init; }

    public KeyOutput? Normal { get; init; }
    public KeyOutput? Shift { get; init; }
    public KeyOutput? AltGr { get; init; }

    /// <summary>Returns the character on the given level, or null if that level is empty.</summary>
    public KeyOutput? GetOutput(KeyLevel level) => level switch
    {
        KeyLevel.Normal => Normal,
        KeyLevel.Shift => Shift,
        KeyLevel.AltGr => AltGr,
        _ => null,
    };

    /// <summary>Short name used in hints: the label, or the normal character ("ä").</summary>
    public string DisplayName => Label ?? Normal?.Character.ToString() ?? Id;

    public override string ToString() => Id;
}
