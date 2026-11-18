using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// Code mode: paste your own code (or load a .cs file) and type it out.
/// Long code is cut into exercises of a few lines each.
/// </summary>
public partial class CodeModeViewModel : ObservableObject
{
    private readonly KeyboardLayoutService _layout;
    private readonly Action<TrainingPlan> _start;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    private string _code = "";

    [ObservableProperty] private int _linesPerExercise = 12;
    [ObservableProperty] private bool _dedent = true;
    [ObservableProperty] private string _info = "Füge Code ein (Ctrl+V) oder lade eine .cs-Datei.";
    [ObservableProperty] private string _sourceName = "Eigener Code";

    public CodeModeViewModel(KeyboardLayoutService layout, Action<TrainingPlan> start)
    {
        _layout = layout;
        _start = start;
    }

    /// <summary>Choices for the "lines per exercise" box.</summary>
    public IReadOnlyList<int> LineChoices { get; } = new[] { 5, 8, 12, 20, 30 };

    [RelayCommand]
    private void LoadFile()
    {
        // OpenFileDialog is the standard Windows "Open" dialog.
        var dialog = new OpenFileDialog
        {
            Title = "C#-Datei laden",
            Filter = "C#-Dateien (*.cs)|*.cs|Textdateien (*.txt)|*.txt|Alle Dateien (*.*)|*.*",
        };
        if (dialog.ShowDialog() != true) return;

        Code = File.ReadAllText(dialog.FileName);
        SourceName = Path.GetFileName(dialog.FileName);
        Info = $"{SourceName} geladen ({Code.Split('\n').Length} Zeilen).";
    }

    private bool CanStart() => !string.IsNullOrWhiteSpace(Code);

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        var cleaned = CodeTextService.Clean(Code, _layout);
        var chunks = CodeTextService.Split(cleaned.Text, LinesPerExercise, Dedent);
        if (chunks.Count == 0)
        {
            Info = "Im Text ist nichts zum Tippen übrig.";
            return;
        }

        // Tell the user what was changed, so nothing is a surprise.
        var notes = new List<string>();
        if (cleaned.Replaced > 0) notes.Add($"{cleaned.Replaced} Sonderzeichen ersetzt (z. B. “ ” → \")");
        if (cleaned.Removed.Length > 0) notes.Add($"nicht tippbar und entfernt: {cleaned.Removed}");
        Info = notes.Count > 0 ? string.Join(" · ", notes) : $"{chunks.Count} Übungen erstellt.";

        _start(new TrainingPlan
        {
            Title = $"Code-Modus: {SourceName}",
            Exercises = chunks.Select((c, i) => new Exercise { Title = $"Teil {i + 1}", Text = c }).ToList(),
            Mode = "Code-Modus",
        });
    }
}
