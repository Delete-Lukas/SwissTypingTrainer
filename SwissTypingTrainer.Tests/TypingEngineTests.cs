using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class TypingEngineTests
{
    // A fake clock: the tests decide what time it is.
    private DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private TypingEngine Create(string target, bool blockOnError = false, bool autoIndent = false) =>
        new(target, new TypingOptions { BlockOnError = blockOnError, AutoIndent = autoIndent }, () => _now);

    [Fact]
    public void Typing_everything_correctly_finishes_with_100_percent()
    {
        var engine = Create("a{b}");
        int finishedCount = 0;
        engine.Finished += (_, _) => finishedCount++;

        engine.TypeText("a{b}");

        Assert.True(engine.IsFinished);
        Assert.Equal(1, finishedCount);
        Assert.Equal(100, engine.Accuracy);
        Assert.Equal(0, engine.ErrorCount);
        Assert.Equal(CharState.Correct, engine.GetState(1));
    }

    [Fact]
    public void Wrong_character_in_backspace_mode_moves_on_and_counts_as_error()
    {
        var engine = Create("{}");

        bool correct = engine.TypeChar('['); // typical mix-up: [ instead of {

        Assert.False(correct);
        Assert.Equal(1, engine.Position);
        Assert.Equal(CharState.Wrong, engine.GetState(0));
        Assert.Equal('[', engine.GetTyped(0));
        Assert.Equal(1, engine.ErrorCount);
    }

    [Fact]
    public void Fixing_an_error_with_backspace_still_counts_the_error()
    {
        var engine = Create("ab");

        engine.TypeChar('x');
        engine.Backspace();
        engine.TypeChar('a');
        engine.TypeChar('b');

        Assert.True(engine.IsFinished);
        Assert.Equal(CharState.Corrected, engine.GetState(0));
        Assert.Equal(1, engine.ErrorCount);
        Assert.Equal(50, engine.Accuracy); // 1 of 2 positions right on the first try
    }

    [Fact]
    public void Block_mode_does_not_move_on_after_an_error()
    {
        var engine = Create("ab", blockOnError: true);

        engine.TypeChar('x');
        engine.TypeChar('y');

        Assert.Equal(0, engine.Position);
        Assert.Equal(CharState.Wrong, engine.GetState(0));
        Assert.Equal(1, engine.ErrorCount);      // one position wrong
        Assert.Equal(2, engine.WrongKeystrokes); // but two wrong key presses

        engine.TypeChar('a');
        Assert.Equal(1, engine.Position);
        Assert.Equal(CharState.Corrected, engine.GetState(0));
    }

    [Fact]
    public void Backspace_in_block_mode_clears_the_red_mark()
    {
        var engine = Create("ab", blockOnError: true);
        engine.TypeChar('a');
        engine.TypeChar('x');

        engine.Backspace();

        Assert.Equal(1, engine.Position);
        Assert.Equal(CharState.Pending, engine.GetState(1));
        Assert.Equal(CharState.Correct, engine.GetState(0));
    }

    [Fact]
    public void Backspace_at_start_does_nothing()
    {
        var engine = Create("ab");
        engine.Backspace();
        Assert.Equal(0, engine.Position);
    }

    [Fact]
    public void Dead_key_followed_by_other_key_arrives_as_two_characters()
    {
        // On Windows, ^ followed by = produces "^=" in a single TextInput event.
        var engine = Create("a ^= b");

        engine.TypeText("a ");
        engine.TypeText("^=");
        engine.TypeText(" b");

        Assert.True(engine.IsFinished);
        Assert.Equal(100, engine.Accuracy);
    }

    [Fact]
    public void Enter_from_wpf_is_carriage_return_and_matches_newline()
    {
        var engine = Create("a\nb");
        engine.TypeText("a\rb");
        Assert.True(engine.IsFinished);
        Assert.Equal(0, engine.ErrorCount);
    }

    [Fact]
    public void Auto_indent_skips_leading_spaces_after_enter()
    {
        var engine = Create("{\n    x;\n}", autoIndent: true);

        engine.TypeChar('{');
        engine.TypeChar('\n');

        Assert.Equal(6, engine.Position); // jumped over the 4 spaces
        Assert.Equal(CharState.AutoFilled, engine.GetState(2));
        Assert.Equal('x', engine.ExpectedChar);
    }

    [Fact]
    public void Without_auto_indent_you_type_the_spaces_yourself()
    {
        var engine = Create("{\n  x", autoIndent: false);
        engine.TypeText("{\n");
        Assert.Equal(' ', engine.ExpectedChar);
    }

    [Fact]
    public void Backspace_jumps_back_over_auto_filled_indentation()
    {
        var engine = Create("{\n    x", autoIndent: true);
        engine.TypeText("{\n");

        engine.Backspace();

        Assert.Equal(1, engine.Position); // back on the line break
        Assert.Equal(CharState.Pending, engine.GetState(1));
        Assert.Equal(CharState.Pending, engine.GetState(3));
    }

    [Fact]
    public void Auto_filled_characters_do_not_count_for_accuracy()
    {
        var engine = Create("{\n    x", autoIndent: true);
        engine.TypeText("{\nx");
        Assert.True(engine.IsFinished);
        Assert.Equal(100, engine.Accuracy);
    }

    [Fact]
    public void Wpm_counts_five_characters_as_one_word()
    {
        var engine = Create(new string('a', 25));

        engine.TypeChar('a');        // clock starts here
        _now = _now.AddMinutes(1);
        engine.TypeText(new string('a', 24));

        Assert.Equal(1.0, engine.Elapsed.TotalMinutes, precision: 6);
        Assert.Equal(5.0, engine.Wpm, precision: 6); // 25 chars / 5 = 5 words in 1 minute
    }

    [Fact]
    public void Pause_time_is_not_counted()
    {
        var engine = Create("abc");
        engine.TypeChar('a');
        _now = _now.AddSeconds(10);
        engine.Pause();
        _now = _now.AddMinutes(5);   // coffee break
        engine.Resume();
        _now = _now.AddSeconds(5);
        engine.TypeChar('b');

        Assert.Equal(15, engine.Elapsed.TotalSeconds, precision: 6);
    }

    [Fact]
    public void Typing_while_paused_resumes()
    {
        var engine = Create("abc");
        engine.TypeChar('a');
        engine.Pause();
        engine.TypeChar('b');
        Assert.False(engine.IsPaused);
    }

    [Fact]
    public void Clock_stops_when_finished()
    {
        var engine = Create("ab");
        engine.TypeChar('a');
        _now = _now.AddSeconds(3);
        engine.TypeChar('b');
        _now = _now.AddMinutes(10);

        Assert.Equal(3, engine.Elapsed.TotalSeconds, precision: 6);
    }

    [Fact]
    public void Keystrokes_are_recorded_for_statistics()
    {
        var engine = Create("){");
        engine.TypeChar(')');
        _now = _now.AddMilliseconds(800);
        engine.TypeChar('[');

        var last = engine.Keystrokes[^1];
        Assert.Equal('{', last.Expected);
        Assert.Equal('[', last.Typed);
        Assert.False(last.IsCorrect);
        Assert.Equal(800, last.SincePrevious.TotalMilliseconds, precision: 3);
    }

    [Fact]
    public void Stop_ends_the_exercise_early()
    {
        var engine = Create("abcdef");
        bool finished = false;
        engine.Finished += (_, _) => finished = true;
        engine.TypeText("ab");

        engine.Stop(); // e.g. time limit reached

        Assert.True(engine.IsFinished);
        Assert.True(finished);
        Assert.Equal(100, engine.Accuracy); // untyped characters are not errors
    }

    [Fact]
    public void Typing_after_finish_is_ignored()
    {
        var engine = Create("a");
        engine.TypeChar('a');
        Assert.False(engine.TypeChar('b'));
        Assert.Single(engine.Keystrokes);
    }

    [Theory]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a   \nb\t", "a\nb")]
    [InlineData("x;\n\n\n", "x;")]
    [InlineData("    indented", "    indented")]
    [InlineData("a b", "a b")]
    public void Target_text_is_normalized(string input, string expected)
    {
        Assert.Equal(expected, TypingEngine.NormalizeTarget(input));
    }

    [Fact]
    public void Empty_target_throws()
    {
        Assert.Throws<ArgumentException>(() => Create("   \n  "));
    }
}
