using CommunityToolkit.Mvvm.ComponentModel;
using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>One lesson in the lesson list, with its lock/pass state.</summary>
public partial class LessonItemViewModel : ObservableObject
{
    public LessonItemViewModel(Lesson lesson, KeyboardLayoutService layout)
    {
        Lesson = lesson;
        BlockName = LessonService.BlockNames.TryGetValue(lesson.Block, out var name) ? name : lesson.Block;

        // "a s d f" with spaces, so single characters are easy to see
        NewCharactersText = string.Join(" ", lesson.NewCharacters.ToCharArray());

        // How to type each new symbol (letters are obvious after a while, symbols are not)
        CharacterHints = lesson.NewCharacters
            .Where(c => !char.IsLetter(c) && layout.TryGetKeyInfo(c, out _))
            .Select(layout.Describe)
            .ToList();
    }

    public Lesson Lesson { get; }
    public int Number => Lesson.Number;
    public string Title => Lesson.Title;
    public string Description => Lesson.Description;
    public string BlockName { get; }
    public string NewCharactersText { get; }
    public bool HasNewCharacters => NewCharactersText.Length > 0;
    public IReadOnlyList<string> CharacterHints { get; }

    [ObservableProperty] private bool _isUnlocked;
    [ObservableProperty] private bool _isPassed;
    [ObservableProperty] private string _bestText = "";
}
