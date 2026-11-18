using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer;

/// <summary>
/// The main window catches all keyboard input and passes it to the current
/// screen. Catching it here (instead of in a TextBox) means no control can
/// "steal" keys, and there is no auto-pairing of brackets or quotes.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Focus(); // the window needs keyboard focus to get TextInput
        DataContextChanged += OnDataContextChanged;
        SourceInitialized += (_, _) => Services.ThemeService.ApplyTitleBar(this); // dark/light title bar
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private IKeyboardInputTarget? InputTarget => ViewModel?.CurrentViewModel as IKeyboardInputTarget;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyPropertyChanged old) old.PropertyChanged -= OnViewModelPropertyChanged;
        if (e.NewValue is INotifyPropertyChanged now) now.PropertyChanged += OnViewModelPropertyChanged;
    }

    // When the training screen opens, take the keyboard focus back from the
    // lesson list (otherwise the list would still get the arrow keys etc.).
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentViewModel) && InputTarget is not null)
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => Keyboard.Focus(this));
    }

    // TextInput gives us the character Windows PRODUCED (after Shift, AltGr
    // and dead keys), not the physical key. That's exactly what we need.
    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.Text) && InputTarget?.OnTextInput(e.Text) == true)
            e.Handled = true;
    }

    // KeyDown is only used for Backspace, Enter, Tab, Esc, Ctrl+R and to notice dead keys.
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool isDeadKey = e.Key == Key.DeadCharProcessed;
        Key key = e.Key == Key.System ? e.SystemKey : e.Key; // Alt combinations arrive as Key.System

        if (InputTarget?.OnKeyDown(key, Keyboard.Modifiers, isDeadKey) == true)
            e.Handled = true;
    }

    private void Window_Deactivated(object? sender, EventArgs e) => InputTarget?.OnWindowDeactivated();
}
