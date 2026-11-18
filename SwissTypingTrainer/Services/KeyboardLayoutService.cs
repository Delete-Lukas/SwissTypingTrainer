using SwissTypingTrainer.Models;
using static SwissTypingTrainer.Models.Finger;

namespace SwissTypingTrainer.Services;

/// <summary>
/// The Swiss German keyboard (CH-DE, QWERTZ) as data.
///
/// It answers two questions:
///   1. What keys are there and where are they? (for the on-screen keyboard)
///   2. How do I type character X? (key, level, modifier, finger, dead key)
/// </summary>
public sealed class KeyboardLayoutService
{
    private readonly List<KeyDefinition> _keys;
    private readonly Dictionary<string, KeyDefinition> _keysById;
    private readonly Dictionary<char, KeyInfo> _charMap = new();

    // Capital umlauts have no key of their own on the Swiss keyboard
    // (Shift+ö gives é!). You type them with the ¨ dead key: ¨ then Shift+A = Ä.
    private static readonly (char DeadChar, char BaseChar, char Result)[] Compositions =
    {
        ('¨', 'A', 'Ä'),
        ('¨', 'O', 'Ö'),
        ('¨', 'U', 'Ü'),
    };

    public KeyboardLayoutService()
    {
        _keys = BuildKeys();
        _keysById = _keys.ToDictionary(k => k.Id);
        BuildCharacterMap();
    }

    /// <summary>All physical keys, row by row, left to right.</summary>
    public IReadOnlyList<KeyDefinition> Keys => _keys;

    /// <summary>All characters this layout can produce.</summary>
    public IReadOnlyCollection<char> SupportedCharacters => _charMap.Keys;

    public KeyDefinition GetKey(string id) => _keysById[id];

    public bool TryGetKeyInfo(char character, out KeyInfo info)
    {
        if (character == '\r') character = '\n'; // Windows line endings
        return _charMap.TryGetValue(character, out info!);
    }

    /// <summary>Like TryGetKeyInfo, but throws if the character cannot be typed.</summary>
    public KeyInfo GetKeyInfo(char character)
    {
        if (TryGetKeyInfo(character, out var info))
            return info;
        throw new KeyNotFoundException($"The character '{character}' (U+{(int)character:X4}) cannot be typed on the Swiss keyboard.");
    }

    /// <summary>Which hand a finger belongs to.</summary>
    public static Hand GetHand(Finger finger) => finger switch
    {
        LeftPinky or LeftRing or LeftMiddle or LeftIndex => Hand.Left,
        RightThumb or RightIndex or RightMiddle or RightRing or RightPinky => Hand.Right,
        Thumbs => Hand.Both,
        _ => Hand.None,
    };

    /// <summary>
    /// German hint text, e.g. "{ = AltGr (rechter Daumen) + ä (rechter kleiner Finger)".
    /// </summary>
    public string Describe(char character)
    {
        var info = GetKeyInfo(character);
        string shown = character switch
        {
            ' ' => "Leerzeichen",
            '\n' => "Zeilenumbruch",
            '\t' => "Tab",
            _ => character.ToString(),
        };

        var parts = new List<string>();
        for (int i = 0; i < info.Strokes.Count; i++)
        {
            var stroke = info.Strokes[i];
            // Second stroke of a dead key with Space: just say "then Space".
            if (i > 0 && stroke.Key.Id == "Space")
                parts.Add("dann Leertaste");
            else
                parts.Add((i > 0 ? "dann " : "") + DescribeStroke(stroke));
        }

        return $"{shown} = {string.Join(", ", parts)}";
    }

    private static string DescribeStroke(KeyStroke stroke)
    {
        string key = $"{stroke.Key.DisplayName} ({stroke.Finger.ToGerman()})";
        if (stroke.Modifier == ModifierKey.None)
            return key;
        return $"{stroke.Modifier.ToGerman()} ({stroke.ModifierFinger.ToGerman()}) + {key}";
    }

    // ------------------------------------------------------------------
    // Building the lookup table "character -> how to type it"
    // ------------------------------------------------------------------

