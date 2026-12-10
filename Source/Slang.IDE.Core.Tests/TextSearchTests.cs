using Slang.IDE.Core.Search;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class TextSearchTests
{
    private static readonly SearchOptions Plain = new();

    [Fact]
    public void FindNext_Is_Case_Insensitive_By_Default_And_Honours_MatchCase()
    {
        Assert.Equal(3, TextSearch.FindNext("fn Main main", "main", Plain, 0)!.Start);
        Assert.Equal(8, TextSearch.FindNext("fn Main main", "main", new SearchOptions(MatchCase: true), 0)!.Start);
    }

    [Fact]
    public void FindNext_Wraps_Only_When_Asked()
    {
        Assert.Equal(0, TextSearch.FindNext("abc abc", "abc", Plain, 5)!.Start);
        Assert.Null(TextSearch.FindNext("abc abc", "abc", Plain, 5, wrap: false));
    }

    [Fact]
    public void WholeWord_Skips_Parts_Of_Words()
    {
        var hit = TextSearch.FindNext("printer printer_x print", "print", new SearchOptions(WholeWord: true), 0);
        Assert.Equal(18, hit!.Start);
    }

    [Fact]
    public void Plain_Mode_Treats_Special_Characters_Literally()
    {
        Assert.Equal(1, TextSearch.FindNext("a.b", ".", Plain, 0)!.Start);
        Assert.Equal(0, TextSearch.Count("axb", ".", Plain));
    }

    [Fact]
    public void FindPrevious_Finds_The_Match_Before_The_Caret_And_Wraps()
    {
        const string text = "x one x two x";
        Assert.Equal(6, TextSearch.FindPrevious(text, "x", Plain, 12)!.Start);
        Assert.Equal(12, TextSearch.FindPrevious(text, "x", Plain, 0)!.Start);
        Assert.Null(TextSearch.FindPrevious(text, "x", Plain, 0, wrap: false));
    }

    [Fact]
    public void Invalid_Regex_Throws_ArgumentException()
    {
        Assert.ThrowsAny<ArgumentException>(() => TextSearch.FindNext("a", "(", new SearchOptions(UseRegex: true), 0));
    }

    [Fact]
    public void ReplaceAll_Counts_And_Replaces()
    {
        var (text, count) = TextSearch.ReplaceAll("a1 a2 a3", "a", "b", Plain);
        Assert.Equal("b1 b2 b3", text);
        Assert.Equal(3, count);
    }

    [Fact]
    public void Regex_Replace_Supports_Groups_And_Empty_Matches_Are_Ignored()
    {
        var regex = new SearchOptions(UseRegex: true);
        Assert.Equal("3 + 1", TextSearch.ReplaceAll("1 + 3", @"(\d) \+ (\d)", "$2 + $1", regex).Text);
        Assert.Equal(0, TextSearch.Count("abc", "x*", regex));
    }

    [Fact]
    public void Hit_Builds_Its_Own_Replacement()
    {
        var hit = TextSearch.FindNext("v=42", @"(\d+)", new SearchOptions(UseRegex: true), 0)!;
        Assert.Equal("[42]", hit.ReplacementFor("[$1]"));
    }

    [Fact]
    public void Empty_Pattern_Finds_Nothing()
    {
        Assert.Null(TextSearch.FindNext("abc", "", Plain, 0));
        Assert.Equal(("abc", 0), TextSearch.ReplaceAll("abc", "", "x", Plain));
    }
}
