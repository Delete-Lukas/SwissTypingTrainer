using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class KeyboardLayoutServiceTests
{
    private readonly KeyboardLayoutService _layout = new();

    // character, key id, level, modifier, finger of the main key
    [Theory]
    // no modifier
    [InlineData('a', "A", KeyLevel.Normal, ModifierKey.None, Finger.LeftPinky)]
    [InlineData('ö', "OE", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData(',', "Comma", KeyLevel.Normal, ModifierKey.None, Finger.RightMiddle)]
    [InlineData('.', "Period", KeyLevel.Normal, ModifierKey.None, Finger.RightRing)]
    [InlineData('-', "Minus", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData('\'', "Apostrophe", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData('<', "Less", KeyLevel.Normal, ModifierKey.None, Finger.LeftPinky)]
    [InlineData('$', "Dollar", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData('§', "Section", KeyLevel.Normal, ModifierKey.None, Finger.LeftPinky)]
    [InlineData('5', "D5", KeyLevel.Normal, ModifierKey.None, Finger.LeftIndex)]
    [InlineData('6', "D6", KeyLevel.Normal, ModifierKey.None, Finger.RightIndex)]
    // Shift: always the pinky of the other hand
    [InlineData('+', "D1", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftPinky)]
    [InlineData('"', "D2", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftRing)]
    [InlineData('*', "D3", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftMiddle)]
    [InlineData('%', "D5", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftIndex)]
    [InlineData('&', "D6", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightIndex)]
    [InlineData('/', "D7", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightIndex)]
    [InlineData('(', "D8", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightMiddle)]
    [InlineData(')', "D9", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightRing)]
    [InlineData('=', "D0", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('?', "Apostrophe", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData(';', "Comma", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightMiddle)]
    [InlineData(':', "Period", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightRing)]
    [InlineData('_', "Minus", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('>', "Less", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftPinky)]
    [InlineData('!', "Diaeresis", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('Q', "Q", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftPinky)]
    [InlineData('P', "P", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('é', "OE", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('à', "AE", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('è', "UE", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('ç', "D4", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftIndex)]
    [InlineData('°', "Section", KeyLevel.Shift, ModifierKey.RightShift, Finger.LeftPinky)] // also AltGr+4; Shift+§ is easier
    // AltGr: right thumb
    [InlineData('@', "D2", KeyLevel.AltGr, ModifierKey.AltGr, Finger.LeftRing)]
    [InlineData('#', "D3", KeyLevel.AltGr, ModifierKey.AltGr, Finger.LeftMiddle)]
    [InlineData('|', "D7", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightIndex)]
    [InlineData('\\', "Less", KeyLevel.AltGr, ModifierKey.AltGr, Finger.LeftPinky)]
    [InlineData('[', "UE", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData(']', "Diaeresis", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData('{', "AE", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData('}', "Dollar", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData('€', "E", KeyLevel.AltGr, ModifierKey.AltGr, Finger.LeftMiddle)]
    [InlineData('¦', "D1", KeyLevel.AltGr, ModifierKey.AltGr, Finger.LeftPinky)]
    [InlineData('¬', "D6", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightIndex)]
    [InlineData('¢', "D8", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightMiddle)]
    // dead keys (first stroke)
    [InlineData('^', "Caret", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData('`', "Caret", KeyLevel.Shift, ModifierKey.LeftShift, Finger.RightPinky)]
    [InlineData('~', "Caret", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData('´', "Apostrophe", KeyLevel.AltGr, ModifierKey.AltGr, Finger.RightPinky)]
    [InlineData('¨', "Diaeresis", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    // whitespace
    [InlineData(' ', "Space", KeyLevel.Normal, ModifierKey.None, Finger.Thumbs)]
    [InlineData('\n', "Enter", KeyLevel.Normal, ModifierKey.None, Finger.RightPinky)]
    [InlineData('\t', "Tab", KeyLevel.Normal, ModifierKey.None, Finger.LeftPinky)]
    public void Character_maps_to_correct_key_level_modifier_and_finger(
        char c, string keyId, KeyLevel level, ModifierKey modifier, Finger finger)
    {
        var info = _layout.GetKeyInfo(c);

        Assert.Equal(keyId, info.Key.Id);
        Assert.Equal(level, info.Level);
        Assert.Equal(modifier, info.Modifier);
        Assert.Equal(finger, info.Finger);
    }

    [Theory]
    [InlineData('^')]
    [InlineData('`')]
    [InlineData('~')]
    [InlineData('´')]
    [InlineData('¨')]
    public void Dead_key_alone_is_dead_key_then_space(char c)
    {
        var info = _layout.GetKeyInfo(c);

        Assert.Equal(CharCategory.DeadKey, info.Category);
        Assert.Equal(2, info.Strokes.Count);
        Assert.True(info.Key.GetOutput(info.Level)!.IsDead);
        Assert.Equal("Space", info.Strokes[1].Key.Id);
    }

    [Theory]
    [InlineData('Ä', "A")]
    [InlineData('Ö', "O")]
    [InlineData('Ü', "U")]
    public void Capital_umlaut_is_diaeresis_then_shift_letter(char c, string letterKey)
    {
        var info = _layout.GetKeyInfo(c);

        Assert.Equal(CharCategory.Letter, info.Category);
        Assert.Equal("Diaeresis", info.Strokes[0].Key.Id);
        Assert.Equal(letterKey, info.Strokes[1].Key.Id);
        Assert.Equal(KeyLevel.Shift, info.Strokes[1].Level);
    }

    [Theory]
    [InlineData('a', CharCategory.Letter)]
    [InlineData('Z', CharCategory.Letter)]
    [InlineData('ü', CharCategory.Letter)]
    [InlineData('é', CharCategory.Letter)]
    [InlineData('7', CharCategory.Number)]
    [InlineData(',', CharCategory.Symbol)]
    [InlineData('$', CharCategory.Symbol)]
    [InlineData('(', CharCategory.ShiftSymbol)]
    [InlineData('£', CharCategory.ShiftSymbol)]
    [InlineData('{', CharCategory.AltGrSymbol)]
    [InlineData('@', CharCategory.AltGrSymbol)]
    [InlineData('^', CharCategory.DeadKey)]
    [InlineData(' ', CharCategory.Whitespace)]
    [InlineData('\n', CharCategory.Whitespace)]
    public void Character_has_correct_category(char c, CharCategory category)
    {
        Assert.Equal(category, _layout.GetKeyInfo(c).Category);
    }

    [Fact]
    public void Shift_is_always_pressed_with_the_other_hand()
    {
        foreach (char c in _layout.SupportedCharacters)
        {
            foreach (var stroke in _layout.GetKeyInfo(c).Strokes.Where(s => s.Level == KeyLevel.Shift))
            {
                var keyHand = KeyboardLayoutService.GetHand(stroke.Finger);
                var shiftHand = KeyboardLayoutService.GetHand(stroke.ModifierFinger);
                Assert.NotEqual(keyHand, shiftHand);
            }
        }
    }

    [Fact]
    public void All_important_code_characters_can_be_typed()
    {
        const string codeChars = ",.-'<$+\"*%&/()=?;:_>!`@#|\\~[]{}´€^0123456789";
        foreach (char c in codeChars)
            Assert.True(_layout.TryGetKeyInfo(c, out _), $"Missing character: {c}");
    }

    [Fact]
    public void Every_character_key_has_a_finger()
    {
        foreach (var key in _layout.Keys.Where(k => k.Normal is not null))
            Assert.NotEqual(Finger.None, key.Finger);
    }

    [Fact]
    public void Layout_has_the_swiss_key_count_per_row()
    {
        // Character keys per row: 13 in the number row, 12 in the top and home rows, 11 in the bottom row.
        int[] expected = { 13, 12, 12, 11 };
        for (int row = 0; row < expected.Length; row++)
        {
            int count = _layout.Keys.Count(k => k.Row == row && k.Kind == KeyKind.Character);
            Assert.Equal(expected[row], count);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void Rows_are_15_units_wide(int row)
    {
        var last = _layout.Keys.Where(k => k.Row == row).OrderBy(k => k.X).Last();
        Assert.Equal(15, last.X + last.Width, precision: 3);
    }

    [Theory]
    [InlineData('{', "{ = AltGr (rechter Daumen) + ä (rechter kleiner Finger)")]
    [InlineData('(', "( = Shift links (linker kleiner Finger) + 8 (rechter Mittelfinger)")]
    [InlineData('a', "a = a (linker kleiner Finger)")]
    [InlineData('^', "^ = ^ (rechter kleiner Finger), dann Leertaste")]
    [InlineData('~', "~ = AltGr (rechter Daumen) + ^ (rechter kleiner Finger), dann Leertaste")]
    [InlineData('Ä', "Ä = ¨ (rechter kleiner Finger), dann Shift rechts (rechter kleiner Finger) + a (linker kleiner Finger)")]
    public void Describe_gives_german_hint(char c, string expected)
    {
        Assert.Equal(expected, _layout.Describe(c));
    }

    [Fact]
    public void Unknown_character_throws()
    {
        Assert.False(_layout.TryGetKeyInfo('ß', out _)); // no ß on the Swiss keyboard
        Assert.Throws<KeyNotFoundException>(() => _layout.GetKeyInfo('ß'));
    }
}
