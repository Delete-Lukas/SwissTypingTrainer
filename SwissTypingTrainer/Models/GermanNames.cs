namespace SwissTypingTrainer.Models;

/// <summary>
/// German display texts for the enums (the UI is in German).
/// Usage: Finger.RightPinky.ToGerman() -> "rechter kleiner Finger".
/// </summary>
public static class GermanNames
{
    public static string ToGerman(this Finger finger) => finger switch
    {
        Finger.LeftPinky => "linker kleiner Finger",
        Finger.LeftRing => "linker Ringfinger",
        Finger.LeftMiddle => "linker Mittelfinger",
        Finger.LeftIndex => "linker Zeigefinger",
        Finger.Thumbs => "Daumen",
        Finger.RightThumb => "rechter Daumen",
        Finger.RightIndex => "rechter Zeigefinger",
        Finger.RightMiddle => "rechter Mittelfinger",
        Finger.RightRing => "rechter Ringfinger",
        Finger.RightPinky => "rechter kleiner Finger",
        _ => "-",
    };

    public static string ToGerman(this ModifierKey modifier) => modifier switch
    {
        ModifierKey.LeftShift => "Shift links",
        ModifierKey.RightShift => "Shift rechts",
        ModifierKey.AltGr => "AltGr",
        _ => "keine",
    };

    public static string ToGerman(this KeyLevel level) => level switch
    {
        KeyLevel.Shift => "Shift",
        KeyLevel.AltGr => "AltGr",
        _ => "normal",
    };

    public static string ToGerman(this CharCategory category) => category switch
    {
        CharCategory.Letter => "Buchstaben",
        CharCategory.Number => "Zahlen",
        CharCategory.Symbol => "Symbole ohne Modifier",
        CharCategory.ShiftSymbol => "Shift-Symbole",
        CharCategory.AltGrSymbol => "AltGr-Symbole",
        CharCategory.DeadKey => "Tottasten",
        CharCategory.Whitespace => "Leerzeichen & Umbruch",
        _ => category.ToString(),
    };
}