    private void BuildCharacterMap()
    {
        // Go level by level: Normal first, then Shift, then AltGr.
        // Some characters exist twice (° is Shift+§ and AltGr+4); the
        // easier way (the lower level) wins because it is added first.
        foreach (var level in new[] { KeyLevel.Normal, KeyLevel.Shift, KeyLevel.AltGr })
        {
            foreach (var key in _keys)
            {
                var output = key.GetOutput(level);
                if (output is null || _charMap.ContainsKey(output.Character))
                    continue;

                var stroke = new KeyStroke(key, level, GetModifier(key, level));
                var strokes = output.IsDead
                    ? new[] { stroke, SpaceStroke() }   // dead key alone = dead key + Space
                    : new[] { stroke };

                _charMap[output.Character] = new KeyInfo(output.Character, strokes, GetCategory(output, level));
            }
        }

        // Characters made of dead key + letter (Ä Ö Ü).
        foreach (var (deadChar, baseChar, result) in Compositions)
        {
            var dead = _charMap[deadChar].FirstStroke;
            var letter = _charMap[baseChar].FirstStroke;
            _charMap[result] = new KeyInfo(result, new[] { dead, letter }, CharCategory.Letter);
        }
    }

    private KeyStroke SpaceStroke() => new(_keysById["Space"], KeyLevel.Normal, ModifierKey.None);

    /// <summary>
    /// Shift is pressed with the pinky of the OTHER hand:
    /// '(' = Shift+8 (right hand) -> left Shift. AltGr is always the right thumb.
    /// </summary>
    private static ModifierKey GetModifier(KeyDefinition key, KeyLevel level) => level switch
    {
        KeyLevel.Shift => GetHand(key.Finger) == Hand.Left ? ModifierKey.RightShift : ModifierKey.LeftShift,
        KeyLevel.AltGr => ModifierKey.AltGr,
        _ => ModifierKey.None,
    };

    private static CharCategory GetCategory(KeyOutput output, KeyLevel level)
    {
        char c = output.Character;
        if (c is ' ' or '\n' or '\t') return CharCategory.Whitespace;
        if (output.IsDead) return CharCategory.DeadKey;
        if (char.IsLetter(c)) return CharCategory.Letter;
        if (char.IsDigit(c)) return CharCategory.Number;
        return level switch
        {
            KeyLevel.Shift => CharCategory.ShiftSymbol,
            KeyLevel.AltGr => CharCategory.AltGrSymbol,
            _ => CharCategory.Symbol,
        };
    }

    // ------------------------------------------------------------------
    // The physical keyboard (Windows "Deutsch (Schweiz)" layout)
    // ------------------------------------------------------------------

