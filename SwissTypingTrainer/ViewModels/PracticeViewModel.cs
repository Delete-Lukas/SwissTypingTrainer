using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The "Training" screen: free practice outside the course
/// (symbol sprint, timed test, code mode, snippets, weak spots).
/// The actual work is done by MainViewModel; this screen only offers the buttons.
/// </summary>
public partial class PracticeViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly StatsService _stats;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartWeakSpotsCommand))]
    private bool _canStartWeakSpots;

    [ObservableProperty] private string _weakSpotsInfo = "";

    /// <summary>Which letters the words mode uses.</summary>
    [ObservableProperty] private string _wordsInfo = "";

    public PracticeViewModel(MainViewModel main, StatsService stats)
    {
        _main = main;
        _stats = stats;
        Refresh();
    }

    public void Refresh()
    {
        (CanStartWeakSpots, WeakSpotsInfo) = StatisticsViewModel.DescribeWeakSpots(_stats);
        WordsInfo = _main.DescribeLearnedLetters();
    }

    [RelayCommand]
    private void StartSprint() => _main.StartSymbolSprint();

    /// <summary>minutes comes from the button (CommandParameter "1", "3" or "5").</summary>
    [RelayCommand]
    private void StartTimedTest(string minutes) => _main.StartTimedTest(int.Parse(minutes));

    [RelayCommand]
    private void OpenCodeMode() => _main.ShowCodeModeCommand.Execute(null);

    [RelayCommand]
    private void StartSnippets() => _main.ShowSnippetsCommand.Execute(null);

    [RelayCommand(CanExecute = nameof(CanStartWeakSpots))]
    private void StartWeakSpots() => _main.StartWeakSpots();

    [RelayCommand]
    private void StartWords() => _main.StartWords();

    [RelayCommand]
    private void StartTexts() => _main.StartTexts();
}
