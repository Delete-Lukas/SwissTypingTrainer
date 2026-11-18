using System.Windows.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer.Tests;

/// <summary>Tests the keyboard handling of the training screen (without opening a window).</summary>
public class TrainingViewModelTests
{
    private readonly ProgressService _progress = TestHelpers.CreateTempProgress();
    private readonly StatsService _stats = TestHelpers.CreateTempStats();
    private readonly SettingsService _settings = new(TestHelpers.CreateTempFolder());

    private TrainingViewModel Create(params string[] texts) =>
        new(new KeyboardLayoutService(), _progress, _stats, _settings, new TrainingPlan
        {
            Title = "Test",
            Exercises = texts.Select((t, i) => new Exercise { Title = $"Test {i}", Text = t }).ToList(),
        });

    private TrainingViewModel CreateLesson(int number, params string[] texts) =>
        new(new KeyboardLayoutService(), _progress, _stats, _settings, new TrainingPlan
        {
            Title = "Lektion",
            Exercises = texts.Select(t => new Exercise { Title = "", Text = t }).ToList(),
            Lesson = new Lesson { Number = number, Title = "Test" },
            HasNextLesson = true,
        });

    [Fact]
    public void Lesson_is_passed_after_all_exercises_with_enough_accuracy()
    {
        var vm = CreateLesson(1, "ab", "cd");
        vm.OnTextInput("ab");
        Assert.True(vm.IsFinished);
        Assert.False(vm.IsLessonFinished);

        vm.OnKeyDown(Key.Enter, ModifierKeys.None, false); // next exercise
        vm.OnTextInput("cd");

        Assert.True(vm.IsLessonFinished);
        Assert.True(vm.LessonPassed);
        Assert.True(vm.CanGoToNextLesson);
        Assert.True(_progress.IsPassed(1));
        Assert.Equal(2, _progress.Data.History.Count);
    }

    [Fact]
    public void Lesson_with_too_many_errors_is_not_passed()
    {
        var vm = CreateLesson(2, "abcdefghij");
        vm.OnTextInput("xbcdefghij"); // 90 %

        Assert.True(vm.IsLessonFinished);
        Assert.False(vm.LessonPassed);
        Assert.False(_progress.IsPassed(2));
        Assert.Equal(1, _progress.GetLessonProgress(2)!.Attempts);
    }

    [Fact]
    public void Lesson_result_keys_go_to_next_lesson_or_back()
    {
        var vm = CreateLesson(1, "a");
        bool next = false, back = false;
        vm.NextLessonRequested += (_, _) => next = true;
        vm.BackRequested += (_, _) => back = true;
        vm.OnTextInput("a");

        vm.OnKeyDown(Key.Enter, ModifierKeys.None, false);
        vm.OnKeyDown(Key.Escape, ModifierKeys.None, false);

        Assert.True(next);
        Assert.True(back);
    }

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
