using System.IO;
using System.Text.Json;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Saves and loads your progress (passed lessons, history) as JSON in
/// %AppData%\SwissTypingTrainer\progress.json.
/// </summary>
public sealed class ProgressService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _file;

    /// <param name="folder">Where to save. Default: %AppData%\SwissTypingTrainer. Tests use a temp folder.</param>
    public ProgressService(string? folder = null)
    {
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SwissTypingTrainer");
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "progress.json");
        Data = Load();
    }

    public ProgressData Data { get; }

    public LessonProgress? GetLessonProgress(int lessonNumber) =>
        Data.Lessons.TryGetValue(lessonNumber, out var p) ? p : null;

    public bool IsPassed(int lessonNumber) => GetLessonProgress(lessonNumber)?.Passed == true;

    /// <summary>Adds a finished exercise to the history and saves.</summary>
    public void AddResult(SessionResult result)
    {
        Data.History.Add(result);
        Save();
    }

    /// <summary>Records a finished lesson (best values are kept) and saves.</summary>
    public void RecordLesson(int lessonNumber, double accuracy, double wpm, bool passed)
    {
        if (!Data.Lessons.TryGetValue(lessonNumber, out var progress))
            Data.Lessons[lessonNumber] = progress = new LessonProgress();

        progress.Attempts++;
        progress.Passed |= passed; // once passed, it stays passed
        progress.BestAccuracy = Math.Max(progress.BestAccuracy, accuracy);
        progress.BestWpm = Math.Max(progress.BestWpm, wpm);
        progress.LastPlayed = DateTime.Now;
        Save();
    }

    // ------------------------------------------------------------------
    // Daily goal and streak
    // ------------------------------------------------------------------

    /// <summary>Minutes practised on one day (sum of all finished exercises).</summary>
    public double GetMinutesOn(DateTime day) =>
        Data.History.Where(h => h.Date.Date == day.Date).Sum(h => h.DurationSeconds) / 60;

    /// <summary>
    /// Number of days in a row on which you reached the daily goal. Today only
    /// counts once the goal is reached, so the streak isn't "broken" in the morning.
    /// </summary>
    public int GetStreak(double goalMinutes, DateTime today)
    {
        var minutesPerDay = Data.History
            .GroupBy(h => h.Date.Date)
            .ToDictionary(g => g.Key, g => g.Sum(h => h.DurationSeconds) / 60);
        bool Reached(DateTime day) => minutesPerDay.GetValueOrDefault(day) >= goalMinutes;

        var day = today.Date;
        if (!Reached(day)) day = day.AddDays(-1); // today still in progress
        int streak = 0;
        while (Reached(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }

    private ProgressData Load()
    {
        if (!File.Exists(_file))
            return new ProgressData();
        try
        {
            return JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(_file)) ?? new ProgressData();
        }
        catch (JsonException)
        {
            // Damaged file: keep a copy and start fresh instead of crashing.
            File.Copy(_file, _file + ".broken", overwrite: true);
            return new ProgressData();
        }
    }

    private void Save()
    {
        // Write to a temp file first, so a crash while saving never destroys the old file.
        string temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Data, JsonOptions));
        File.Move(temp, _file, overwrite: true);
    }
}
