using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// The on-screen keyboard: all keys plus "which key and which modifier to press next".
/// </summary>
public sealed class KeyboardViewModel
{
    private readonly Dictionary<string, KeyViewModel> _keysById;

    public KeyboardViewModel(KeyboardLayoutService layout)
    {
        Keys = layout.Keys.Select(k => new KeyViewModel(k)).ToList();
        _keysById = Keys.ToDictionary(k => k.Key.Id);
    }

    public IReadOnlyList<KeyViewModel> Keys { get; }

    // Size of the whole keyboard in pixels: 15 key units wide, 5 rows high.
    public double Width => 15 * KeyViewModel.Unit;
    public double Height => 5 * KeyViewModel.Unit;

    public KeyViewModel GetKey(string id) => _keysById[id];

    /// <summary>Highlights the key of this stroke and its modifier. null = highlight nothing.</summary>
    public void Highlight(KeyStroke? stroke)
    {
        foreach (var key in Keys)
        {
            key.IsTarget = false;
            key.IsModifierTarget = false;
        }

        if (stroke is null) return;

        GetKey(stroke.Key.Id).IsTarget = true;

        string? modifierId = stroke.Modifier switch
        {
            ModifierKey.LeftShift => "LeftShift",
            ModifierKey.RightShift => "RightShift",
            ModifierKey.AltGr => "AltGr",
            _ => null,
        };
        if (modifierId is not null)
            GetKey(modifierId).IsModifierTarget = true;
    }
}
