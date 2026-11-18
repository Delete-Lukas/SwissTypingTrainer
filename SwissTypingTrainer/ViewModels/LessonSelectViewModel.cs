using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The lesson overview: all lessons grouped by block. A lesson is unlocked
/// when the one before it was passed (≥ 95 % accuracy).
/// </summary>
public partial class LessonSelectViewModel : ObservableObject
{
    private readonly LessonService _lessons;
    private readonly ProgressService _progress;
    private readonly Action<Lesson> _startLesson;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    private LessonItemViewModel? _selected;

    /// <summary>To look at later lessons without passing the earlier ones (not saved).</summary>
    [ObservableProperty] private bool _unlockAll;

    public LessonSelectViewModel(LessonService lessons, ProgressService progress,
                                 KeyboardLayoutService layout, Action<Lesson> startLesson)
    {
        _lessons = lessons;
        _progress = progress;
        _startLesson = startLesson;
        Items = lessons.Lessons.Select(l => new LessonItemViewModel(l, layout)).ToList();
        Refresh();
    }

    public IReadOnlyList<LessonItemViewModel> Items { get; }

    /// <summary>Re-reads the progress (call it when coming back from a lesson).</summary>
    public void Refresh()
    {
        bool previousPassed = true; // the first lesson is always open
        foreach (var item in Items)
        {
            var progress = _progress.GetLessonProgress(item.Number);
            item.IsPassed = progress?.Passed == true;
            item.IsUnlocked = UnlockAll || previousPassed;
            item.BestText = progress is null
                ? ""
                : $"Bestwert: {progress.BestAccuracy:0.0} % · {progress.BestWpm:0} WPM";
            previousPassed = item.IsPassed;
        }

        // Select the first lesson that is open but not passed yet (= where you are in the course).
        Selected ??= Items.FirstOrDefault(i => i.IsUnlocked && !i.IsPassed) ?? Items.FirstOrDefault();
        StartCommand.NotifyCanExecuteChanged();
    }

    partial void OnUnlockAllChanged(bool value) => Refresh();

    private bool CanStart() => Selected?.IsUnlocked == true;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (Selected is not null)
            _startLesson(Selected.Lesson);
    }
}
