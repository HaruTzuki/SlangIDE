using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;
using Slang.IDE.Avalonia.Views;
using Slang.IDE.Core.Settings;
using Slang.IDE.Core.Themes;
using Xunit;

namespace Slang.IDE.Avalonia.Tests;

public class ThemeTests
{
    private static MainWindow Open()
    {
        Slang.IDE.Cache.CacheLocation.Configure(Path.Combine(Path.GetTempPath(), "slang-ui-tests-" + Guid.NewGuid().ToString("N")));
        new Slang.IDE.Cache.Dblite().CreateModel();
        var window = new MainWindow { DataContext = new MainWindowViewModel("Test", "test.slangproject") };
        window.Show();
        return window;
    }

    private static string Hex(IBrush? brush) => ((SolidColorBrush)brush!).Color.ToString().ToUpperInvariant().Replace("#FF", "#");

    [AvaloniaFact]
    public void Switching_the_theme_changes_the_open_window_at_once()
    {
        var window = Open();

        ThemeService.Apply(new UserSettings { Theme = ThemePalette.Dark });
        Assert.Equal(ThemePalette.DarkPalette.Colors["windowBackground"], Hex(window.Background));

        ThemeService.Apply(new UserSettings { Theme = ThemePalette.Light });
        Assert.Equal(ThemePalette.LightPalette.Colors["windowBackground"], Hex(window.Background));
    }

    [AvaloniaFact]
    public void The_output_colours_follow_the_theme()
    {
        ThemeService.Apply(new UserSettings { Theme = ThemePalette.Dark });
        Assert.Equal(ThemePalette.DarkPalette.Colors["success"], Hex(OutputViewModel.SuccessBrush));

        ThemeService.Apply(new UserSettings { Theme = ThemePalette.Light });
        Assert.Equal(ThemePalette.LightPalette.Colors["success"], Hex(OutputViewModel.SuccessBrush));
    }

    [AvaloniaFact]
    public void System_follows_the_theme_variant_of_the_operating_system()
    {
        var app = global::Avalonia.Application.Current!;
        ThemeService.Apply(new UserSettings { Theme = ThemePalette.System });

        Assert.Equal(global::Avalonia.Styling.ThemeVariant.Default, app.RequestedThemeVariant);
        Assert.Equal(app.ActualThemeVariant == global::Avalonia.Styling.ThemeVariant.Dark, ThemeService.Current.IsDark);
    }
}
