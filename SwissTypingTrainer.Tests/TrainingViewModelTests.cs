using System.Windows.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer.Tests;

/// <summary>Tests the keyboard handling of the training screen (without opening a window).</summary>
public class TrainingViewModelTests
{
    private static TrainingViewModel Create(params string[] texts) =>
        new(new KeyboardLayoutService(),
            texts.Select((t, i) => new Exercise { Title = $"Test {i}", Text = t }).ToList());

    [Fact]
    public void Text_input_goes_to_the_engine()
    {
        var vm = Create("{}");
        vm.OnTextInput("{");
        Assert.Equal(1, vm.Engine.Position);
    }

    [Fact]
    public void Control_characters_in_text_input_are_ignored()
    {
        var vm = Create("ab");
        bool handled = vm.OnTextInput("\b\r\t");
        Assert.False(handled);
        Assert.Equal(0, vm.Engine.Position);
    }

    [Fact]
    public void Enter_key_types_a_newline()
    {
        var vm = Create("a\nb");
        vm.OnTextInput("a");
        Assert.True(vm.OnKeyDown(Key.Enter, ModifierKeys.None, isDeadKey: false));
        Assert.Equal('b', vm.Engine.ExpectedChar);
    }

    [Fact]
    public void Dead_key_is_not_handled_so_windows_can_combine_it()
    {
        var vm = Create("^");
        bool handled = vm.OnKeyDown(Key.DeadCharProcessed, ModifierKeys.None, isDeadKey: true);

        Assert.False(handled);
        Assert.True(vm.IsDeadKeyPending);

        vm.OnTextInput("^"); // Windows sends "^" after Space
        Assert.False(vm.IsDeadKeyPending);
        Assert.True(vm.IsFinished);
    }

    [Fact]
    public void Ctrl_R_restarts()
    {
        var vm = Create("abc");
        vm.OnTextInput("ab");
        vm.OnKeyDown(Key.R, ModifierKeys.Control, isDeadKey: false);
        Assert.Equal(0, vm.Engine.Position);
    }

    [Fact]
    public void AltGr_R_does_not_restart()
    {
        // AltGr is reported as Ctrl+Alt by Windows.
        var vm = Create("abc");
        vm.OnTextInput("ab");
        bool handled = vm.OnKeyDown(Key.R, ModifierKeys.Control | ModifierKeys.Alt, isDeadKey: false);
        Assert.False(handled);
        Assert.Equal(2, vm.Engine.Position);
    }

    [Fact]
    public void Escape_toggles_pause()
    {
        var vm = Create("abc");
        vm.OnTextInput("a");

        vm.OnKeyDown(Key.Escape, ModifierKeys.None, false);
        Assert.True(vm.IsPaused);

        vm.OnKeyDown(Key.Escape, ModifierKeys.None, false);
        Assert.False(vm.IsPaused);
    }

    [Fact]
    public void Finishing_shows_result_and_enter_goes_to_next_exercise()
    {
        var vm = Create("ab", "cd");
        vm.OnTextInput("ab");

        Assert.True(vm.IsFinished);
        Assert.True(vm.Passed);

        vm.OnKeyDown(Key.Enter, ModifierKeys.None, false);
        Assert.False(vm.IsFinished);
        Assert.Equal("cd", vm.Engine.Target);
    }

    [Fact]
    public void Low_accuracy_does_not_pass()
    {
        var vm = Create("abcd");
        vm.OnTextInput("xbcd"); // 75 %
        Assert.True(vm.IsFinished);
        Assert.False(vm.Passed);
    }

    [Fact]
    public void Keyboard_highlights_the_next_key_and_modifier()
    {
        var vm = Create("a{");
        vm.OnTextInput("a");
        Assert.True(vm.Keyboard.GetKey("AE").IsTarget);
        Assert.True(vm.Keyboard.GetKey("AltGr").IsModifierTarget);
        Assert.False(vm.Keyboard.GetKey("A").IsTarget);
    }

    [Fact]
    public void After_a_dead_key_the_keyboard_shows_space()
    {
        var vm = Create("x ^ y");
        vm.OnTextInput("x ");
        Assert.True(vm.Keyboard.GetKey("Caret").IsTarget);

        vm.OnKeyDown(Key.DeadCharProcessed, ModifierKeys.None, isDeadKey: true);

        Assert.True(vm.Keyboard.GetKey("Space").IsTarget);
        Assert.False(vm.Keyboard.GetKey("Caret").IsTarget);
    }

    [Fact]
    public void Capital_umlaut_shows_shift_letter_after_the_dead_key()
    {
        var vm = Create("Ä");
        Assert.True(vm.Keyboard.GetKey("Diaeresis").IsTarget);

        vm.OnKeyDown(Key.DeadCharProcessed, ModifierKeys.None, isDeadKey: true);

        Assert.True(vm.Keyboard.GetKey("A").IsTarget);
        Assert.True(vm.Keyboard.GetKey("RightShift").IsModifierTarget);
    }

    [Fact]
    public void Nothing_is_highlighted_when_finished()
    {
        var vm = Create("a");
        vm.OnTextInput("a");
        Assert.DoesNotContain(vm.Keyboard.Keys, k => k.IsTarget || k.IsModifierTarget);
    }

    [Fact]
    public void Hint_describes_the_next_character()
    {
        var vm = Create("a{");
        vm.OnTextInput("a");
        Assert.Equal("{ = AltGr (rechter Daumen) + ä (rechter kleiner Finger)", vm.NextHint);
    }
}
