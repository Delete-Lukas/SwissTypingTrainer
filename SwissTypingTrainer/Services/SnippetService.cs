using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>Loads the code snippets from the JSON files in Data/Snippets.</summary>
public sealed class SnippetService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,  // "text" in JSON fills the property "Text"
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly string _folder;

    /// <param name="folder">Where the JSON files are. Default: Data\Snippets next to the .exe.</param>
    public SnippetService(string? folder = null)
    {
        _folder = folder ?? Path.Combine(AppContext.BaseDirectory, "Data", "Snippets");
    }

    /// <summary>Reads every *.json file in the folder (sorted by file name).</summary>
    public IReadOnlyList<SnippetCollection> LoadAll()
    {
        if (!Directory.Exists(_folder))
            return Array.Empty<SnippetCollection>();

        var result = new List<SnippetCollection>();
        foreach (string file in Directory.GetFiles(_folder, "*.json").Order())
        {
            var collection = JsonSerializer.Deserialize<SnippetCollection>(File.ReadAllText(file), JsonOptions);
            if (collection is null) continue;

            if (string.IsNullOrWhiteSpace(collection.Id))
                collection.Id = Path.GetFileNameWithoutExtension(file);
            result.Add(collection);
        }
        return result;
    }
}
