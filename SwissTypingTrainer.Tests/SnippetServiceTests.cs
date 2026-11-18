using System.IO;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class SnippetServiceTests
{
    [Fact]
    public void Loads_the_snippet_files_from_the_data_folder()
    {
        var collections = new SnippetService().LoadAll();

        var basics = Assert.Single(collections, c => c.Id == "csharp-basics");
        Assert.NotEmpty(basics.Snippets);
        Assert.Contains(basics.Snippets, s => s.Text == "int x = 5;");
    }

    [Fact]
    public void Missing_folder_gives_empty_list()
    {
        var service = new SnippetService(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid()));
        Assert.Empty(service.LoadAll());
    }
}
