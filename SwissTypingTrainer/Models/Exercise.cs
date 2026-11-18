namespace SwissTypingTrainer.Models;

/// <summary>One text to type. A lesson (phase 4) will consist of several exercises.</summary>
public sealed class Exercise
{
    public required string Title { get; init; }
    public required string Text { get; init; }

    /// <summary>Optional time limit (for timed tests). null = no limit.</summary>
    public TimeSpan? TimeLimit { get; init; }
}
