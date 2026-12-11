#nullable enable
using Newtonsoft.Json;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Core.Settings;

/// <summary>User preferences, stored as JSON in the per-user app-data folder.</summary>
public sealed class UserSettings
{
    public const string DefaultFontFamily = "Cascadia Mono";
    public const int MinFontSize = 6;
    public const int MaxFontSize = 72;

    /// <summary>"Light", "Dark", "System" (follows the operating system) or the name of a theme file.</summary>
    public string Theme { get; set; } = ThemePalette.Light;

    public string EditorFontFamily { get; set; } = DefaultFontFamily;

    /// <summary>Size in points, like the WinForms IDE.</summary>
    public int EditorFontSize { get; set; } = 10;

    public bool EditorBold { get; set; } = true;
    public bool EditorItalic { get; set; }

    /// <summary>Full path of the Slang middleware (smc). Empty means: look next to the IDE.</summary>
    public string MiddlewarePath { get; set; } = string.Empty;

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SlangIDE", "settings.json");

    /// <summary>Loads the settings. A missing or damaged file gives the defaults.</summary>
    public static UserSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var loaded = JsonConvert.DeserializeObject<UserSettings>(File.ReadAllText(path));
                if (loaded is not null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Fall through to the defaults.
        }

        return new UserSettings();
    }

    public void Save(string path)
    {
        Normalize();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        // Write to a temp file first so a crash never leaves half a file behind.
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonConvert.SerializeObject(this, Formatting.Indented));
        File.Move(temp, path, overwrite: true);
    }

    public UserSettings Clone() => (UserSettings)MemberwiseClone();

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(EditorFontFamily))
        {
            EditorFontFamily = DefaultFontFamily;
        }

        // A name that is not Light, Dark or System is a theme file; if the file is gone the IDE uses Light.
        if (string.IsNullOrWhiteSpace(Theme))
        {
            Theme = ThemePalette.Light;
        }

        EditorFontSize = Math.Clamp(EditorFontSize, MinFontSize, MaxFontSize);
        MiddlewarePath = (MiddlewarePath ?? string.Empty).Trim();
    }
}
