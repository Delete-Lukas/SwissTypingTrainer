using System.Text;
using SwissTypingTrainer.Models;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Builds random drill texts from a set of characters. A part of the
/// characters comes from earlier lessons ("review"), so nothing is forgotten
/// (spaced repetition).
/// </summary>
public sealed class ExerciseGenerator
{
    // Letters used next to symbols in symbol drills, e.g. "(x)", "a;", "[i]".
    private const string CodeLetters = "abcdeinstxyz";

    private readonly Random _random;

    /// <param name="random">Pass a Random with a fixed seed in tests to get the same text every time.</param>
    public ExerciseGenerator(Random? random = null)
    {
        _random = random ?? new Random();
    }

    /// <summary>
    /// Creates one drill text with settings.Lines lines.
    /// </summary>
    /// <param name="newChars">Characters of this lesson (practised most).</param>
    /// <param name="reviewChars">Characters from earlier lessons (mixed in).</param>
    public string CreateDrill(DrillSettings settings, string newChars, string reviewChars)
    {
        // A lesson without new characters (e.g. "switching modifiers") only reviews.
        if (newChars.Length == 0) newChars = reviewChars;
        if (newChars.Length == 0)
            throw new ArgumentException("A drill needs at least some characters.");

        var lines = new List<string>();
        for (int i = 0; i < settings.Lines; i++)
            lines.Add(CreateLine(settings, newChars, reviewChars));
        return string.Join("\n", lines);
    }

    /// <summary>
    /// Weak-spots drill: code-like tokens built from your weakest symbols and
    /// combinations, e.g. weak pair "){" gives tokens like "x){".
    /// </summary>
    public string CreateWeakSpotDrill(string weakSymbols, IReadOnlyList<string> weakPairs, string reviewSymbols,
                                      int lines = 2, int lineLength = 44)
    {
        if (weakSymbols.Length == 0)
            weakSymbols = new string(weakPairs.SelectMany(p => p).Where(IsSymbol).Distinct().ToArray());
        if (weakSymbols.Length == 0)
            throw new ArgumentException("No weak spots given.");

        var result = new List<string>();
        for (int i = 0; i < lines; i++)
        {
            var line = new StringBuilder();
            while (line.Length < lineLength)
            {
                string token = weakPairs.Count > 0 && _random.NextDouble() < 0.4
                    ? PickFrom(CodeLetters) + weakPairs[_random.Next(weakPairs.Count)]
                    : SymbolToken(weakSymbols, reviewSymbols, reviewShare: 0.2);
                if (line.Length > 0) line.Append(' ');
                line.Append(token);
            }
            result.Add(line.ToString());
        }
        return string.Join("\n", result);
    }

    private string CreateLine(DrillSettings settings, string newChars, string reviewChars)
    {
        var line = new StringBuilder();
        while (line.Length < settings.LineLength)
        {
            string token = settings.Style switch
            {
                "capitals" => CapitalWord(newChars, reviewChars),
                "numbers" => NumberToken(newChars, reviewChars),
                "symbols" => SymbolToken(newChars, reviewChars, settings.ReviewShare),
                _ => Word(newChars, reviewChars, settings.ReviewShare, _random.Next(2, 6)),
            };
            if (line.Length > 0) line.Append(' ');
            line.Append(token);
        }
        return line.ToString();
    }

    /// <summary>A pseudo-word like "fjdk" from new and review letters.</summary>
    private string Word(string newChars, string reviewChars, double reviewShare, int length)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < length; i++)
            sb.Append(Pick(newChars, reviewChars, reviewShare));
        return sb.ToString();
    }

    /// <summary>"Fasd": one capital letter (new) + lowercase letters (review).</summary>
    private string CapitalWord(string capitals, string lowercase)
    {
        string rest = lowercase.Length > 0 ? Word(lowercase, "", 0, _random.Next(1, 5)) : "";
        return PickFrom(capitals) + rest;
    }

    /// <summary>Digit groups like "42" or "2026", sometimes a short word.</summary>
    private string NumberToken(string digits, string letters)
    {
        if (letters.Length > 0 && _random.NextDouble() < 0.3)
            return Word(letters, "", 0, _random.Next(2, 5));
        return Word(digits, "", 0, _random.Next(1, 5));
    }

    /// <summary>
    /// Code-like symbol groups: "(;", "a;", "(x)", "[i]". At least half of every
    /// token is symbols, so the whole drill is clearly above 40 % symbols.
    /// </summary>
    private string SymbolToken(string newChars, string reviewChars, double reviewShare)
    {
        double r = _random.NextDouble();
        if (r < 0.45) // 2-3 symbols
            return Word(newChars, reviewChars, reviewShare, _random.Next(2, 4));
        if (r < 0.75) // letter + 1-2 symbols
            return PickFrom(CodeLetters) + Word(newChars, reviewChars, reviewShare, _random.Next(1, 3));
        // symbol + letter + symbol
        return $"{Pick(newChars, reviewChars, reviewShare)}{PickFrom(CodeLetters)}{Pick(newChars, reviewChars, reviewShare)}";
    }

    private char Pick(string newChars, string reviewChars, double reviewShare) =>
        reviewChars.Length > 0 && _random.NextDouble() < reviewShare ? PickFrom(reviewChars) : PickFrom(newChars);

    private char PickFrom(string chars) => chars[_random.Next(chars.Length)];

    /// <summary>Share of symbols among the non-whitespace characters (0.0-1.0).</summary>
    public static double SymbolShare(string text)
    {
        int visible = text.Count(c => !char.IsWhiteSpace(c));
        if (visible == 0) return 0;
        int symbols = text.Count(IsSymbol);
        return (double)symbols / visible;
    }

    /// <summary>Anything that is not a letter, digit or whitespace: ( ) { } ; ^ ...</summary>
    public static bool IsSymbol(char c) => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c);
}
