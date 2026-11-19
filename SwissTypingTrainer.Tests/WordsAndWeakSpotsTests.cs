using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer.Tests;

/// <summary>Words mode, texts mode, real words in lessons and the weak-spots fix.</summary>
public class WordsAndWeakSpotsTests
{
    private readonly KeyboardLayoutService _layout = new();
    private readonly WordService _words = new();
    /// <summary>Generated word drills are called "Wörter 1", "Wörter 2", ... (hand-written ones have other names).</summary>
    private static bool IsWordDrill(string title) => System.Text.RegularExpressions.Regex.IsMatch(title, @"^Wörter \d+$");

    private DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Every_word_and_text_can_be_typed()
    {
        Assert.NotEmpty(_words.Words);
        foreach (string word in _words.Words)
            Assert.All(word, c => Assert.True(_layout.TryGetKeyInfo(c, out _), $"'{c}' in \"{word}\""));

        var texts = new TextService().Texts;
        Assert.NotEmpty(texts);
        foreach (var text in texts)
            Assert.All(text.Text, c => Assert.True(_layout.TryGetKeyInfo(c, out _), $"'{c}' in \"{text.Title}\""));
    }

    [Fact]
    public void Words_only_use_the_given_letters()
    {
        var found = _words.FindWords("asdfjklö");

        Assert.Contains("das", found);
        Assert.Contains("öl", found);      // "Öl" in lowercase, capitals are not learned yet
        Assert.DoesNotContain("glas", found); // g comes in lesson 2
        Assert.All(found, w => Assert.All(w, c => Assert.Contains(c, "asdfjklö")));
    }

    [Fact]
    public void Capitals_are_kept_once_they_are_learned()
    {
        string lower = "abcdefghijklmnopqrstuvwxyzäöü";
        var found = _words.FindWords(lower + "ABCDEFGHIJKLMNOPQRSTUVWXYZ");
        Assert.Contains("Glas", found);
        Assert.Contains("ärger", found); // Ä needs the dead key (lesson 24): still lowercase
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Letter_lessons_use_real_words(int number)
    {
        var lessons = new LessonService(words: _words);
        var lesson = lessons.GetLesson(number)!;
        var drills = lessons.CreateExercises(lesson, new Random(3)).Where(e => IsWordDrill(e.Title)).ToList();

        Assert.NotEmpty(drills);
        var known = new HashSet<string>(_words.FindWords(lesson.NewCharacters + lessons.GetReviewCharacters(lesson, false)));
        foreach (var drill in drills)
            foreach (string word in drill.Text.Split(' ', '\n'))
                Assert.Contains(word, known);
    }

    [Fact]
    public void Lesson_5_words_contain_capitals()
    {
        var lessons = new LessonService(words: _words);
        string text = string.Join(" ", lessons.CreateExercises(lessons.GetLesson(5)!, new Random(1))
            .Where(e => IsWordDrill(e.Title)).Select(e => e.Text));
        Assert.True(text.Count(char.IsUpper) >= 5);
    }

    [Fact]
    public void Weak_letters_are_found_when_only_letters_were_typed()
    {
        // Like after lessons 1-2: no symbols at all, "k" is often wrong.
        var stats = TestHelpers.CreateTempStats();
        for (int i = 0; i < 20; i++)
        {
            var engine = new TypingEngine("das kalk fass lag", null, () => _now);
            foreach (char c in engine.Target)
            {
                if (c == 'k' && i % 2 == 0) engine.TypeChar('l'); // wrong
                _now = _now.AddMilliseconds(250);
                if (!engine.IsFinished && engine.ExpectedChar == c) engine.TypeChar(c);
            }
            stats.Record(engine.Target, engine.Keystrokes);
        }

        var weak = stats.GetWeakSpots();
        Assert.False(weak.HasCode);
        Assert.StartsWith("k", weak.Letters);

        var (canStart, text) = StatisticsViewModel.DescribeWeakSpots(stats);
        Assert.True(canStart);
        Assert.Contains("Buchstaben: k", text);
    }

    [Fact]
    public void Weak_spots_mode_explains_when_there_is_too_little_data()
    {
        var (canStart, text) = StatisticsViewModel.DescribeWeakSpots(TestHelpers.CreateTempStats());
        Assert.False(canStart);
        Assert.StartsWith("Verfügbar ab 150", text);
    }

    [Fact]
    public void Words_mode_and_texts_mode_start()
    {
        var progress = TestHelpers.CreateTempProgress();
        progress.RecordLesson(1, 98, 15, passed: true);
        progress.RecordLesson(2, 97, 16, passed: true);
        var snippets = new SnippetService();
        var main = new MainViewModel(_layout, new LessonService(snippets: snippets, words: _words), snippets,
                                     progress, TestHelpers.CreateTempStats(), new SettingsService(TestHelpers.CreateTempFolder()));

        main.StartWords();
        var words = (TrainingViewModel)main.CurrentViewModel;
        Assert.Equal("Wörter", words.Title);
        Assert.All(words.Engine.Target.Replace("\n", " ").Split(' '),
                   w => Assert.All(w, c => Assert.Contains(c, "asdfjklöghä")));

        main.StartTexts();
        var texts = (TrainingViewModel)main.CurrentViewModel;
        Assert.Equal(System.Windows.TextWrapping.Wrap, texts.TextWrapping);
        Assert.True(texts.Engine.Target.Length > 200);
    }

    [Fact]
    public void Weak_spots_training_with_letters_builds_word_exercises()
    {
        var stats = TestHelpers.CreateTempStats();
        for (int i = 0; i < 20; i++)
        {
            var engine = new TypingEngine("das kalk fass lag", null, () => _now);
            foreach (char c in engine.Target)
            {
                if (c == 'k' && i % 2 == 0) engine.TypeChar('l');
                _now = _now.AddMilliseconds(250);
                if (!engine.IsFinished && engine.ExpectedChar == c) engine.TypeChar(c);
            }
            stats.Record(engine.Target, engine.Keystrokes);
        }
        var snippets = new SnippetService();
        var main = new MainViewModel(_layout, new LessonService(snippets: snippets, words: _words), snippets,
                                     TestHelpers.CreateTempProgress(), stats, new SettingsService(TestHelpers.CreateTempFolder()));

        main.StartWeakSpots();

        var training = Assert.IsType<TrainingViewModel>(main.CurrentViewModel);
        Assert.Equal("Schwachstellen-Training", training.Title);
        Assert.Contains('k', training.Engine.Target);
    }
}
