using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

/// <summary>
/// Checks the JSON files in Data/ (lessons and snippets). If you add a snippet
/// with a character that cannot be typed on the Swiss keyboard (e.g. ß or a
/// "smart quote"), this test tells you exactly which file and character.
/// </summary>
public class DataFilesTests
{
    private static readonly string DataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

    public static TheoryData<string> JsonFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(DataFolder, "*.json", SearchOption.AllDirectories))
            data.Add(Path.GetRelativePath(DataFolder, file));
        return data;
    }

    [Fact]
    public void Data_folder_contains_json_files()
    {
        Assert.NotEmpty(Directory.GetFiles(DataFolder, "*.json", SearchOption.AllDirectories));
    }

    [Theory]
    [MemberData(nameof(JsonFiles))]
    public void Every_character_in_the_texts_has_key_modifier_and_finger(string relativePath)
    {
        var layout = new KeyboardLayoutService();
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(DataFolder, relativePath)));

        foreach (string text in FindTexts(doc.RootElement))
        {
            foreach (char c in TypingEngine.NormalizeTarget(text))
            {
                Assert.True(layout.TryGetKeyInfo(c, out KeyInfo info),
                    $"{relativePath}: character '{c}' (U+{(int)c:X4}) in \"{text}\" cannot be typed.");

                foreach (var stroke in info.Strokes)
                {
                    Assert.NotEqual(Finger.None, stroke.Finger);
                    // A modifier must always come with a finger for it.
                    Assert.Equal(stroke.Modifier == ModifierKey.None, stroke.ModifierFinger == Finger.None);
                }
            }
        }
    }

    /// <summary>Collects every string property named "text" anywhere in the JSON.</summary>
    private static IEnumerable<string> FindTexts(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Name == "text" && property.Value.ValueKind == JsonValueKind.String)
                        yield return property.Value.GetString()!;
                    else
                        foreach (var text in FindTexts(property.Value))
                            yield return text;
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                    foreach (var text in FindTexts(item))
                        yield return text;
                break;
        }
    }
}
