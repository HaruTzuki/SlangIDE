using SlangMiddleware;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class SourceJoinerTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("slang-join-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string Write(string name, string text)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, text);
        return path;
    }

    [Theory]
    [InlineData("x = 1; // note", "x = 1; ")]
    [InlineData("// whole line", "")]
    [InlineData("print(\"http://a\"); // c", "print(\"http://a\"); ")]
    [InlineData("a / b", "a / b")]
    public void StripComment_cuts_only_real_comments(string line, string expected)
        => Assert.Equal(expected, SourceJoiner.StripComment(line));

    [Fact]
    public void A_comment_does_not_hide_the_rest_of_the_file()
    {
        var result = SourceJoiner.Join(Write("main.slang", "fn main() {\n  1; // one\n  2;\n}\n"));
        Assert.Contains("2;", result);
        Assert.EndsWith("main();" + Environment.NewLine, result);
    }

    [Fact]
    public void Main_is_called_once_even_with_added_files()
    {
        Write("lib.slang", "fn helper() { 1; }\n");
        var result = SourceJoiner.Join(Write("main.slang", "#add \"lib\"\nfn main() { helper(); }\n"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(result, @"^main\(\);", System.Text.RegularExpressions.RegexOptions.Multiline));
        Assert.Contains("fn helper()", result);
    }

    [Fact]
    public void A_word_that_only_contains_main_is_not_a_main_function()
    {
        var result = SourceJoiner.Join(Write("main.slang", "fn domain() { 1; }\n"));
        Assert.DoesNotContain("main();", result.Replace("domain();", ""));
    }

    [Fact]
    public void Circular_add_stops()
    {
        Write("a.slang", "#add \"main\"\nfn a() { 1; }\n");
        var result = SourceJoiner.Join(Write("main.slang", "#add \"a\"\nfn main() { a(); }\n"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(result, "fn a\\(\\)"));
    }

    [Fact]
    public void Missing_added_file_gives_a_clear_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => SourceJoiner.Join(Write("main.slang", "#add \"nope\"\n")));
        Assert.Contains("nope.slang", error.Message);
    }

    [Fact]
    public void Add_without_quotes_gives_a_clear_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => SourceJoiner.Join(Write("main.slang", "#add lib\n")));
        Assert.Contains("main.slang:1", error.Message);
    }
}
