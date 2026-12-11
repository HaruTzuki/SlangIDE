using System.Reflection;

namespace Slang.IDE.Avalonia;

public static class AppInfo
{
    public static string Version { get; } =
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.0.0";

    /// <summary>Where the window layout is kept between sessions.</summary>
    public static string LayoutPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SlangIDE", "layout.json");

    /// <summary>User preferences (roaming app-data folder).</summary>
    public static string SettingsPath => Slang.IDE.Core.Settings.UserSettings.DefaultPath;

    /// <summary>Where unhandled errors are written.</summary>
    public static string CrashFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SlangIDE", "crash");

    /// <summary>The theme files (.yml) of the user.</summary>
    public static string ThemesFolder => Slang.IDE.Core.Themes.ThemeCatalog.DefaultFolder;

    public static string Title => $"Slang IDE | ALPHA {Version}";
}
