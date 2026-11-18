using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class StatsServiceTests
{
    private readonly KeyboardLayoutService _layout = new();
    private DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Types the text with a fake clock: each character takes the given milliseconds.</summary>
    private TypingEngine Type(string target, string typed, int msPerChar = 200)
    {
        var engine = new TypingEngine(target, null, () => _now);
        foreach (char c in typed)
        {
            engine.TypeChar(c);
            _now = _now.AddMilliseconds(msPerChar);
        }
        return engine;
    }

    [Fact]
    public void Counts_attempts_and_errors_per_character()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = Type("a{b}", "a[b}"); // [ instead of {

        stats.Record(engine.Target, engine.Keystrokes);

        Assert.Equal(1, stats.Data.Chars["{"].Attempts);
        Assert.Equal(1, stats.Data.Chars["{"].Errors);
        Assert.Equal(0, stats.Data.Chars["}"].Errors);
        Assert.Equal(1, stats.Data.MixUps["{["]);
        Assert.Equal(1, stats.Data.Pairs["a{"].Errors);
    }

    [Fact]
    public void Measures_time_per_character_and_pair()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = Type("){", "){", msPerChar: 400);

        stats.Record(engine.Target, engine.Keystrokes);

        Assert.Equal(400, stats.Data.Chars["{"].AverageMs, precision: 3);
        Assert.Equal(400, stats.Data.Pairs["){"].AverageMs, precision: 3);
        Assert.Equal(0, stats.Data.Chars[")"].TimedCount); // first key of an exercise has no time
    }

    [Fact]
    public void Long_pauses_are_not_counted_as_typing_time()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = Type("ab", "ab", msPerChar: 10_000);

        stats.Record(engine.Target, engine.Keystrokes);

        Assert.Equal(0, stats.Data.Chars["b"].TimedCount);
    }

    [Fact]
    public void Corrected_characters_count_as_one_error()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = new TypingEngine("{", null, () => _now);
        engine.TypeChar('[');
        engine.Backspace();
        engine.TypeChar('{');

        stats.Record(engine.Target, engine.Keystrokes);

        Assert.Equal(1, stats.Data.Chars["{"].Attempts);
        Assert.Equal(1, stats.Data.Chars["{"].Errors);
    }

    [Fact]
    public void Categories_combine_their_characters()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = Type("a{[b", "a{]b"); // one AltGr error out of two AltGr symbols
        stats.Record(engine.Target, engine.Keystrokes);

        var altGr = stats.GetCategoryStats(_layout).Single(c => c.Category == CharCategory.AltGrSymbol);
        Assert.Equal(2, altGr.Stat.Attempts);
        Assert.Equal(50, altGr.Stat.Accuracy, precision: 3);
    }

    [Fact]
    public void Heatmap_is_split_by_level()
    {
        var stats = TestHelpers.CreateTempStats();
        var engine = Type("ä{", "äx"); // ä fine (normal level), { wrong (AltGr level), same key "AE"
        stats.Record(engine.Target, engine.Keystrokes);

        Assert.Equal(0, stats.GetHeatmap(_layout, KeyLevel.Normal)["AE"].Errors);
        Assert.Equal(1, stats.GetHeatmap(_layout, KeyLevel.AltGr)["AE"].Errors);
        Assert.False(stats.GetHeatmap(_layout, KeyLevel.Shift).ContainsKey("AE"));
    }

    [Fact]
    public void Weak_symbols_are_the_ones_with_most_errors()
    {
        var stats = TestHelpers.CreateTempStats();
        for (int i = 0; i < 6; i++)
        {
            var engine = Type("a{ b( c;", i % 2 == 0 ? "a[ b( c;" : "a{ b( c;"); // { wrong half the time
            stats.Record(engine.Target, engine.Keystrokes);
        }

        string weak = stats.GetWeakSymbols(3);
        Assert.StartsWith("{", weak);
        Assert.DoesNotContain('a', weak); // only symbols
    }

    [Fact]
    public void Stats_are_saved_and_loaded()
    {
        string folder = TestHelpers.CreateTempFolder();
        var first = new StatsService(folder);
        var engine = Type("x{", "x{");
        first.Record(engine.Target, engine.Keystrokes);

        var second = new StatsService(folder);
        Assert.Equal(1, second.Data.Chars["{"].Attempts);
        Assert.True(second.Data.Pairs.ContainsKey("x{"));
    }

    [Fact]
    public void Weak_spot_drill_contains_weak_pairs_and_is_code_like()
    {
        var generator = new ExerciseGenerator(new Random(4));
        string text = generator.CreateWeakSpotDrill("{^", new[] { "){" }, "();", lines: 3);

        Assert.Contains("){", text);
        Assert.True(ExerciseGenerator.SymbolShare(text) >= 0.5);
        Assert.All(text, c => Assert.True(new KeyboardLayoutService().TryGetKeyInfo(c, out _)));
    }

    [Fact]
    public void Keyboard_heatmap_marks_keys_with_and_without_data()
    {
        var keyboard = new ViewModels.KeyboardViewModel(_layout);
        var data = new Dictionary<string, KeyStat> { ["AE"] = new KeyStat { Attempts = 10, Errors = 2 } };

        keyboard.ShowHeatmap(data, KeyLevel.AltGr);

        var ae = keyboard.GetKey("AE");
        Assert.Equal(0.2, ae.Heat!.Value, precision: 6);
        Assert.Equal("{: 20 % Fehler · 10× getippt", ae.HeatText);
        Assert.True(keyboard.GetKey("A").IsDimmed);
    }
}
