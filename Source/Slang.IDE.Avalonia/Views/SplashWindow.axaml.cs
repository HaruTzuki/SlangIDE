using Avalonia.Controls;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class SplashWindow : Window
{
    private readonly string[] _args;

    public SplashWindow() : this(Array.Empty<string>())
    {
    }

    public SplashWindow(string[] args)
    {
        _args = args;
        InitializeComponent();
        DataContext = new SplashViewModel();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        Opacity = 1;

        try
        {
            await ((SplashViewModel)DataContext!).InitializeAsync();
        }
        catch (Exception ex)
        {
            ((SplashViewModel)DataContext!).Status = $"Startup problem: {ex.Message}";
            await Task.Delay(2500);
        }

        // A project passed on the command line skips the start page (same as the WinForms IDE).
        var project = _args.FirstOrDefault(a => a.EndsWith(".slangproject", StringComparison.OrdinalIgnoreCase));
        if (project is not null && File.Exists(project))
        {
            try
            {
                AppNavigator.OpenProject(project);
                return;
            }
            catch
            {
                // fall back to the start page
            }
        }

        AppNavigator.ShowStartup();
    }
}
