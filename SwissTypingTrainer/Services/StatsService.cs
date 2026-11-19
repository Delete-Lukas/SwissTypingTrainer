using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Collects detailed statistics from the key presses of every exercise
/// (errors and speed per character, slow combinations, mix-ups) and
/// answers questions like "which symbols are my weak spots?".
/// </summary>
public sealed class StatsService
{
    /// <summary>Pauses longer than this are thinking time, not typing speed.</summary>
    private static readonly TimeSpan MaxFlowGap = TimeSpan.FromSeconds(5);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly string _file;

    /// <param name="folder">Default: %AppData%\SwissTypingTrainer. Tests use a temp folder.</param>
    public StatsService(string? folder = null)
    {
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SwissTypingTrainer");
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "stats.json");
        Data = Load();
    }

    public TypingStats Data { get; }

    /// <summary>Number of first tries recorded so far.</summary>
    public int TotalAttempts => Data.Chars.Values.Sum(s => s.Attempts);

    // ------------------------------------------------------------------
    // Recording
    // ------------------------------------------------------------------

    /// <summary>Adds the key presses of a finished exercise and saves.</summary>
    public void Record(string target, IReadOnlyList<KeystrokeRecord> keystrokes)
    {
        var seenPositions = new HashSet<int>();
        KeystrokeRecord? previous = null;

        foreach (var k in keystrokes)
        {
            bool firstTry = seenPositions.Add(k.Index);

            if (!k.IsCorrect)
                Increment(Data.MixUps, $"{k.Expected}{k.Typed}");

            if (firstTry)
            {
                var charStat = Get(Data.Chars, k.Expected.ToString());
                charStat.Attempts++;
                if (!k.IsCorrect) charStat.Errors++;

                if (k.Index > 0)
                {
                    var pairStat = Get(Data.Pairs, $"{target[k.Index - 1]}{k.Expected}");
                    pairStat.Attempts++;
                    if (!k.IsCorrect) pairStat.Errors++;

                    // Speed only counts when both characters were typed right, one after the other,
                    // without a long pause in between.
                    bool inFlow = previous is { IsCorrect: true } p && p.Index == k.Index - 1
                                  && k.SincePrevious > TimeSpan.Zero && k.SincePrevious <= MaxFlowGap;
                    if (k.IsCorrect && inFlow)
                    {
                        double ms = k.SincePrevious.TotalMilliseconds;
                        charStat.TotalMs += ms;
                        charStat.TimedCount++;
                        pairStat.TotalMs += ms;
                        pairStat.TimedCount++;
                    }
                }
            }
            previous = k;
        }
        Save();
    }

    // ------------------------------------------------------------------
    // Questions for the statistics screen
    // ------------------------------------------------------------------

    /// <summary>Accuracy and speed per category (letters, Shift symbols, AltGr symbols, ...).</summary>
    public IReadOnlyList<CategoryStat> GetCategoryStats(KeyboardLayoutService layout)
    {
        var totals = new Dictionary<CharCategory, KeyStat>();
        foreach (var (key, stat) in Data.Chars)
        {
            if (!layout.TryGetKeyInfo(key[0], out var info)) continue;
            Get(totals, info.Category).Add(stat);
        }
        return totals.OrderBy(t => t.Key).Select(t => new CategoryStat(t.Key, t.Value)).ToList();
    }

    /// <summary>Slowest characters or pairs (by average time), with enough data to be meaningful.</summary>
    public IReadOnlyList<KeyValuePair<string, KeyStat>> GetSlowest(Dictionary<string, KeyStat> source, int count, int minTimed = 5) =>
        source.Where(s => s.Value.TimedCount >= minTimed && !s.Key.Any(char.IsWhiteSpace))
              .OrderByDescending(s => s.Value.AverageMs)
              .Take(count)
              .ToList();

    /// <summary>Most common mix-ups: (expected, typed, how often).</summary>
    public IReadOnlyList<(char Expected, char Typed, int Count)> GetTopMixUps(int count) =>
        Data.MixUps.Where(m => m.Key.Length == 2)
                   .OrderByDescending(m => m.Value)
                   .Take(count)
                   .Select(m => (m.Key[0], m.Key[1], m.Value))
                   .ToList();

    /// <summary>
    /// Errors per physical key for one level (normal / Shift / AltGr), for the heatmap.
    /// Key = key id ("AE"), value = combined counters of all characters on that key and level.
    /// </summary>
    public Dictionary<string, KeyStat> GetHeatmap(KeyboardLayoutService layout, KeyLevel level)
    {
        var result = new Dictionary<string, KeyStat>();
        foreach (var (key, stat) in Data.Chars)
        {
            if (!layout.TryGetKeyInfo(key[0], out var info)) continue;
            var stroke = info.FirstStroke;
            if (stroke.Level == level)
                Get(result, stroke.Key.Id).Add(stat);
        }
        return result;
    }

    /// <summary>Your weakest symbols (most errors, slowest), worst first.</summary>
    public string GetWeakSymbols(int count, int minAttempts = 5)
    {
        var symbols = Data.Chars
            .Where(c => c.Key.Length == 1 && ExerciseGenerator.IsSymbol(c.Key[0]) && c.Value.Attempts >= minAttempts)
            .ToList();
        double average = AverageMs(symbols.Select(s => s.Value));

        return new string(symbols
            .Select(s => (Char: s.Key[0], Score: WeaknessScore(s.Value, average)))
            .Where(s => s.Score > 0)
            .OrderByDescending(s => s.Score)
            .Take(count)
            .Select(s => s.Char)
            .ToArray());
    }

    /// <summary>Your weakest letters (most errors, slowest), worst first. Needs a bit more data than symbols.</summary>
    public string GetWeakLetters(int count, int minAttempts = 10)
    {
        var letters = Data.Chars
            .Where(c => c.Key.Length == 1 && char.IsLetter(c.Key[0]) && c.Value.Attempts >= minAttempts)
            .ToList();
        double average = AverageMs(letters.Select(l => l.Value));

        return new string(letters
            .Select(l => (Char: l.Key[0], Score: WeaknessScore(l.Value, average)))
            .Where(l => l.Score > 0.05) // ignore tiny differences
            .OrderByDescending(l => l.Score)
            .Take(count)
            .Select(l => l.Char)
            .ToArray());
    }

    /// <summary>Everything the weak-spots mode can train: symbols, symbol combinations and letters.</summary>
    public WeakSpots GetWeakSpots() => new(GetWeakSymbols(6), GetWeakPairs(4), GetWeakLetters(5));

    /// <summary>Your weakest combinations that contain a symbol (e.g. "){"), worst first.</summary>
    public IReadOnlyList<string> GetWeakPairs(int count, int minAttempts = 3)
    {
        var pairs = Data.Pairs
            .Where(p => p.Key.Length == 2 && !p.Key.Any(char.IsWhiteSpace)
                        && p.Key.Any(ExerciseGenerator.IsSymbol) && p.Value.Attempts >= minAttempts)
            .ToList();
        double average = AverageMs(pairs.Select(p => p.Value));

        return pairs
            .Select(p => (Pair: p.Key, Score: WeaknessScore(p.Value, average)))
            .Where(p => p.Score > 0)
            .OrderByDescending(p => p.Score)
            .Take(count)
            .Select(p => p.Pair)
            .ToList();
    }

    /// <summary>
    /// Higher = weaker. Errors count most; being slower than your own average adds a bit.
    /// Example: 10 % errors and 50 % slower than average = 0.2 + 0.25 = 0.45.
    /// </summary>
    private static double WeaknessScore(KeyStat stat, double averageMs)
    {
        double slowness = averageMs > 0 && stat.TimedCount > 0 ? Math.Max(0, stat.AverageMs / averageMs - 1) : 0;
        return stat.ErrorRate * 2 + slowness * 0.5;
    }

    private static double AverageMs(IEnumerable<KeyStat> stats)
    {
        var list = stats.ToList();
        int timed = list.Sum(s => s.TimedCount);
        return timed == 0 ? 0 : list.Sum(s => s.TotalMs) / timed;
    }

    // ------------------------------------------------------------------
    // Helpers and file handling
    // ------------------------------------------------------------------

    private static KeyStat Get<TKey>(Dictionary<TKey, KeyStat> dict, TKey key) where TKey : notnull
    {
        if (!dict.TryGetValue(key, out var stat))
            dict[key] = stat = new KeyStat();
        return stat;
    }

    private static void Increment(Dictionary<string, int> dict, string key) =>
        dict[key] = dict.GetValueOrDefault(key) + 1;

    private TypingStats Load()
    {
        if (!File.Exists(_file)) return new TypingStats();
        try
        {
            return JsonSerializer.Deserialize<TypingStats>(File.ReadAllText(_file)) ?? new TypingStats();
        }
        catch (JsonException)
        {
            File.Copy(_file, _file + ".broken", overwrite: true);
            return new TypingStats();
        }
    }

    private void Save()
    {
        string temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Data, JsonOptions));
        File.Move(temp, _file, overwrite: true);
    }
}
