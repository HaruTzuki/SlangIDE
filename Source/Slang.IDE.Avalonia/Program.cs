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
        try
        {
            Services.ThemeService.UseFolder(AppInfo.ThemesFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // No theme files, only the built-in themes.
        }

        // No separate crash reporter: write the error to a file the user can attach to an issue.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => LogCrash(e.Exception);

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            LogCrash(ex);
            throw;
        }
    }

    private static void LogCrash(Exception? exception)
    {
        if (exception is not null)
        {
            Core.Diagnostics.CrashLog.Write(AppInfo.CrashFolder, AppInfo.Version, exception);
        }
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();
}
