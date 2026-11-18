namespace SwissTypingTrainer.Models;

// These classes mirror the JSON files in Data/Lessons/ (one file per lesson).

/// <summary>A lesson of about 15 minutes: some hand-written exercises plus generated drills.</summary>
public sealed class Lesson
{
    public int Number { get; set; }

    /// <summary>Course block: "A" (Grundlagen) ... "E" (Extras).</summary>
    public string Block { get; set; } = "";

    public string Title { get; set; } = "";

    /// <summary>Explanation shown before you start (finger placement, tips).</summary>
    public string Description { get; set; } = "";

    /// <summary>The characters this lesson introduces. Later lessons repeat them.</summary>
    public string NewCharacters { get; set; } = "";

    /// <summary>Hand-written exercises, typed in this order.</summary>
    public List<LessonExercise> Exercises { get; set; } = new();

    /// <summary>Optional: random drills generated from the new and earlier characters.</summary>
    public DrillSettings? Drills { get; set; }
}

public sealed class LessonExercise
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>How the ExerciseGenerator builds random drills for a lesson.</summary>
public sealed class DrillSettings
{
    /// <summary>"letters", "capitals", "numbers" or "symbols".</summary>
    public string Style { get; set; } = "letters";

    /// <summary>How many drill exercises.</summary>
    public int Count { get; set; } = 3;

    /// <summary>Lines per drill (Enter between lines).</summary>
    public int Lines { get; set; } = 2;

    /// <summary>Approximate characters per line.</summary>
    public int LineLength { get; set; } = 44;

    /// <summary>Share of characters taken from earlier lessons (spaced repetition), 0.0-1.0.</summary>
    public double ReviewShare { get; set; } = 0.3;
}
