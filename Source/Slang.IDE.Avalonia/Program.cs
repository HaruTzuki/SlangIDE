using Avalonia;
using Slang.IDE.Cache;

namespace Slang.IDE.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Per-user data folder on every OS (Windows: %LocalAppData%, Linux: ~/.local/share, macOS: ~/Library/Application Support)
        CacheLocation.Configure(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SlangIDE", "cache"));

        Services.SettingsStore.Load();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();
}