    private static List<KeyDefinition> BuildKeys()
    {
        var rows = new List<KeyDefinition[]>
        {
            // Row 0: number row          normal       Shift        AltGr
            new[]
            {
                Key("Section",    LeftPinky,  Out('§'),    Out('°')),
                Key("D1",         LeftPinky,  Out('1'),    Out('+'),    Out('¦')),
                Key("D2",         LeftRing,   Out('2'),    Out('"'),    Out('@')),
                Key("D3",         LeftMiddle, Out('3'),    Out('*'),    Out('#')),
                Key("D4",         LeftIndex,  Out('4'),    Out('ç'),    Out('°')),
                Key("D5",         LeftIndex,  Out('5'),    Out('%'),    Out('§')),
                Key("D6",         RightIndex, Out('6'),    Out('&'),    Out('¬')),
                Key("D7",         RightIndex, Out('7'),    Out('/'),    Out('|')),
                Key("D8",         RightMiddle,Out('8'),    Out('('),    Out('¢')),
                Key("D9",         RightRing,  Out('9'),    Out(')')),
                Key("D0",         RightPinky, Out('0'),    Out('=')),
                Key("Apostrophe", RightPinky, Out('\''),   Out('?'),    Dead('´')),
                Key("Caret",      RightPinky, Dead('^'),   Dead('`'),   Dead('~')),
                Special("Backspace", RightPinky, "Backspace", width: 2),
            },
            // Row 1: top row
            new[]
            {
                Special("Tab", LeftPinky, "Tab", width: 1.5, output: '\t'),
                Letter("Q", LeftPinky),
                Letter("W", LeftRing),
                Key("E",          LeftMiddle, Out('e'),    Out('E'),    Out('€')),
                Letter("R", LeftIndex),
                Letter("T", LeftIndex),
                Letter("Z", RightIndex),
                Letter("U", RightIndex),
                Letter("I", RightMiddle),
                Letter("O", RightRing),
                Letter("P", RightPinky),
                Key("UE",         RightPinky, Out('ü'),    Out('è'),    Out('[')),
                Key("Diaeresis",  RightPinky, Dead('¨'),   Out('!'),    Out(']')),
                Special("Enter", RightPinky, "Enter", width: 1.5, rowSpan: 2, output: '\n'),
            },
            // Row 2: home row (the Enter key from row 1 reaches down into this row)
            new[]
            {
                Special("CapsLock", LeftPinky, "Caps", width: 1.75),
                Letter("A", LeftPinky),
                Letter("S", LeftRing),
                Letter("D", LeftMiddle),
                Letter("F", LeftIndex),
                Letter("G", LeftIndex),
                Letter("H", RightIndex),
                Letter("J", RightIndex),
                Letter("K", RightMiddle),
                Letter("L", RightRing),
                Key("OE",         RightPinky, Out('ö'),    Out('é')),
                Key("AE",         RightPinky, Out('ä'),    Out('à'),    Out('{')),
                Key("Dollar",     RightPinky, Out('$'),    Out('£'),    Out('}')),
            },
            // Row 3: bottom row
            new[]
            {
                Modifier("LeftShift", LeftPinky, "Shift", width: 1.25),
                Key("Less",       LeftPinky,  Out('<'),    Out('>'),    Out('\\')),
                Letter("Y", LeftPinky),
                Letter("X", LeftRing),
                Letter("C", LeftMiddle),
                Letter("V", LeftIndex),
                Letter("B", LeftIndex),
                Letter("N", RightIndex),
                Letter("M", RightIndex),
                Key("Comma",      RightMiddle,Out(','),    Out(';')),
                Key("Period",     RightRing,  Out('.'),    Out(':')),
                Key("Minus",      RightPinky, Out('-'),    Out('_')),
                Modifier("RightShift", RightPinky, "Shift", width: 2.75),
            },
            // Row 4: Space row
            new[]
            {
                Modifier("LeftCtrl",  None, "Ctrl", width: 1.25),
                Modifier("LeftWin",   None, "Win",  width: 1.25),
                Modifier("LeftAlt",   None, "Alt",  width: 1.25),
                new KeyDefinition { Id = "Space", Finger = Thumbs, Label = "Leertaste", Width = 6.25, Normal = Out(' ') },
                Modifier("AltGr",     RightThumb, "AltGr", width: 1.25),
                Modifier("RightWin",  None, "Win",  width: 1.25),
                Modifier("Menu",      None, "Menü", width: 1.25),
                Modifier("RightCtrl", None, "Ctrl", width: 1.25),
            },
        };

        // Give every key its row number and X position (keys sit side by side).
        var result = new List<KeyDefinition>();
        for (int row = 0; row < rows.Count; row++)
        {
            double x = 0;
            foreach (var key in rows[row])
            {
                key.Row = row;
                key.X = x;
                x += key.Width;
                result.Add(key);
            }
        }
        return result;
    }

    // Small helpers so the table above stays readable.
    private static KeyOutput Out(char c) => new(c);
    private static KeyOutput Dead(char c) => new(c, IsDead: true);

    private static KeyDefinition Key(string id, Finger finger, KeyOutput normal, KeyOutput? shift = null, KeyOutput? altGr = null) =>
        new() { Id = id, Finger = finger, Normal = normal, Shift = shift, AltGr = altGr };

    /// <summary>A letter key: lowercase normal, uppercase with Shift.</summary>
    private static KeyDefinition Letter(string id, Finger finger) =>
        Key(id, finger, Out(char.ToLowerInvariant(id[0])), Out(id[0]));

    private static KeyDefinition Special(string id, Finger finger, string label, double width, int rowSpan = 1, char? output = null) =>
        new()
        {
            Id = id, Kind = KeyKind.Control, Finger = finger, Label = label, Width = width, RowSpan = rowSpan,
            Normal = output is null ? null : Out(output.Value),
        };

    private static KeyDefinition Modifier(string id, Finger finger, string label, double width) =>
        new() { Id = id, Kind = KeyKind.Modifier, Finger = finger, Label = label, Width = width };
}
