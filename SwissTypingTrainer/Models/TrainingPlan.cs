namespace SwissTypingTrainer.Models;

/// <summary>What the training screen should run: a lesson or a free list of exercises.</summary>
public sealed class TrainingPlan
{
    public required string Title { get; init; }
    public required IReadOnlyList<Exercise> Exercises { get; init; }

    /// <summary>Set for lessons: exercises are done in order and the lesson can be passed.</summary>
    public Lesson? Lesson { get; init; }

    /// <summary>Is there a lesson after this one?</summary>
    public bool HasNextLesson { get; init; }

    /// <summary>Name for the history: "Lektion", "Snippets", "Schwachstellen", ...</summary>
    public string Mode { get; init; } = "Snippets";

    /// <summary>Characters to point out in the subtitle ("Neu: ..." / "Fokus: ..."), optional.</summary>
    public string? FocusText { get; init; }

    /// <summary>true for prose texts: long lines wrap at the window edge (code never wraps).</summary>
    public bool WrapText { get; init; }
}
