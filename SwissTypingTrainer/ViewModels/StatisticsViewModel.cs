using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

// Small read-only rows for the lists on the statistics screen.
public sealed record CategoryRow(string Name, string AccuracyText, string SpeedText, double AccuracyShare, string CountText);
public sealed record StatRow(string Code, string Label, string Value);
public sealed record HistoryRow(string Date, string Source, string Title, string Wpm, string Accuracy, string Duration);

/// <summary>
/// The statistics screen: summary, charts over time, accuracy per category,
/// error heatmap, slowest characters/combinations, mix-ups and history.
/// </summary>
public partial class StatisticsViewModel : ObservableObject
{
    /// <summary>Minimum number of typed characters before weak spots make sense.</summary>
    public const int MinAttemptsForWeakSpots = 150;

    private readonly ProgressService _progress;
    private readonly StatsService _stats;
    private readonly KeyboardLayoutService _layout;
    private readonly Action _startWeakSpots;

    // Summary
    [ObservableProperty] private string _exerciseCount = "0";
    [ObservableProperty] private string _totalTime = "0 min";
    [ObservableProperty] private string _recentWpm = "–";
    [ObservableProperty] private string _recentAccuracy = "–";

    // Charts (one point per exercise, last 60)
    [ObservableProperty] private IReadOnlyList<double> _wpmValues = Array.Empty<double>();
    [ObservableProperty] private IReadOnlyList<double> _accuracyValues = Array.Empty<double>();

    // Lists
    [ObservableProperty] private IReadOnlyList<CategoryRow> _categories = Array.Empty<CategoryRow>();
    [ObservableProperty] private IReadOnlyList<StatRow> _slowChars = Array.Empty<StatRow>();
    [ObservableProperty] private IReadOnlyList<StatRow> _slowPairs = Array.Empty<StatRow>();
    [ObservableProperty] private IReadOnlyList<StatRow> _mixUps = Array.Empty<StatRow>();
    [ObservableProperty] private IReadOnlyList<HistoryRow> _history = Array.Empty<HistoryRow>();

    // Heatmap level (three radio buttons)
    [ObservableProperty] private bool _heatmapNormal = true;
    [ObservableProperty] private bool _heatmapShift;
    [ObservableProperty] private bool _heatmapAltGr;

    // Weak spots
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartWeakSpotsCommand))]
    private bool _hasEnoughData;
    [ObservableProperty] private string _weakSpotsText = "";

    public StatisticsViewModel(ProgressService progress, StatsService stats, KeyboardLayoutService layout, Action startWeakSpots)
    {
        _progress = progress;
        _stats = stats;
        _layout = layout;
        _startWeakSpots = startWeakSpots;
        Keyboard = new KeyboardViewModel(layout) { ShowFingerLegend = false };
        Refresh();
    }

    /// <summary>The keyboard used for the heatmap.</summary>
    public KeyboardViewModel Keyboard { get; }

    [RelayCommand(CanExecute = nameof(HasEnoughData))]
    private void StartWeakSpots() => _startWeakSpots();

    partial void OnHeatmapNormalChanged(bool value) { if (value) UpdateHeatmap(); }
    partial void OnHeatmapShiftChanged(bool value) { if (value) UpdateHeatmap(); }
    partial void OnHeatmapAltGrChanged(bool value) { if (value) UpdateHeatmap(); }

    /// <summary>Reloads everything (call it each time the screen is shown).</summary>
    public void Refresh()
    {
        var history = _progress.Data.History;

        // Summary
        ExerciseCount = history.Count.ToString();
        TotalTime = $"{history.Sum(h => h.DurationSeconds) / 60:0} min";
        var recent = history.TakeLast(10).ToList();
        RecentWpm = recent.Count == 0 ? "–" : $"{recent.Average(h => h.Wpm):0}";
        RecentAccuracy = recent.Count == 0 ? "–" : $"{recent.Average(h => h.Accuracy):0.0} %";

        // Charts
        var chartPoints = history.TakeLast(60).ToList();
        WpmValues = chartPoints.Select(h => h.Wpm).ToList();
        AccuracyValues = chartPoints.Select(h => h.Accuracy).ToList();

        // Categories
        Categories = _stats.GetCategoryStats(_layout)
            .Where(c => c.Stat.Attempts > 0)
            .Select(c => new CategoryRow(
                c.Category.ToGerman(),
                $"{c.Stat.Accuracy:0.0} %",
                c.Stat.TimedCount > 0 ? $"Ø {c.Stat.AverageMs:0} ms" : "–",
                c.Stat.Accuracy / 100,
                $"{c.Stat.Attempts}×"))
            .ToList();

        // Slowest characters and combinations, mix-ups
        SlowChars = _stats.GetSlowest(_stats.Data.Chars, 8)
            .Select(s => new StatRow(s.Key, $"{s.Value.Accuracy:0} % richtig", $"{s.Value.AverageMs:0} ms"))
            .ToList();
        SlowPairs = _stats.GetSlowest(_stats.Data.Pairs, 8, minTimed: 3)
            .Select(s => new StatRow(s.Key, $"{Show(s.Key[1])} nach {Show(s.Key[0])}", $"{s.Value.AverageMs:0} ms"))
            .ToList();
        MixUps = _stats.GetTopMixUps(8)
            .Select(m => new StatRow($"{Show(m.Expected)} → {Show(m.Typed)}", $"{Show(m.Typed)} statt {Show(m.Expected)}", $"{m.Count}×"))
            .ToList();

        // History, newest first
        History = history.AsEnumerable().Reverse().Take(100)
            .Select(h => new HistoryRow(
                h.Date.ToString("dd.MM.yy HH:mm"),
                h.LessonNumber is { } n ? $"Lektion {n}" : h.Mode,
                h.Title,
                $"{h.Wpm:0}",
                $"{h.Accuracy:0.0} %",
                $"{(int)(h.DurationSeconds / 60)}:{(int)(h.DurationSeconds % 60):00}"))
            .ToList();

        // Weak spots
        (HasEnoughData, WeakSpotsText) = DescribeWeakSpots(_stats);

        UpdateHeatmap();
    }

    /// <summary>
    /// Can the weak-spots mode start, and the text explaining why (not). Used here and on the
    /// Training screen, so both always say the same.
    /// </summary>
    public static (bool CanStart, string Text) DescribeWeakSpots(StatsService stats)
    {
        if (stats.TotalAttempts < MinAttemptsForWeakSpots)
            return (false, $"Verfügbar ab {MinAttemptsForWeakSpots} getippten Zeichen (bisher {stats.TotalAttempts}).");

        var weak = stats.GetWeakSpots();
        return weak.Any
            ? (true, $"Deine Schwachstellen – {weak.Describe()}")
            : (false, "Keine deutlichen Schwachstellen gefunden – sehr gut! Tippe weiter, dann wird die Auswertung genauer.");
    }

    private void UpdateHeatmap()
    {
        var level = HeatmapAltGr ? KeyLevel.AltGr : HeatmapShift ? KeyLevel.Shift : KeyLevel.Normal;
        Keyboard.ShowHeatmap(_stats.GetHeatmap(_layout, level), level);
    }

    private static string Show(char c) => c switch { ' ' => "␣", '\n' => "↵", '\t' => "⇥", _ => c.ToString() };
}
