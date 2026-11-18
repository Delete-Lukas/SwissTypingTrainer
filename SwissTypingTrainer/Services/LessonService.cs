using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Loads the lessons from Data/Lessons/*.json and turns a lesson into the
/// list of exercises to type (hand-written ones + generated drills).
/// </summary>
public sealed class LessonService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static readonly IReadOnlyDictionary<string, string> BlockNames = new Dictionary<string, string>
    {
        ["A"] = "A · Grundlagen",
        ["B"] = "B · Code-Symbole",
        ["C"] = "C · Operatoren & Muster",
        ["D"] = "D · Echter Code",
        ["E"] = "E · Extras",
    };

    private readonly List<Lesson> _lessons;

    /// <param name="folder">Where the lesson files are. Default: Data\Lessons next to the .exe.</param>
    public LessonService(string? folder = null)
    {
        folder ??= Path.Combine(AppContext.BaseDirectory, "Data", "Lessons");
        _lessons = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.json")
                .Select(f => JsonSerializer.Deserialize<Lesson>(File.ReadAllText(f), JsonOptions)!)
                .OrderBy(l => l.Number)
                .ToList()
            : new List<Lesson>();
    }

    /// <summary>All lessons, sorted by number.</summary>
    public IReadOnlyList<Lesson> Lessons => _lessons;

    public Lesson? GetLesson(int number) => _lessons.FirstOrDefault(l => l.Number == number);

    /// <summary>The lesson after this one, or null if it is the last.</summary>
    public Lesson? GetNextLesson(Lesson lesson) => _lessons.FirstOrDefault(l => l.Number > lesson.Number);

    /// <summary>The lesson before this one, or null if it is the first.</summary>
    public Lesson? GetPreviousLesson(Lesson lesson) => _lessons.LastOrDefault(l => l.Number < lesson.Number);

    /// <summary>
    /// Characters introduced by earlier lessons, for spaced repetition.
    /// symbolsOnly = only symbols (for the code symbol lessons), otherwise only letters/digits.
    /// </summary>
    public string GetReviewCharacters(Lesson lesson, bool symbolsOnly)
    {
        var chars = _lessons
            .Where(l => l.Number < lesson.Number)
            .SelectMany(l => l.NewCharacters)
            .Where(c => ExerciseGenerator.IsSymbol(c) == symbolsOnly)
            .Distinct();
        return new string(chars.ToArray());
    }

    /// <summary>All exercises of a lesson: hand-written first, then the generated drills.</summary>
    public List<Exercise> CreateExercises(Lesson lesson, Random? random = null)
    {
        var exercises = lesson.Exercises
            .Select(e => new Exercise { Title = e.Title, Text = e.Text })
            .ToList();

        if (lesson.Drills is { } drills)
        {
            var generator = new ExerciseGenerator(random);
            string review = drills.Style switch
            {
                "symbols" => GetReviewCharacters(lesson, symbolsOnly: true),
                // capitals and numbers mix in the lowercase letters you already know
                "capitals" or "numbers" => new string(GetReviewCharacters(lesson, false).Where(char.IsLower).ToArray()),
                _ => GetReviewCharacters(lesson, symbolsOnly: false),
            };

            for (int i = 0; i < drills.Count; i++)
            {
                exercises.Add(new Exercise
                {
                    Title = $"Drill {i + 1}",
                    Text = generator.CreateDrill(drills, lesson.NewCharacters, review),
                });
            }
        }
        return exercises;
    }
}
