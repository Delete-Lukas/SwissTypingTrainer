using System.Text.Json.Serialization;

namespace SwissTypingTrainer.Models;

/// <summary>
/// Detailed statistics collected from every key press. Saved to
/// %AppData%\SwissTypingTrainer\stats.json. (JSON keys must be strings,
/// so characters and pairs are stored as strings.)
/// </summary>
public sealed class TypingStats
{
    /// <summary>Per character, e.g. "{".</summary>
    public Dictionary<string, KeyStat> Chars { get; set; } = new();

    /// <summary>Per pair "previous + current", e.g. "){" = "{ typed after )".</summary>
    public Dictionary<string, KeyStat> Pairs { get; set; } = new();

    /// <summary>Mix-ups "expected + typed", e.g. "{[" = typed [ instead of {.</summary>
    public Dictionary<string, int> MixUps { get; set; } = new();
}

/// <summary>Counters for one character or pair.</summary>
public sealed class KeyStat
{
    /// <summary>First tries at this character.</summary>
    public int Attempts { get; set; }

    /// <summary>First tries that were wrong.</summary>
    public int Errors { get; set; }

    /// <summary>Sum of the times (ms) of correct key presses typed in a flow.</summary>
    public double TotalMs { get; set; }

    /// <summary>How many times went into TotalMs.</summary>
    public int TimedCount { get; set; }

    // Calculated values (not saved)
    [JsonIgnore] public double ErrorRate => Attempts == 0 ? 0 : (double)Errors / Attempts;
    [JsonIgnore] public double Accuracy => 100 * (1 - ErrorRate);
    [JsonIgnore] public double AverageMs => TimedCount == 0 ? 0 : TotalMs / TimedCount;

    public void Add(KeyStat other)
    {
        Attempts += other.Attempts;
        Errors += other.Errors;
        TotalMs += other.TotalMs;
        TimedCount += other.TimedCount;
    }
}

/// <summary>Your weak spots: symbols, symbol combinations (e.g. "){") and letters.</summary>
public sealed record WeakSpots(string Symbols, IReadOnlyList<string> Pairs, string Letters)
{
    public bool HasCode => Symbols.Length > 0 || Pairs.Count > 0;
    public bool HasLetters => Letters.Length > 0;
    public bool Any => HasCode || HasLetters;

    /// <summary>"{ ^ )  ·  ){  [{  ·  f j" for the screens.</summary>
    public string Describe()
    {
        var parts = new List<string>();
        if (Symbols.Length > 0) parts.Add($"Symbole: {string.Join(" ", Symbols.ToCharArray())}");
        if (Pairs.Count > 0) parts.Add($"Kombinationen: {string.Join("  ", Pairs)}");
        if (Letters.Length > 0) parts.Add($"Buchstaben: {string.Join(" ", Letters.ToCharArray())}");
        return string.Join("   ·   ", parts);
    }
}

/// <summary>Accuracy and speed for one category ("AltGr-Symbole: 82 %").</summary>
public sealed record CategoryStat(CharCategory Category, KeyStat Stat);
