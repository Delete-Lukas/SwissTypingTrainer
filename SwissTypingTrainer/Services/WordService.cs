using System.IO;
using System.Text.Json;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Loads the word lists (Data/Words/*.json) and finds the words you can
/// already type with the letters you have learned.
/// </summary>
public sealed class WordService
{
    private sealed class WordFile
    {
        public string Id { get; set; } = "";
        public List<string> Words { get; set; } = new();
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <param name="folder">Default: Data\Words next to the .exe.</param>
    public WordService(string? folder = null)
    {
        folder ??= Path.Combine(AppContext.BaseDirectory, "Data", "Words");
        Words = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.json")
                .SelectMany(f => JsonSerializer.Deserialize<WordFile>(File.ReadAllText(f), JsonOptions)?.Words ?? new())
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .Distinct()
                .ToList()
            : new List<string>();
    }

    /// <summary>All words of all lists.</summary>
    public IReadOnlyList<string> Words { get; }

    /// <summary>
    /// Words that can be typed with these characters only. Capital letters you
    /// haven't learned yet are written in lowercase ("Glas" -> "glas" before lesson 5).
    /// </summary>
    public List<string> FindWords(string allowedCharacters)
    {
        var allowed = new HashSet<char>(allowedCharacters);
        var result = new List<string>();
        foreach (string word in Words)
        {
            string adapted = Adapt(word, allowed);
            if (adapted.All(allowed.Contains))
                result.Add(adapted);
        }
        return result.Distinct().ToList();
    }

    private static string Adapt(string word, HashSet<char> allowed) =>
        new(word.Select(c => char.IsUpper(c) && !allowed.Contains(c) ? char.ToLowerInvariant(c) : c).ToArray());
}

/// <summary>Loads the practice texts (Data/Texts/*.json).</summary>
public sealed class TextService
{
    public sealed record PracticeText(string Title, string Text);

    private sealed class TextFile
    {
        public List<TextEntry> Texts { get; set; } = new();
    }

    private sealed class TextEntry
    {
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <param name="folder">Default: Data\Texts next to the .exe.</param>
    public TextService(string? folder = null)
    {
        folder ??= Path.Combine(AppContext.BaseDirectory, "Data", "Texts");
        Texts = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.json")
                .SelectMany(f => JsonSerializer.Deserialize<TextFile>(File.ReadAllText(f), JsonOptions)?.Texts ?? new())
                .Where(t => !string.IsNullOrWhiteSpace(t.Text))
                .Select(t => new PracticeText(t.Title, t.Text))
                .ToList()
            : new List<PracticeText>();
    }

    public IReadOnlyList<PracticeText> Texts { get; }
}
