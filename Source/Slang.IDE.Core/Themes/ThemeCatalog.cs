#nullable enable
using System.Reflection;

namespace Slang.IDE.Core.Themes;

/// <summary>The themes the user added: every .yml file in the themes folder.</summary>
public sealed record ThemeCatalogResult(IReadOnlyDictionary<string, ThemePalette> Themes, IReadOnlyList<string> Problems);

public static class ThemeCatalog
{
    public static string DefaultFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SlangIDE", "themes");

    /// <summary>Reads every theme file. A file that cannot be read or used is reported and skipped.</summary>
    public static ThemeCatalogResult Load(string folder)
    {
        var themes = new Dictionary<string, ThemePalette>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        if (!Directory.Exists(folder))
        {
            return new ThemeCatalogResult(themes, problems);
        }

        var files = Directory.EnumerateFiles(folder).Where(f => f.EndsWith(".yml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase));
        foreach (var file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileName(file);
            try
            {
                var load = ThemeFile.Parse(File.ReadAllText(file), Path.GetFileNameWithoutExtension(file));
                problems.AddRange(load.Problems.Select(p => $"{fileName}: {p}"));
                if (load.Palette is null)
                {
                    continue;
                }

                if (!themes.TryAdd(load.Palette.Name, load.Palette))
                {
                    problems.Add($"{fileName}: another file already has a theme named \"{load.Palette.Name}\".");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{fileName}: cannot be read ({ex.Message}).");
            }
        }

        return new ThemeCatalogResult(themes, problems);
    }

    /// <summary>The first time (no folder yet) the example themes are copied there. An existing folder is never touched.</summary>
    public static void CreateWithSamples(string folder)
    {
        if (Directory.Exists(folder))
        {
            return;
        }

        Directory.CreateDirectory(folder);
        var assembly = typeof(ThemeCatalog).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.Contains(".Themes.Samples.", StringComparison.Ordinal) && n.EndsWith(".yml", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var target = File.Create(Path.Combine(folder, resource[(resource.LastIndexOf(".Samples.", StringComparison.Ordinal) + ".Samples.".Length)..]));
            stream.CopyTo(target);
        }
    }
}
