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

    /// <summary>Show the finger color legend below the keyboard (off for the heatmap).</summary>
    public bool ShowFingerLegend { get; init; } = true;

    // Size of the whole keyboard in pixels: 15 key units wide, 5 rows high.
    public double Width => 15 * KeyViewModel.Unit;
    public double Height => 5 * KeyViewModel.Unit;

    public KeyViewModel GetKey(string id) => _keysById[id];

    /// <summary>
    /// Colors the keys by error rate (statistics screen). perKey: key id -> counters
    /// for the chosen level. Keys without data are dimmed.
    /// </summary>
    public void ShowHeatmap(IReadOnlyDictionary<string, KeyStat> perKey, KeyLevel level)
    {
        foreach (var key in Keys)
        {
            if (perKey.TryGetValue(key.Key.Id, out var stat) && stat.Attempts > 0)
            {
                string shown = key.Key.GetOutput(level) is { } output ? Show(output.Character) : key.Key.DisplayName;
                key.Heat = stat.ErrorRate;
                key.HeatText = $"{shown}: {stat.ErrorRate * 100:0} % Fehler · {stat.Attempts}× getippt";
                key.IsDimmed = false;
            }
            else
            {
                key.Heat = null;
                key.HeatText = null;
                key.IsDimmed = true;
            }
        }
    }

    private static string Show(char c) => c switch { ' ' => "Leertaste", '\n' => "Enter", '\t' => "Tab", _ => c.ToString() };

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
