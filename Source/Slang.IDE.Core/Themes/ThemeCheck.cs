#nullable enable
namespace Slang.IDE.Core.Themes;

/// <summary>Tells the author of a theme where text will be hard to read. Only advice: nothing is blocked.</summary>
public static class ThemeCheck
{
    private static readonly (string Text, string Background, double Minimum)[] Pairs =
    {
        ("text", "windowBackground", 4.5),
        ("text", "panelBackground", 4.5),
        ("text", "editorBackground", 4.5),
        ("mutedText", "panelBackground", 3),
        ("outputText", "outputBackground", 4.5),
        ("success", "outputBackground", 3),
        ("danger", "outputBackground", 3),
        ("syntaxComment", "editorBackground", 3),
        ("syntaxString", "editorBackground", 3),
        ("syntaxNumber", "editorBackground", 3),
        ("syntaxKeyword", "editorBackground", 3),
        ("syntaxFunction", "editorBackground", 3),
        ("syntaxIdentifier", "editorBackground", 3),
        ("syntaxOperator", "editorBackground", 3),
    };

    public static IReadOnlyList<string> Warnings(IReadOnlyDictionary<string, string> colors)
    {
        var warnings = new List<string>();
        foreach (var (text, background, minimum) in Pairs)
        {
            if (colors.TryGetValue(text, out var a) && colors.TryGetValue(background, out var b))
            {
                var ratio = ThemePalette.Contrast(a, b);
                if (ratio < minimum)
                {
                    warnings.Add($"{text} on {background} is hard to read (contrast {ratio:0.0}, better is {minimum:0.#} or more).");
                }
            }
        }

        if (colors.TryGetValue("accent", out var accent) && ThemePalette.Contrast("#FFFFFF", accent) < 3.5)
        {
            warnings.Add($"White text on accent is hard to read (contrast {ThemePalette.Contrast("#FFFFFF", accent):0.0}, better is 3.5 or more).");
        }

        return warnings;
    }
}
