namespace SwissTypingTrainer.Models;

// These classes mirror the JSON files in Data/Snippets/. System.Text.Json
// fills them in automatically (property names match the JSON keys).

/// <summary>One file in Data/Snippets, e.g. "csharp-basics.json".</summary>
public sealed class SnippetCollection
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public List<Snippet> Snippets { get; set; } = new();
}

/// <summary>One piece of code to type.</summary>
public sealed class Snippet
{
    public string Text { get; set; } = "";
    public List<string> Tags { get; set; } = new();
}
