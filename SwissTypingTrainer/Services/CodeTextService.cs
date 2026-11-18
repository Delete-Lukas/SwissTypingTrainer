using System.Text;

namespace SwissTypingTrainer.Services;

/// <summary>
/// Prepares your own code for "code mode": replaces characters that don't
/// exist on the Swiss keyboard and cuts long files into exercises.
/// </summary>
public static class CodeTextService
{
    /// <summary>Characters that often come from Word, websites or AI tools, and their typeable version.</summary>
    private static readonly Dictionary<char, string> Replacements = new()
    {
        ['‘'] = "'", ['’'] = "'", ['‚'] = "'",
        ['“'] = "\"", ['”'] = "\"", ['„'] = "\"",
        ['–'] = "-", ['—'] = "-", ['−'] = "-",
        ['…'] = "...",
        [' '] = " ", [' '] = " ", [' '] = " ",
        ['ß'] = "ss",
        ['×'] = "*",
        ['→'] = "->",
    };

    /// <summary>The result of cleaning a text.</summary>
    public sealed record CleanResult(string Text, int Replaced, string Removed);

    /// <summary>
    /// Replaces known special characters and removes everything else that
    /// cannot be typed on the Swiss keyboard (e.g. emojis).
    /// </summary>
    public static CleanResult Clean(string code, KeyboardLayoutService layout)
    {
        var sb = new StringBuilder(code.Length);
        int replaced = 0;
        var removed = new HashSet<char>();

        foreach (char c in code.Replace("\r\n", "\n"))
        {
            if (Replacements.TryGetValue(c, out var replacement))
            {
                sb.Append(replacement);
                replaced++;
            }
            else if (layout.TryGetKeyInfo(c, out _))
            {
                sb.Append(c);
            }
            else
            {
                removed.Add(c);
            }
        }
        return new CleanResult(sb.ToString(), replaced, new string(removed.ToArray()));
    }

    /// <summary>
    /// Cuts the code into pieces of at most linesPerChunk lines (empty lines at
    /// the start and end of a piece are dropped). dedent = remove the indentation
    /// all lines of a piece share, so code from deep inside a class starts at the left.
    /// </summary>
    public static List<string> Split(string code, int linesPerChunk, bool dedent)
    {
        var lines = TypingEngine.NormalizeTarget(code).Split('\n');
        var chunks = new List<string>();

        for (int start = 0; start < lines.Length; start += linesPerChunk)
        {
            var chunk = lines.Skip(start).Take(linesPerChunk)
                .SkipWhile(string.IsNullOrWhiteSpace)
                .Reverse().SkipWhile(string.IsNullOrWhiteSpace).Reverse()
                .ToList();
            if (chunk.Count == 0) continue;

            if (dedent)
            {
                int common = chunk.Where(l => l.Trim().Length > 0)
                                  .Min(l => l.Length - l.TrimStart(' ', '\t').Length);
                chunk = chunk.Select(l => l.Length >= common ? l[common..] : l.TrimStart()).ToList();
            }
            chunks.Add(string.Join("\n", chunk));
        }
        return chunks;
    }
}
