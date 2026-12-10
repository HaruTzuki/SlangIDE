using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Slang.IDE.Avalonia.ViewModels;
using Slang.IDE.Avalonia.Views;
using Slang.IDE.Core;
using Window = Avalonia.Controls.Window;

namespace Slang.IDE.Avalonia.Services;

/// <summary>
/// Switches between the top level windows (splash -> start page -> main window).
/// </summary>
public static class AppNavigator
{
    private static IClassicDesktopStyleApplicationLifetime? Desktop =>
        Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;

    public static void ShowStartup()
    {
        Switch(new StartupWindow { DataContext = new StartupViewModel() });
    }

    /// <summary>Back to the start page (File > Close project).</summary>
    public static void CloseProject() => ShowStartup();

    /// <summary>Loads the project into the session and opens the main window.</summary>
    public static void OpenProject(string slangProjectPath)
    {
        ProjectService.OpenProject(slangProjectPath);
        Switch(new MainWindow { DataContext = new MainWindowViewModel(Sessions.SlangProject.Name, slangProjectPath) });
    }

    private static void Switch(Window next)
    {
        var desktop = Desktop;
        if (desktop is null)
        {
            return;
        }

        var previous = desktop.MainWindow;
        desktop.MainWindow = next;
        next.Show();
        previous?.Close();
    }
}
