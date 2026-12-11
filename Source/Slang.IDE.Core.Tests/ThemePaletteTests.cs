using System.Text.RegularExpressions;
using Slang.IDE.Core.Settings;
using Slang.IDE.Core.Themes;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class ThemePaletteTests
{
    public static IEnumerable<object[]> Palettes => new[] { new object[] { ThemePalette.LightPalette }, new object[] { ThemePalette.DarkPalette } };

    [Fact]
    public void Light_and_Dark_name_the_same_colours()
        => Assert.Equal(ThemePalette.DarkPalette.Colors.Keys.OrderBy(k => k), ThemePalette.LightPalette.Colors.Keys.OrderBy(k => k));

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Every_colour_is_a_valid_hex_value(ThemePalette palette)
    {
        foreach (var (name, value) in palette.Colors)
        {
            Assert.True(Regex.IsMatch(value, "^#[0-9A-Fa-f]{6}$"), $"{palette.Name}.{name} = {value}");
        }
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Text_is_readable_on_the_surfaces_it_is_drawn_on(ThemePalette palette)
    {
        var c = palette.Colors;
        foreach (var surface in new[] { "windowBackground", "sidebarBackground", "panelBackground", "cardBackground", "editorBackground" })
        {
            Assert.True(ThemePalette.Contrast(c["text"], c[surface]) >= 7, $"{palette.Name}: text on {surface}");
            Assert.True(ThemePalette.Contrast(c["mutedText"], c[surface]) >= 4.5, $"{palette.Name}: mutedText on {surface}");
        }

        Assert.True(ThemePalette.Contrast(c["outputText"], c["outputBackground"]) >= 7, $"{palette.Name}: output text");
        Assert.True(ThemePalette.Contrast(c["success"], c["outputBackground"]) >= 4.5, $"{palette.Name}: output success");
        Assert.True(ThemePalette.Contrast(c["danger"], c["outputBackground"]) >= 4.5, $"{palette.Name}: output error");
        Assert.True(ThemePalette.Contrast("#FFFFFF", c["accent"]) >= 4.5 || palette.IsDark, $"{palette.Name}: white on accent");
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Code_colours_are_visible_on_the_editor(ThemePalette palette)
    {
        // 3 is the WCAG limit for large text and symbols; the dark string colour is the lowest of these.
        foreach (var name in palette.Colors.Keys.Where(k => k.StartsWith("syntax")))
        {
            Assert.True(ThemePalette.Contrast(palette.Colors[name], palette.Colors["editorBackground"]) >= 3, $"{palette.Name}.{name}");
        }
    }

    [Fact]
    public void Contrast_of_black_on_white_is_21()
        => Assert.Equal(21, ThemePalette.Contrast("#000000", "#FFFFFF"), 1);

    [Theory]
    [InlineData("Dark", "Dark")]
    [InlineData("System", "System")]
    [InlineData("Neon", "Neon")]
    [InlineData("", "Light")]
    public void A_theme_name_is_kept_and_an_empty_one_becomes_Light(string saved, string expected)
    {
        var settings = new UserSettings { Theme = saved };
        settings.Normalize();
        Assert.Equal(expected, settings.Theme);
    }

    [Fact]
    public void New_users_start_with_Light() => Assert.Equal("Light", new UserSettings().Theme);
}
