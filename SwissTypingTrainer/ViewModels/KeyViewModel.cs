using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.ViewModels;

/// <summary>One key of the on-screen keyboard: position, labels and highlight state.</summary>
public partial class KeyViewModel : ObservableObject
{
    /// <summary>Size of a normal key in pixels (the whole keyboard is scaled to fit anyway).</summary>
    public const double Unit = 52;
    private const double Gap = 4;
    private const double Radius = 6;

    public KeyViewModel(KeyDefinition key)
    {
        Key = key;

        Left = key.X * Unit;
        Top = key.Row * Unit;
        Width = key.Width * Unit - Gap;
        Height = key.RowSpan * Unit - Gap;
        Outline = CreateOutline(key);

        bool isLetter = key.Normal is { } n && char.IsLetter(n.Character)
                        && key.Shift?.Character == char.ToUpperInvariant(n.Character);

        if (key.Kind != KeyKind.Character || key.Id == "Space")
        {
            CenterLabel = key.Label ?? key.Id;   // "Shift", "Enter", "Leertaste", ...
        }
        else if (isLetter)
        {
            LetterLabel = key.Shift!.Character.ToString(); // keycaps show the capital letter
            AltGrLabel = Show(key.AltGr);                  // € on E
        }
        else
        {
            NormalLabel = Show(key.Normal);
            ShiftLabel = Show(key.Shift);
            AltGrLabel = Show(key.AltGr);
        }

        NormalIsDead = key.Normal?.IsDead == true;
        ShiftIsDead = key.Shift?.IsDead == true;
        AltGrIsDead = key.AltGr?.IsDead == true;
    }

    public KeyDefinition Key { get; }
    public Finger Finger => Key.Finger;

    // Position and size in pixels
    public double Left { get; }
    public double Top { get; }
    public double Width { get; }
    public double Height { get; }

    /// <summary>The key's shape (a rounded rectangle, or an L for the Swiss Enter key).</summary>
    public Geometry Outline { get; }

    // Labels. Only the ones that apply are set; the others stay null (and are hidden).
    public string? LetterLabel { get; }
    public string? NormalLabel { get; }
    public string? ShiftLabel { get; }
    public string? AltGrLabel { get; }
    public string? CenterLabel { get; }

    // Dead keys are shown in a different color.
    public bool NormalIsDead { get; }
    public bool ShiftIsDead { get; }
    public bool AltGrIsDead { get; }

    /// <summary>This is the key to press next.</summary>
    [ObservableProperty] private bool _isTarget;

    /// <summary>This modifier (Shift or AltGr) must be held for the next key.</summary>
    [ObservableProperty] private bool _isModifierTarget;

    // ----- Heatmap (statistics screen) -----

    /// <summary>Error rate 0.0-1.0 for the heatmap, or null when the key has no data.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHeat))]
    private double? _heat;

    public bool HasHeat => Heat is not null;

    /// <summary>Tooltip, e.g. "{ : 12 % Fehler · 48× getippt".</summary>
    [ObservableProperty] private string? _heatText;

    /// <summary>Heatmap shows no data for this key at the chosen level.</summary>
    [ObservableProperty] private bool _isDimmed;

    private static string? Show(KeyOutput? output) => output is null ? null : output.Character.ToString();

    private Geometry CreateOutline(KeyDefinition key)
    {
        var top = new RectangleGeometry(new Rect(0, 0, Width, Height), Radius, Radius);
        if (key.Id != "Enter")
            return Freeze(top);

        // Swiss (ISO) Enter: wide in the top row, a bit narrower in the home row.
        var upper = new RectangleGeometry(new Rect(0, 0, Width, Unit - Gap), Radius, Radius);
        double indent = 0.25 * Unit;
        var lower = new RectangleGeometry(new Rect(indent, 0, Width - indent, Height), Radius, Radius);
        return Freeze(new CombinedGeometry(GeometryCombineMode.Union, upper, lower));
    }

    private static Geometry Freeze(Geometry g)
    {
        g.Freeze(); // frozen = read-only, faster to draw
        return g;
    }
}
