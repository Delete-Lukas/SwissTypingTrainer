using SwissTypingTrainer.Models;
using SwissTypingTrainer.Services;

namespace SwissTypingTrainer.Tests;

public class ExerciseGeneratorTests
{
    [Fact]
    public void Letter_drill_uses_only_the_given_characters()
    {
        var generator = new ExerciseGenerator(new Random(42));
        var settings = new DrillSettings { Style = "letters", Lines = 2, LineLength = 40, ReviewShare = 0.3 };

        string text = generator.CreateDrill(settings, "asdf", "jkl");

        Assert.All(text, c => Assert.Contains(c, "asdfjkl \n"));
        Assert.Equal(2, text.Split('\n').Length);
    }

    [Fact]
    public void Same_seed_gives_same_text()
    {
        var settings = new DrillSettings { Style = "symbols" };
        string a = new ExerciseGenerator(new Random(7)).CreateDrill(settings, "{}[]", "()");
        string b = new ExerciseGenerator(new Random(7)).CreateDrill(settings, "{}[]", "()");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Symbol_drill_is_mostly_symbols()
    {
        var generator = new ExerciseGenerator(new Random(1));
        var settings = new DrillSettings { Style = "symbols", Lines = 3, LineLength = 50 };
        string text = generator.CreateDrill(settings, ";:_>!?", ",.-");
        Assert.True(ExerciseGenerator.SymbolShare(text) >= 0.5);
    }

    [Fact]
    public void Capitals_drill_starts_words_with_capitals()
    {
        var generator = new ExerciseGenerator(new Random(3));
        var settings = new DrillSettings { Style = "capitals", Lines = 1, LineLength = 40 };
        string text = generator.CreateDrill(settings, "ABC", "xyz");
        Assert.All(text.Split(' '), word => Assert.True(char.IsUpper(word[0])));
    }

    [Fact]
    public void Lines_are_not_much_longer_than_requested()
    {
        var generator = new ExerciseGenerator(new Random(5));
        var settings = new DrillSettings { Style = "letters", Lines = 5, LineLength = 40 };
        foreach (string line in generator.CreateDrill(settings, "asdf", "").Split('\n'))
            Assert.InRange(line.Length, 40, 46);
    }

    [Theory]
    [InlineData("abc", 0.0)]
    [InlineData("(){}", 1.0)]
    [InlineData("a(b)", 0.5)]
    [InlineData("a b ;", 1.0 / 3)]
    public void Symbol_share_ignores_whitespace(string text, double expected)
    {
        Assert.Equal(expected, ExerciseGenerator.SymbolShare(text), precision: 6);
    }
}
