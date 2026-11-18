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
    private readonly SnippetService _snippets;

    /// <param name="folder">Where the lesson files are. Default: Data\Lessons next to the .exe.</param>
    /// <param name="snippets">Source for "snippets" drills (default: Data\Snippets).</param>
    public LessonService(string? folder = null, SnippetService? snippets = null)
    {
        _snippets = snippets ?? new SnippetService();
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

        if (lesson.Drills is { Style: "snippets" } snippetDrills)
        {
            exercises.AddRange(CreateSnippetDrills(snippetDrills, new ExerciseGenerator(random)));
        }
        else if (lesson.Drills is { } drills)
        {
            var generator = new ExerciseGenerator(random);
            string review = drills.Style switch
            {
                "symbols" or "tokens" => GetReviewCharacters(lesson, symbolsOnly: true),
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
                    TimeLimit = ToTimeSpan(drills.TimeLimitSeconds),
                });
            }
        }
        return exercises;
    }

    /// <summary>Timed drills made of random code snippets (speed training).</summary>
    private IEnumerable<Exercise> CreateSnippetDrills(DrillSettings drills, ExerciseGenerator generator)
    {
        var snippets = GetSnippetTexts(drills.Source);
        // Timed: more text than anyone can type in time (about 8 characters per second).
        int minLength = drills.TimeLimitSeconds is { } s ? s * 8 : drills.Lines * drills.LineLength;
        for (int i = 0; i < drills.Count; i++)
        {
            yield return new Exercise
            {
                Title = $"Sprint {i + 1}",
                Text = generator.CreateSnippetText(snippets, minLength),
                TimeLimit = ToTimeSpan(drills.TimeLimitSeconds),
            };
        }
    }

    /// <summary>All snippet texts of one snippet file (id), or of all files when id is empty.</summary>
    public IReadOnlyList<string> GetSnippetTexts(string? source = null) =>
        _snippets.LoadAll()
            .Where(c => string.IsNullOrEmpty(source) || c.Id == source)
            .SelectMany(c => c.Snippets.Select(s => s.Text))
            .ToList();

    /// <summary>All operator patterns from the lessons ("¤ == ¤", "¤?.¤", ...), for the symbol sprint.</summary>
    public IReadOnlyList<string> GetAllTokens() =>
        _lessons.Where(l => l.Drills is not null).SelectMany(l => l.Drills!.Tokens).Distinct().ToList();

    /// <summary>All symbols taught in the course (for sprints and weak-spot drills).</summary>
    public string GetAllSymbols() =>
        new(_lessons.SelectMany(l => l.NewCharacters).Where(ExerciseGenerator.IsSymbol).Distinct().ToArray());

    private static TimeSpan? ToTimeSpan(int? seconds) => seconds is { } s ? TimeSpan.FromSeconds(s) : null;
}
