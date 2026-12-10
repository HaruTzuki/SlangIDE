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

    public static string Title => $"Slang IDE | ALPHA {Version}";
}
