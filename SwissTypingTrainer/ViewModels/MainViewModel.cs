using CommunityToolkit.Mvvm.ComponentModel;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The main window's ViewModel. It only knows which screen is shown right now.
/// MainWindow.xaml has a DataTemplate per screen type that picks the matching View.
/// Later phases add lesson selection, statistics and settings here.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private object _currentViewModel;

    public MainViewModel(TrainingViewModel training)
    {
        _currentViewModel = training;
    }
}
