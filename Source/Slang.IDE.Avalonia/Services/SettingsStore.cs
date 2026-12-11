using Slang.IDE.Avalonia.Editor;
using Slang.IDE.Core.Settings;

namespace Slang.IDE.Avalonia.Services;

/// <summary>The one live copy of the user settings.</summary>
public static class SettingsStore
{
    public static UserSettings Current { get; private set; } = new();

    public static void Load()
    {
        Current = UserSettings.Load(AppInfo.SettingsPath);
        EditorSettings.Apply(Current);
    }

    public static void Update(UserSettings settings)
    {
        settings.Save(AppInfo.SettingsPath);
        Current = settings;
        EditorSettings.Apply(Current);
        ThemeService.Apply(Current);
    }
}
