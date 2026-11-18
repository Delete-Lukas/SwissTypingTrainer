namespace SwissTypingTrainer.Models;

/// <summary>
/// The numbers of one finished exercise. Several results can be combined
/// into a lesson result (Combine), weighted by the number of characters.
/// </summary>
public sealed record ExerciseResult(
    int Tried,            // positions typed at least once
    int FirstTryCorrect,  // positions right on the first try
    int CorrectChars,     // correct characters at the end (for WPM)
    TimeSpan Duration)
{
    public int Errors => Tried - FirstTryCorrect;

    public double Accuracy => Tried == 0 ? 100 : 100.0 * FirstTryCorrect / Tried;

    public double Wpm => Duration.TotalMinutes < 1.0 / 60 ? 0 : CorrectChars / 5.0 / Duration.TotalMinutes;

    public static ExerciseResult Combine(IEnumerable<ExerciseResult> results)
    {
        var list = results.ToList();
        return new ExerciseResult(
            list.Sum(r => r.Tried),
            list.Sum(r => r.FirstTryCorrect),
            list.Sum(r => r.CorrectChars),
            TimeSpan.FromTicks(list.Sum(r => r.Duration.Ticks)));
    }
}
