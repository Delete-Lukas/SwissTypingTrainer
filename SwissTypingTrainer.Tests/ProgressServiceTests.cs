using System.IO;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class ProgressServiceTests
{
    [Fact]
    public void Progress_is_saved_and_loaded_again()
    {
        string folder = TestHelpers.CreateTempFolder();
        var first = new ProgressService(folder);
        first.RecordLesson(1, accuracy: 97.5, wpm: 21, passed: true);
        first.AddResult(new SessionResult { Title = "Paare", Accuracy = 97.5, Wpm = 21 });

        var second = new ProgressService(folder); // like restarting the app

        Assert.True(second.IsPassed(1));
        Assert.Equal(97.5, second.GetLessonProgress(1)!.BestAccuracy);
        Assert.Single(second.Data.History);
        Assert.Equal("Paare", second.Data.History[0].Title);
    }

    [Fact]
    public void Best_values_are_kept_and_passed_stays_passed()
    {
        var progress = TestHelpers.CreateTempProgress();
        progress.RecordLesson(3, 96, 30, passed: true);
        progress.RecordLesson(3, 80, 35, passed: false);

        var p = progress.GetLessonProgress(3)!;
        Assert.True(p.Passed);
        Assert.Equal(96, p.BestAccuracy);
        Assert.Equal(35, p.BestWpm);
        Assert.Equal(2, p.Attempts);
    }

    [Fact]
    public void Broken_file_does_not_crash()
    {
        string folder = TestHelpers.CreateTempFolder();
        File.WriteAllText(Path.Combine(folder, "progress.json"), "{ this is not json");

        var progress = new ProgressService(folder);

        Assert.Empty(progress.Data.Lessons);
        Assert.True(File.Exists(Path.Combine(folder, "progress.json.broken")));
    }
}
