namespace SwissTypingTrainer.Models;

// Small enums that describe the keyboard. They are grouped in one file because
// each of them is only a few lines long.

/// <summary>The finger that presses a key (10-finger system).</summary>
public enum Finger
{
    None,        // keys we never train (Ctrl, Win, ...)
    LeftPinky,
    LeftRing,
    LeftMiddle,
    LeftIndex,
    Thumbs,      // Space: either thumb
    RightThumb,  // AltGr
    RightIndex,
    RightMiddle,
    RightRing,
    RightPinky,
}

public enum Hand
{
    None,
    Left,
    Right,
    Both,
}

/// <summary>Which of the three characters printed on a key is produced.</summary>
public enum KeyLevel
{
    Normal,
    Shift,
    AltGr,
}

/// <summary>The modifier key that must be held down for a key stroke.</summary>
public enum ModifierKey
{
    None,
    LeftShift,
    RightShift,
    AltGr,
}

/// <summary>Groups characters for statistics ("AltGr symbols: 82 %").</summary>
public enum CharCategory
{
    Letter,        // a-z, A-Z, ü ö ä è é à ç, Ä Ö Ü
    Number,        // 0-9
    Symbol,        // symbols without modifier: , . - ' < $ §
    ShiftSymbol,   // + " * % & / ( ) = ? ; : _ > ! ...
    AltGrSymbol,   // @ # | \ [ ] { } € ...
    DeadKey,       // ^ ` ´ ~ ¨ typed alone (dead key + Space)
    Whitespace,    // Space, Enter, Tab
}

/// <summary>What kind of physical key this is.</summary>
public enum KeyKind
{
    Character,  // produces characters (letters, digits, symbols, Space)
    Control,    // Enter, Tab, Backspace, CapsLock
    Modifier,   // Shift, AltGr, Ctrl, Alt, Win
}
