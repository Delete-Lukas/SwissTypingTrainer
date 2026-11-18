using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>One line in the list: a typed character and how to type it.</summary>
public sealed record TypedCharacterInfo(string Character, string Hint, string Details);

/// <summary>
/// Phase 1 test screen: press any key and see how the layout model explains it.
/// This screen will be replaced by the training screen in phase 2.
/// </summary>
public partial class LayoutExplorerViewModel : ObservableObject
{
    private readonly KeyboardLayoutService _layout;

    // [ObservableProperty] generates a public property "LastHint" that tells
    // the UI to refresh whenever the value changes.
    [ObservableProperty]
    private string _lastHint = "Drücke eine Taste …";

    public LayoutExplorerViewModel(KeyboardLayoutService layout)
    {
        _layout = layout;
    }

    /// <summary>Newest first.</summary>
    public ObservableCollection<TypedCharacterInfo> History { get; } = new();

    /// <summary>Called by the window with the text from WPF's TextInput event.</summary>
    public void HandleTextInput(string text)
    {
        foreach (char raw in text)
        {
            char c = raw == '\r' ? '\n' : raw;
            TypedCharacterInfo entry;

            if (_layout.TryGetKeyInfo(c, out var info))
            {
                string details = $"Kategorie: {info.Category.ToGerman()} · Ebene: {info.Level.ToGerman()}";
                entry = new TypedCharacterInfo(Show(c), _layout.Describe(c), details);
            }
            else
            {
                entry = new TypedCharacterInfo(Show(c), "Nicht im Schweizer Layout", $"U+{(int)c:X4}");
            }

            LastHint = entry.Hint;
            History.Insert(0, entry);
            if (History.Count > 30) History.RemoveAt(History.Count - 1);
        }
    }

    private static string Show(char c) => c switch
    {
        ' ' => "·",
        '\n' => "↵",
        '\t' => "→",
        _ => c.ToString(),
    };
}
