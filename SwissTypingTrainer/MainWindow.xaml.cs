using System.Windows;
using System.Windows.Input;
using SwissTypingTrainer.Services;
using SwissTypingTrainer.ViewModels;

namespace SwissTypingTrainer;

public partial class MainWindow : Window
{
    private readonly LayoutExplorerViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new LayoutExplorerViewModel(new KeyboardLayoutService());
        DataContext = _viewModel;

        // The window itself must have keyboard focus to receive TextInput.
        Loaded += (_, _) => Focus();
    }

    // TextInput gives us the character Windows PRODUCED (after Shift, AltGr
    // and dead keys), not the physical key. That's exactly what we need.
    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text)) return;
        _viewModel.HandleTextInput(e.Text);
        e.Handled = true;
    }

    // Enter and Tab are handled as keys (Tab would otherwise move the focus).
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _viewModel.HandleTextInput("\n");
            e.Handled = true;
        }
        else if (e.Key == Key.Tab)
        {
            _viewModel.HandleTextInput("\t");
            e.Handled = true;
        }
    }
}
