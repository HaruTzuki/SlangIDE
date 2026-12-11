#nullable enable
using System.Text.RegularExpressions;

namespace Slang.IDE.Core.Themes;

/// <summary>What was found in one theme file: the theme (null when the file cannot be used) and what was wrong with it.</summary>
public sealed record ThemeLoad(ThemePalette? Palette, IReadOnlyList<string> Problems);

/// <summary>
/// Reads a theme file. It is a small part of YAML, written by hand and read by hand:
/// <code>
/// name: Tokyo Night
/// base: dark          # dark or light: colours that are not listed come from it
/// colors:
///   windowBackground: "#1a1b26"
/// syntax:
///   comment: "#565f89"
/// </code>
/// A bad line or colour is skipped and reported; the rest of the file is still used.
/// </summary>
public static class ThemeFile
{
    private static readonly Regex Hex = new("^#([0-9A-Fa-f]{3}|[0-9A-Fa-f]{6})$", RegexOptions.Compiled);

    public static ThemeLoad Parse(string text, string fallbackName)
    {
        var problems = new List<string>();
        string? name = null;
        var dark = true;
        var recognised = 0;
        string? section = null;
        var entries = new List<(int Line, string Section, string Key, string Value)>();

        var lines = text.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                problems.Add($"line {i + 1}: expected \"key: value\".");
                continue;
            }

            var key = line[..colon].Trim();
            var isName = !char.IsWhiteSpace(raw[0]) && key.Equals("name", StringComparison.OrdinalIgnoreCase);
            var value = ReadValue(line[(colon + 1)..], isName);

            if (char.IsWhiteSpace(raw[0]))
            {
                if (section is null)
                {
                    problems.Add($"line {i + 1}: \"{key}\" is not inside colors: or syntax:.");
                }
                else
                {
                    entries.Add((i + 1, section, key, value));
                }

                continue;
            }

            section = null;
            switch (key.ToLowerInvariant())
            {
                case "name":
                    name = value;
                    recognised++;
                    break;
                case "base":
                    recognised++;
                    if (value.Equals("light", StringComparison.OrdinalIgnoreCase)) dark = false;
                    else if (value.Equals("dark", StringComparison.OrdinalIgnoreCase)) dark = true;
                    else problems.Add($"line {i + 1}: base must be dark or light; dark is used.");
                    break;
                case "colors" or "syntax":
                    recognised++;
                    section = key.ToLowerInvariant();
                    break;
                default:
                    problems.Add($"line {i + 1}: unknown key \"{key}\".");
                    break;
            }
        }

        if (recognised == 0)
        {
            problems.Add("This is not a theme file (no name:, base:, colors: or syntax:).");
            return new ThemeLoad(null, problems);
        }

        name = string.IsNullOrWhiteSpace(name) ? fallbackName : name;
        if (name is ThemePalette.Light or ThemePalette.Dark or ThemePalette.System)
        {
            problems.Add($"\"{name}\" is the name of a built-in theme; choose another name.");
            return new ThemeLoad(null, problems);
        }

        var baseColors = ThemePalette.BuiltIn(dark).Colors;
        var colors = new Dictionary<string, string>(baseColors);
        foreach (var (line, entrySection, key, value) in entries)
        {
            var token = Resolve(baseColors.Keys, entrySection == "syntax" ? "syntax" + key : key);
            if (token is null)
            {
                problems.Add($"line {line}: unknown colour \"{key}\".");
            }
            else if (Normalize(value) is { } hex)
            {
                colors[token] = hex;
            }
            else
            {
                problems.Add($"line {line}: \"{value}\" is not a colour like #1a1b26; {key} keeps the {(dark ? "dark" : "light")} value.");
            }
        }

        return new ThemeLoad(new ThemePalette(name, dark, colors), problems);
    }

    /// <summary>Why this name cannot be a theme name, or null. The built-in themes cannot be replaced.</summary>
    public static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Enter a name for the theme.";
        }

        if (name != name.Trim() || name.Length > 60 || name.Any(c => c == '"' || char.IsControl(c)))
        {
            return "The name can have up to 60 characters, with no quotes, no line breaks and no space at the start or end.";
        }

        return name.Equals(ThemePalette.Light, StringComparison.OrdinalIgnoreCase)
               || name.Equals(ThemePalette.Dark, StringComparison.OrdinalIgnoreCase)
               || name.Equals(ThemePalette.System, StringComparison.OrdinalIgnoreCase)
            ? $"\"{name}\" is a built-in theme; choose another name."
            : null;
    }

    /// <summary>The file name for a theme: the name with everything that is not allowed in a file name replaced by '-'.</summary>
    public static string FileNameFor(string name)
    {
        var bad = Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '|', '?', '*', '/', '\\' }).ToHashSet();
        return new string(name.Select(c => bad.Contains(c) ? '-' : c).ToArray()).Trim(' ', '.') + ".yml";
    }

    /// <summary>The text of a theme file with every colour in it. <see cref="Parse"/> reads it back to the same colours.</summary>
    public static string Write(ThemePalette palette)
    {
        var text = new System.Text.StringBuilder();
        text.AppendLine($"name: \"{palette.Name}\"");
        text.AppendLine($"base: {(palette.IsDark ? "dark" : "light")}");
        text.AppendLine();
        text.AppendLine("colors:");
        foreach (var (key, value) in palette.Colors.Where(c => !c.Key.StartsWith("syntax", StringComparison.Ordinal)))
        {
            text.AppendLine($"  {key}: \"{value}\"");
        }

        text.AppendLine();
        text.AppendLine("syntax:");
        foreach (var (key, value) in palette.Colors.Where(c => c.Key.StartsWith("syntax", StringComparison.Ordinal)))
        {
            text.AppendLine($"  {char.ToLowerInvariant(key[6])}{key[7..]}: \"{value}\"");
        }

        return text.ToString();
    }

    // "window" means "windowBackground"; case does not matter.
    private static string? Resolve(IEnumerable<string> known, string key)
    {
        var names = known.ToList();
        return names.FirstOrDefault(n => n.Equals(key, StringComparison.OrdinalIgnoreCase))
            ?? names.FirstOrDefault(n => n.Equals(key + "Background", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"#RRGGBB" in capitals, or null. "#RGB" is accepted.</summary>
    public static string? Normalize(string value)
    {
        if (!Hex.IsMatch(value))
        {
            return null;
        }

        var digits = value[1..].ToUpperInvariant();
        return digits.Length == 3 ? "#" + string.Concat(digits.Select(c => $"{c}{c}")) : "#" + digits;
    }

    // Quoted: up to the closing quote. Not quoted: up to a space (so "#1a1b26  # comment" works); a name may contain spaces.
    private static string ReadValue(string text, bool wholeLine)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return string.Empty;
        }

        if (text[0] is '"' or '\'')
        {
            var end = text.IndexOf(text[0], 1);
            return end < 0 ? text[1..] : text[1..end];
        }

        if (wholeLine)
        {
            var comment = text.IndexOf(" #", StringComparison.Ordinal);
            return (comment < 0 ? text : text[..comment]).Trim();
        }

        var space = text.IndexOfAny(new[] { ' ', '\t' });
        return space < 0 ? text : text[..space];
    }
}
