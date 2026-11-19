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
    private readonly WordService _words;

    /// <summary>A "words" drill needs at least this many different words, otherwise it uses made-up words.</summary>
    public const int MinWordsForWordDrill = 8;

    /// <param name="folder">Where the lesson files are. Default: Data\Lessons next to the .exe.</param>
    /// <param name="snippets">Source for "snippets" drills (default: Data\Snippets).</param>
    /// <param name="words">Source for "words" drills (default: Data\Words).</param>
    public LessonService(string? folder = null, SnippetService? snippets = null, WordService? words = null)
    {
        _snippets = snippets ?? new SnippetService();
        _words = words ?? new WordService();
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

        if (lesson.Drills is null)
            return exercises;

        var generator = new ExerciseGenerator(random);
        var drills = lesson.Drills;

        if (drills.Style == "snippets")
        {
            exercises.AddRange(CreateSnippetDrills(drills, generator));
            return exercises;
        }

        if (drills.Style == "words")
        {
            // Real words made only of the letters of this and earlier lessons.
            string allowed = lesson.NewCharacters + GetReviewCharacters(lesson, symbolsOnly: false);
            var words = _words.FindWords(allowed);
            if (words.Count >= MinWordsForWordDrill)
            {
                for (int i = 0; i < drills.Count; i++)
                    exercises.Add(new Exercise
                    {
                        Title = $"Wörter {i + 1}",
                        Text = generator.CreateWordDrill(words, lesson.NewCharacters, drills.Lines, drills.LineLength),
                    });
                return exercises;
            }

            // Too few real words with these letters: use made-up words instead.
            drills = new DrillSettings
            {
                Style = lesson.NewCharacters.Any(char.IsUpper) ? "capitals" : "letters",
                Count = drills.Count, Lines = drills.Lines, LineLength = drills.LineLength, ReviewShare = drills.ReviewShare,
            };
        }

        {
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

    /// <summary>
    /// The letters you have learned: those of all passed lessons (at least lesson 1).
    /// isPassed tells whether a lesson number is passed.
    /// </summary>
    public string GetLearnedLetters(Func<int, bool> isPassed)
    {
        var letters = _lessons.Where(l => isPassed(l.Number)).SelectMany(l => l.NewCharacters).Where(char.IsLetter).ToList();
        if (letters.Count == 0 && _lessons.Count > 0)
            letters = _lessons[0].NewCharacters.Where(char.IsLetter).ToList();
        return new string(letters.Distinct().ToArray());
    }

    /// <summary>The letters of the first lesson you haven't passed yet ("" if all are passed).</summary>
    public string GetNextLetters(Func<int, bool> isPassed) =>
        new(_lessons.FirstOrDefault(l => !isPassed(l.Number) && l.NewCharacters.Any(char.IsLetter))?
            .NewCharacters.Where(char.IsLetter).ToArray() ?? Array.Empty<char>());

    public WordService Words => _words;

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
