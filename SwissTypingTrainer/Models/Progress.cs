namespace SwissTypingTrainer.Models;

// Everything that is saved to %AppData%\SwissTypingTrainer\progress.json.

public sealed class ProgressData
{
    /// <summary>Progress per lesson number.</summary>
    public Dictionary<int, LessonProgress> Lessons { get; set; } = new();

    /// <summary>Every finished exercise, oldest first.</summary>
    public List<SessionResult> History { get; set; } = new();
}

public sealed class LessonProgress
{
    public bool Passed { get; set; }
    public double BestAccuracy { get; set; }
    public double BestWpm { get; set; }
    public int Attempts { get; set; }
    public DateTime? LastPlayed { get; set; }
}

/// <summary>One finished exercise in the history.</summary>
public sealed class SessionResult
{
    public DateTime Date { get; set; }
    public string Mode { get; set; } = "";       // "Lektion", "Snippets", ...
    public int? LessonNumber { get; set; }
    public string Title { get; set; } = "";
    public double Wpm { get; set; }
    public double Accuracy { get; set; }
    public double DurationSeconds { get; set; }
    public int Characters { get; set; }
    public int Errors { get; set; }
}
