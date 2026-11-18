using System.Windows.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer.Tests;

/// <summary>Code mode, daily goal/streak, settings, symbol sprint and timed test.</summary>
public class Phase6Tests
{
    private readonly KeyboardLayoutService _layout = new();

    private MainViewModel CreateMain(out ProgressService progress, out SettingsService settings)
    {
        progress = TestHelpers.CreateTempProgress();
        settings = new SettingsService(TestHelpers.CreateTempFolder());
        var snippets = new SnippetService();
        return new MainViewModel(_layout, new LessonService(snippets: snippets), snippets,
                                 progress, TestHelpers.CreateTempStats(), settings);
    }

    // ----- Code mode -----

    [Fact]
    public void Clean_replaces_typographic_characters_and_removes_untypeable_ones()
    {
        var result = CodeTextService.Clean("var s = “Grüße”; // ok… 🙂", _layout);

        Assert.Equal("var s = \"Grüsse\"; // ok... ", result.Text.Replace("\uD83D", "").Replace("\uDE42", ""));
        Assert.Equal(4, result.Replaced); // “ ” ß …
        Assert.NotEmpty(result.Removed);  // the emoji
        Assert.All(result.Text, c => Assert.True(_layout.TryGetKeyInfo(c, out _)));
    }

    [Fact]
    public void Split_cuts_code_into_chunks_and_removes_common_indentation()
    {
        string code = "        int a = 1;\n        int b = 2;\n\n        if (a > b)\n        {\n            a++;\n        }";

        var chunks = CodeTextService.Split(code, linesPerChunk: 3, dedent: true);

        Assert.Equal("int a = 1;\nint b = 2;", chunks[0]);           // empty line at the end dropped
        Assert.Equal("if (a > b)\n{\n    a++;", chunks[1]);           // inner indentation kept
        Assert.Equal("}", chunks[2]);
    }

    [Fact]
    public void Code_mode_starts_training_with_the_pasted_code()
    {
        var main = CreateMain(out _, out _);
        main.CodeMode.Code = "int x = 1;\r\nint y = 2;";
        main.CodeMode.StartCommand.Execute(null);

        var training = Assert.IsType<TrainingViewModel>(main.CurrentViewModel);
        Assert.Equal("int x = 1;\nint y = 2;", training.Engine.Target);
    }

    // ----- Daily goal and streak -----

    private static SessionResult Practice(DateTime date, double minutes) =>
        new() { Date = date, DurationSeconds = minutes * 60, Title = "x" };

    [Fact]
    public void Streak_counts_days_in_a_row_with_the_goal_reached()
    {
        var progress = TestHelpers.CreateTempProgress();
        var today = new DateTime(2026, 11, 18, 20, 0, 0);
        progress.AddResult(Practice(today.AddDays(-3), 20)); // gap at -2 breaks it
        progress.AddResult(Practice(today.AddDays(-1), 10));
        progress.AddResult(Practice(today.AddDays(-1), 6));  // 16 min yesterday
        progress.AddResult(Practice(today, 15));

        Assert.Equal(2, progress.GetStreak(15, today));
        Assert.Equal(15, progress.GetMinutesOn(today), precision: 6);
    }

    [Fact]
    public void Streak_is_not_broken_while_today_is_still_in_progress()
    {
        var progress = TestHelpers.CreateTempProgress();
        var today = new DateTime(2026, 11, 18, 8, 0, 0);
        progress.AddResult(Practice(today.AddDays(-1), 15));
        progress.AddResult(Practice(today, 3)); // not done yet today

        Assert.Equal(1, progress.GetStreak(15, today));
    }

    // ----- Settings -----

    [Fact]
    public void Options_changed_in_training_are_saved()
    {
        var main = CreateMain(out _, out var settings);
        main.ShowSnippetsCommand.Execute(null);
        var training = (TrainingViewModel)main.CurrentViewModel;

        training.ShowWhitespace = true;
        training.BlockOnError = true;

        var reloaded = new SettingsService(settings.DataFolder).Settings;
        Assert.True(reloaded.ShowWhitespace);
        Assert.True(reloaded.BlockOnError);
    }

    [Fact]
    public void Training_starts_with_the_saved_options()
    {
        var main = CreateMain(out _, out var settings);
        settings.Settings.AutoIndent = false;
        settings.Settings.TextFontSize = 30;

        main.ShowSnippetsCommand.Execute(null);
        var training = (TrainingViewModel)main.CurrentViewModel;

        Assert.False(training.AutoIndent);
        Assert.False(training.Engine.Options.AutoIndent);
        Assert.Equal(30, training.TextFontSize);
    }

    // ----- Symbol sprint and timed test -----

    [Fact]
    public void Symbol_sprint_is_one_minute_of_symbols()
    {
        var main = CreateMain(out _, out _);
        main.StartSymbolSprint();
        var training = (TrainingViewModel)main.CurrentViewModel;

        Assert.Equal("Symbol-Sprint", training.Title);
        Assert.True(ExerciseGenerator.SymbolShare(training.Engine.Target) >= 0.45);
        Assert.True(training.Engine.Target.Length > 400); // more than anyone types in a minute
        Assert.All(training.Engine.Target, c => Assert.True(_layout.TryGetKeyInfo(c, out _)));
        Assert.Equal("Verbleibend", training.TimeLabel);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Timed_test_has_enough_text_for_the_time(int minutes)
    {
        var main = CreateMain(out _, out _);
        main.StartTimedTest(minutes);
        var training = (TrainingViewModel)main.CurrentViewModel;

        Assert.True(training.Engine.Target.Length >= minutes * 400);
        Assert.Equal($"{minutes}:00", training.TimeText);
    }

    [Fact]
    public void Finished_exercise_updates_the_daily_goal()
    {
        var main = CreateMain(out _, out _);
        main.CodeMode.Code = "a";
        main.CodeMode.StartCommand.Execute(null);
        var training = (TrainingViewModel)main.CurrentViewModel;
        string before = main.DailyGoalText;

        training.OnTextInput("a");

        Assert.True(training.IsFinished);
        Assert.StartsWith("Heute:", main.DailyGoalText);
        Assert.Equal("Serie: 0 Tage", main.StreakText);
        Assert.Equal(before, main.DailyGoalText); // well under a minute, still 0 min
    }

    [Fact]
    public void Tokens_drill_fills_placeholders()
    {
        var generator = new ExerciseGenerator(new Random(2));
        var settings = new DrillSettings { Style = "tokens", Tokens = new() { "¤ == ¤" }, Lines = 1, LineLength = 20, ReviewShare = 0 };

        string text = generator.CreateDrill(settings, "", "()");

        Assert.DoesNotContain('¤', text);
        Assert.Contains("==", text);
    }

    [Fact]
    public void Enter_after_a_finished_timed_exercise_does_not_crash()
    {
        var main = CreateMain(out _, out _);
        main.StartSymbolSprint();
        var training = (TrainingViewModel)main.CurrentViewModel;
        training.OnTextInput(training.Engine.Target[..3]);
        training.Engine.Stop(); // time up

        Assert.True(training.IsFinished);
        Assert.True(training.OnKeyDown(Key.Enter, ModifierKeys.None, false));
    }
}
