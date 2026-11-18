using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer.Tests;

public class KeyboardViewModelTests
{
    private readonly KeyboardLayoutService _layout = new();
    private readonly KeyboardViewModel _keyboard;

    public KeyboardViewModelTests()
    {
        _keyboard = new KeyboardViewModel(_layout);
    }

    private void HighlightFirstStroke(char c) => _keyboard.Highlight(_layout.GetKeyInfo(c).FirstStroke);

    private string[] Targets() => _keyboard.Keys.Where(k => k.IsTarget).Select(k => k.Key.Id).ToArray();
    private string[] Modifiers() => _keyboard.Keys.Where(k => k.IsModifierTarget).Select(k => k.Key.Id).ToArray();

    [Theory]
    [InlineData('{', "AE", "AltGr")]
    [InlineData('(', "D8", "LeftShift")]
    [InlineData('+', "D1", "RightShift")]
    [InlineData('\\', "Less", "AltGr")]
    [InlineData('~', "Caret", "AltGr")]
    public void Highlights_key_and_modifier(char c, string keyId, string modifierId)
    {
        HighlightFirstStroke(c);
        Assert.Equal(new[] { keyId }, Targets());
        Assert.Equal(new[] { modifierId }, Modifiers());
    }

    [Fact]
    public void Character_without_modifier_highlights_only_the_key()
    {
        HighlightFirstStroke('$');
        Assert.Equal(new[] { "Dollar" }, Targets());
        Assert.Empty(Modifiers());
    }

    [Fact]
    public void Highlight_null_clears_everything()
    {
        HighlightFirstStroke('{');
        _keyboard.Highlight(null);
        Assert.Empty(Targets());
        Assert.Empty(Modifiers());
    }

    [Fact]
    public void Every_layout_key_is_on_the_keyboard()
    {
        Assert.Equal(_layout.Keys.Count, _keyboard.Keys.Count);
    }

    [Fact]
    public void Key_labels_show_all_three_levels()
    {
        var d7 = _keyboard.GetKey("D7");
        Assert.Equal("7", d7.NormalLabel);
        Assert.Equal("/", d7.ShiftLabel);
        Assert.Equal("|", d7.AltGrLabel);

        var e = _keyboard.GetKey("E");
        Assert.Equal("E", e.LetterLabel); // letters show the capital letter
        Assert.Equal("€", e.AltGrLabel);

        var caret = _keyboard.GetKey("Caret");
        Assert.True(caret.NormalIsDead && caret.ShiftIsDead && caret.AltGrIsDead);

        Assert.Equal("Shift", _keyboard.GetKey("LeftShift").CenterLabel);
    }

    [Fact]
    public void Keys_do_not_overlap_within_a_row()
    {
        foreach (var row in _keyboard.Keys.GroupBy(k => k.Key.Row))
        {
            var ordered = row.OrderBy(k => k.Left).ToList();
            for (int i = 1; i < ordered.Count; i++)
                Assert.True(ordered[i].Left >= ordered[i - 1].Left + ordered[i - 1].Width,
                    $"{ordered[i - 1].Key.Id} overlaps {ordered[i].Key.Id}");
        }
    }
}
