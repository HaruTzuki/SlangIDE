using Slang.IDE.Core.Themes;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class ThemeFileTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "slang-themes-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void A_good_file_changes_only_the_listed_colours()
    {
        var load = ThemeFile.Parse("name: My Theme\nbase: light\ncolors:\n  text: \"#112233\"\nsyntax:\n  comment: '#abc'  # short form\n", "file");

        Assert.Empty(load.Problems);
        Assert.Equal("My Theme", load.Palette!.Name);
        Assert.False(load.Palette.IsDark);
        Assert.Equal("#112233", load.Palette.Colors["text"]);
        Assert.Equal("#AABBCC", load.Palette.Colors["syntaxComment"]);
        Assert.Equal(ThemePalette.LightPalette.Colors["windowBackground"], load.Palette.Colors["windowBackground"]);
    }

    [Fact]
    public void Colours_without_quotes_and_short_names_work()
    {
        var load = ThemeFile.Parse("name: A\ncolors:\n  window: #101010   # comment\n  EDITOR: #202020\n", "f");

        Assert.Empty(load.Problems);
        Assert.Equal("#101010", load.Palette!.Colors["windowBackground"]);
        Assert.Equal("#202020", load.Palette.Colors["editorBackground"]);
        Assert.True(load.Palette.IsDark);   // base defaults to dark
    }

    [Fact]
    public void The_name_comes_from_the_file_when_missing()
        => Assert.Equal("my-file", ThemeFile.Parse("base: dark\n", "my-file").Palette!.Name);

    [Fact]
    public void A_bad_colour_is_reported_and_the_base_value_stays()
    {
        var load = ThemeFile.Parse("name: A\ncolors:\n  text: red\n  accent: \"#00ff00\"\n", "f");

        var problem = Assert.Single(load.Problems);
        Assert.Contains("line 3", problem);
        Assert.Equal(ThemePalette.DarkPalette.Colors["text"], load.Palette!.Colors["text"]);
        Assert.Equal("#00FF00", load.Palette.Colors["accent"]);
    }

    [Fact]
    public void Unknown_names_and_misplaced_lines_are_reported_not_fatal()
    {
        var load = ThemeFile.Parse("name: A\nfoo: 1\nstray line\n  orphan: \"#111111\"\ncolors:\n  nonsense: \"#111111\"\n  text: \"#111111\"\n", "f");

        Assert.Equal(4, load.Problems.Count);
        Assert.Equal("#111111", load.Palette!.Colors["text"]);
    }

    [Fact]
    public void A_bad_base_uses_dark()
    {
        var load = ThemeFile.Parse("name: A\nbase: blue\n", "f");
        Assert.Single(load.Problems);
        Assert.True(load.Palette!.IsDark);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello world")]
    [InlineData("just: some\nother: yaml\n")]
    public void Something_that_is_not_a_theme_gives_no_theme(string text)
    {
        var load = ThemeFile.Parse(text, "f");
        Assert.Null(load.Palette);
        Assert.NotEmpty(load.Problems);
    }

    [Fact]
    public void A_built_in_name_is_refused()
        => Assert.Null(ThemeFile.Parse("name: Dark\n", "f").Palette);

    [Fact]
    public void Windows_line_endings_work()
        => Assert.Equal("#010101", ThemeFile.Parse("name: A\r\ncolors:\r\n  text: \"#010101\"\r\n", "f").Palette!.Colors["text"]);

    [Fact]
    public void The_catalog_reads_a_folder_and_skips_what_cannot_be_used()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "a.yml"), "name: One\n");
        File.WriteAllText(Path.Combine(_dir, "b.yml"), "name: One\n");
        File.WriteAllText(Path.Combine(_dir, "c.yml"), "garbage");
        File.WriteAllText(Path.Combine(_dir, "notes.txt"), "name: Ignored\n");

        var result = ThemeCatalog.Load(_dir);

        Assert.Equal(new[] { "One" }, result.Themes.Keys);
        Assert.Equal(3, result.Problems.Count);   // the duplicate name, and two for the garbage file
        Assert.Empty(ThemeCatalog.Load(Path.Combine(_dir, "missing")).Themes);
    }

    [Fact]
    public void The_example_themes_are_copied_once_and_are_good_themes()
    {
        ThemeCatalog.CreateWithSamples(_dir);
        File.Delete(Path.Combine(_dir, "monokai.yml"));
        ThemeCatalog.CreateWithSamples(_dir);   // folder exists: nothing is copied again
        Assert.False(File.Exists(Path.Combine(_dir, "monokai.yml")));

        Directory.Delete(_dir, true);
        ThemeCatalog.CreateWithSamples(_dir);
        var result = ThemeCatalog.Load(_dir);

        Assert.Empty(result.Problems);
        Assert.Equal(new[] { "Monokai", "Tokyo Night" }, result.Themes.Keys.OrderBy(k => k));
        foreach (var palette in result.Themes.Values)
        {
            var c = palette.Colors;
            Assert.True(ThemePalette.Contrast(c["text"], c["windowBackground"]) >= 7, palette.Name + " text");
            Assert.True(ThemePalette.Contrast(c["mutedText"], c["panelBackground"]) >= 4.5, palette.Name + " muted");
            Assert.True(ThemePalette.Contrast("#FFFFFF", c["accent"]) >= 4.5, palette.Name + " accent");
            Assert.True(ThemePalette.Contrast(c["outputText"], c["outputBackground"]) >= 7, palette.Name + " output");
            foreach (var name in c.Keys.Where(k => k.StartsWith("syntax")))
            {
                Assert.True(ThemePalette.Contrast(c[name], c["editorBackground"]) >= 3, palette.Name + " " + name);
            }
        }
    }
}

public class ThemeWriteTests
{
    [Theory]
    [InlineData("Light")]
    [InlineData("dark")]
    [InlineData("")]
    [InlineData("  x")]
    [InlineData("a\"b")]
    public void Names_that_cannot_be_used_are_refused(string name) => Assert.NotNull(ThemeFile.ValidateName(name));

    [Fact]
    public void A_normal_name_is_fine() => Assert.Null(ThemeFile.ValidateName("Tokyo Night 2"));

    [Theory]
    [InlineData("Tokyo Night", "Tokyo Night.yml")]
    [InlineData("a/b:c", "a-b-c.yml")]
    public void File_names_are_safe(string name, string expected) => Assert.Equal(expected, ThemeFile.FileNameFor(name));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_written_theme_reads_back_to_the_same_colours(bool dark)
    {
        var colors = new Dictionary<string, string>(ThemePalette.BuiltIn(dark).Colors) { ["accent"] = "#123456", ["syntaxKeyword"] = "#ABCDEF" };
        var load = ThemeFile.Parse(ThemeFile.Write(new ThemePalette("My \"own\"".Replace("\"", ""), dark, colors)), "f");

        Assert.Empty(load.Problems);
        Assert.Equal(dark, load.Palette!.IsDark);
        Assert.Equal(colors, load.Palette.Colors);
    }

    [Fact]
    public void The_built_in_themes_have_no_warnings()
    {
        Assert.Empty(ThemeCheck.Warnings(ThemePalette.LightPalette.Colors));
        Assert.Empty(ThemeCheck.Warnings(ThemePalette.DarkPalette.Colors));
    }

    [Fact]
    public void Grey_text_on_grey_is_warned_about()
    {
        var colors = new Dictionary<string, string>(ThemePalette.DarkPalette.Colors) { ["text"] = "#444444" };
        Assert.Contains(ThemeCheck.Warnings(colors), w => w.StartsWith("text on windowBackground"));
    }
}
