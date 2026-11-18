using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class LessonServiceTests
{
    private readonly LessonService _service = new();
    private readonly KeyboardLayoutService _layout = new();

    public static TheoryData<int> LessonNumbers()
    {
        var data = new TheoryData<int>();
        foreach (var lesson in new LessonService().Lessons) data.Add(lesson.Number);
        return data;
    }

    [Fact]
    public void Lessons_1_to_24_exist_in_order()
    {
        Assert.Equal(Enumerable.Range(1, 24), _service.Lessons.Select(l => l.Number));
    }

    /// <summary>
    /// Minimum symbol share per exercise: 40 % for the symbol and operator blocks (B, C).
    /// Real C# code (block D) naturally has fewer symbols because of keywords and names,
    /// so it must reach 35 %. Swiss text (block E) is about umlauts, not symbols.
    /// </summary>
    private static double MinSymbolShare(Lesson lesson) => lesson.Block switch
    {
        "B" or "C" => 0.40,
        "D" => 0.35,
        _ => 0,
    };

    [Theory]
    [MemberData(nameof(LessonNumbers))]
    public void Lesson_has_title_description_and_exercises(int number)
    {
        var lesson = _service.GetLesson(number)!;
        Assert.False(string.IsNullOrWhiteSpace(lesson.Title));
        Assert.False(string.IsNullOrWhiteSpace(lesson.Description));
        Assert.True(LessonService.BlockNames.ContainsKey(lesson.Block), $"Unknown block '{lesson.Block}'");
        Assert.NotEmpty(_service.CreateExercises(lesson, new Random(1)));
    }

    [Theory]
    [MemberData(nameof(LessonNumbers))]
    public void New_characters_can_be_typed(int number)
    {
        foreach (char c in _service.GetLesson(number)!.NewCharacters)
            Assert.True(_layout.TryGetKeyInfo(c, out _), $"Lesson {number}: '{c}' has no key");
    }

    [Theory]
    [MemberData(nameof(LessonNumbers))]
    public void Generated_drills_can_be_typed(int number)
    {
        var lesson = _service.GetLesson(number)!;
        for (int seed = 0; seed < 20; seed++)
            foreach (var exercise in _service.CreateExercises(lesson, new Random(seed)))
                foreach (char c in exercise.Text)
                    Assert.True(_layout.TryGetKeyInfo(c, out _), $"Lesson {number}: '{c}' has no key");
    }

    [Theory]
    [MemberData(nameof(LessonNumbers))]
    public void From_lesson_7_every_exercise_has_enough_symbols(int number)
    {
        var lesson = _service.GetLesson(number)!;
        double min = MinSymbolShare(lesson);
        if (number < 7 || min == 0) return;

        // Try many random seeds, so the generated drills are checked too.
        for (int seed = 0; seed < 50; seed++)
        {
            foreach (var exercise in _service.CreateExercises(lesson, new Random(seed)))
            {
                double share = ExerciseGenerator.SymbolShare(exercise.Text);
                Assert.True(share >= min,
                    $"Lesson {number}, \"{exercise.Title}\": only {share:P0} symbols:\n{exercise.Text}");
            }
        }
    }

    [Fact]
    public void Lesson_takes_about_15_minutes()
    {
        // A beginner types roughly 40-60 characters per minute, so 15 minutes ≈ 600-900 characters.
        foreach (var lesson in _service.Lessons)
        {
            var exercises = _service.CreateExercises(lesson, new Random(1));
            if (exercises.All(e => e.TimeLimit is not null))
            {
                // Timed lesson: the clock decides. 8-15 rounds of up to 90 seconds.
                double minutes = exercises.Sum(e => e.TimeLimit!.Value.TotalMinutes);
                Assert.InRange(minutes, 8, 15);
                continue;
            }
            int chars = exercises.Sum(e => e.Text.Length);
            Assert.True(chars is >= 350 and <= 1200, $"Lesson {lesson.Number}: {chars} characters");
        }
    }

    [Fact]
    public void Symbol_lessons_review_earlier_symbols()
    {
        var lesson10 = _service.GetLesson(10)!;
        string review = _service.GetReviewCharacters(lesson10, symbolsOnly: true);

        Assert.Contains('(', review);   // from lesson 9
        Assert.Contains(';', review);   // from lesson 8
        Assert.Contains('$', review);   // from lesson 7
        Assert.DoesNotContain('{', review); // that's lesson 10 itself
        Assert.DoesNotContain('a', review);
    }

    [Fact]
    public void Letter_lessons_review_earlier_letters()
    {
        string review = _service.GetReviewCharacters(_service.GetLesson(3)!, symbolsOnly: false);
        Assert.Equal("asdfjklöghä", review);
    }

    [Fact]
    public void Next_and_previous_lesson()
    {
        var lesson5 = _service.GetLesson(5)!;
        Assert.Equal(6, _service.GetNextLesson(lesson5)!.Number);
        Assert.Equal(4, _service.GetPreviousLesson(lesson5)!.Number);
        Assert.Null(_service.GetPreviousLesson(_service.GetLesson(1)!));
    }

    [Fact]
    public void Tilde_is_taught_with_the_dead_keys_in_lesson_12()
    {
        Assert.DoesNotContain('~', _service.GetLesson(11)!.NewCharacters);
        Assert.Contains('~', _service.GetLesson(12)!.NewCharacters);
    }
}
