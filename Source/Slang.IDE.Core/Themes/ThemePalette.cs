#nullable enable
using System.Globalization;

namespace Slang.IDE.Core.Themes;

/// <summary>
/// The colours of one theme, by name ("#RRGGBB"). Light and Dark are built in; every name used by the UI exists in both,
/// so a theme that lists only some colours can start from one of them.
/// </summary>
public sealed class ThemePalette
{
    public const string Light = "Light";
    public const string Dark = "Dark";
    public const string System = "System";

    public ThemePalette(string name, bool isDark, IReadOnlyDictionary<string, string> colors)
    {
        Name = name;
        IsDark = isDark;
        Colors = colors;
    }

    public string Name { get; }

    /// <summary>Tells the standard controls (text boxes, menus, ...) which of their two looks to use.</summary>
    public bool IsDark { get; }

    public IReadOnlyDictionary<string, string> Colors { get; }

    public static ThemePalette BuiltIn(bool dark) => dark ? DarkPalette : LightPalette;

    public static readonly ThemePalette DarkPalette = new(Dark, true, new Dictionary<string, string>
    {
        ["windowBackground"] = "#1B1B1D",
        ["sidebarBackground"] = "#141416",
        ["panelBackground"] = "#252526",
        ["cardBackground"] = "#242426",
        ["cardHover"] = "#2E2E31",
        ["border"] = "#34343A",
        ["editorBackground"] = "#313131",
        ["accent"] = "#1F88D9",
        ["accentHover"] = "#3A9BE8",
        ["orange"] = "#F2A22C",
        ["text"] = "#F5F5F5",
        ["mutedText"] = "#9A9AA3",
        ["danger"] = "#E5645F",
        ["dangerBackground"] = "#3A2322",
        ["hover"] = "#3A3A40",
        ["caret"] = "#F5F5F5",
        ["selection"] = "#114D9C",
        ["currentLine"] = "#3A3A3D",
        ["lineNumbers"] = "#7A7A7A",
        ["outputBackground"] = "#0C0C0C",
        ["outputText"] = "#CCCCCC",
        ["success"] = "#4EC94E",
        ["syntaxComment"] = "#40BF57",
        ["syntaxString"] = "#C16D3A",
        ["syntaxNumber"] = "#B5CEA8",
        ["syntaxKeyword"] = "#48A8EE",
        ["syntaxFunction"] = "#FFF5AC",
        ["syntaxIdentifier"] = "#9CDCFE",
        ["syntaxOperator"] = "#E0E0E0",
    });

    public static readonly ThemePalette LightPalette = new(Light, false, new Dictionary<string, string>
    {
        ["windowBackground"] = "#F3F3F5",
        ["sidebarBackground"] = "#EBEBEF",
        ["panelBackground"] = "#FFFFFF",
        ["cardBackground"] = "#FFFFFF",
        ["cardHover"] = "#F0F0F4",
        ["border"] = "#D6D6DD",
        ["editorBackground"] = "#FFFFFF",
        ["accent"] = "#1766B8",
        ["accentHover"] = "#0F55A0",
        ["orange"] = "#A85F00",
        ["text"] = "#1F1F23",
        ["mutedText"] = "#5F5F6B",
        ["danger"] = "#C0392B",
        ["dangerBackground"] = "#FBE3E1",
        ["hover"] = "#E2E2E8",
        ["caret"] = "#1F1F23",
        ["selection"] = "#B7D3F5",
        ["currentLine"] = "#F3F6FB",
        ["lineNumbers"] = "#767680",
        ["outputBackground"] = "#F7F7F9",
        ["outputText"] = "#2A2A2E",
        ["success"] = "#1E7A34",
        ["syntaxComment"] = "#2E7D32",
        ["syntaxString"] = "#B5521B",
        ["syntaxNumber"] = "#0B7A4B",
        ["syntaxKeyword"] = "#0B63C7",
        ["syntaxFunction"] = "#7A5C00",
        ["syntaxIdentifier"] = "#24506F",
        ["syntaxOperator"] = "#4A4A55",
    });

    /// <summary>WCAG contrast ratio between two "#RRGGBB" colours: 1 (none) to 21 (black on white).</summary>
    public static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int start)
        {
            var c = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }
}
