using System.IO;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

internal static class TestHelpers
{
    /// <summary>A ProgressService that saves into a fresh temp folder (never into your real progress).</summary>
    public static ProgressService CreateTempProgress() => new(CreateTempFolder());

    /// <summary>A StatsService that saves into a fresh temp folder.</summary>
    public static StatsService CreateTempStats() => new(CreateTempFolder());

    public static string CreateTempFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), "SwissTypingTrainerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
