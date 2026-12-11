using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Slang.IDE.Avalonia.Services;
using Avalonia.VisualTree;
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

    [AvaloniaFact]
    public void A_theme_file_is_listed_applied_and_reloaded_when_it_is_saved()
    {
        var folder = Path.Combine(Path.GetTempPath(), "slang-ui-themes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "mine.yml");
        File.WriteAllText(file, "name: Mine\nbase: dark\ncolors:\n  window: \"#101010\"\n");

        ThemeService.UseFolder(folder);
        Assert.Contains("Mine", ThemeService.Names);

        var window = Open();
        ThemeService.Apply(new UserSettings { Theme = "Mine" });
        Assert.Equal("#101010", Hex(window.Background));

        // Saving the file shows the new colour without any other action.
        File.WriteAllText(file, "name: Mine\nbase: dark\ncolors:\n  window: \"#202020\"\n");
        WaitFor(() => Hex(window.Background) == "#202020");

        // A broken colour is reported and the old value of the base theme is used for it.
        File.WriteAllText(file, "name: Mine\nbase: dark\ncolors:\n  window: nope\n");
        WaitFor(() => ThemeService.Problems.Count > 0);
        Assert.Equal(ThemePalette.DarkPalette.Colors["windowBackground"], Hex(window.Background));

        // The file is removed while it is in use: back to Light.
        File.Delete(file);
        WaitFor(() => !ThemeService.Names.Contains("Mine"));
        Assert.Equal(ThemePalette.LightPalette.Colors["windowBackground"], Hex(window.Background));
    }

    private static void WaitFor(Func<bool> condition)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < until)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Thread.Sleep(50);
        }

        Assert.True(condition(), "the change was not picked up");
    }

    private static string NewThemeFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "slang-ui-themes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        ThemeService.UseFolder(folder);
        return folder;
    }

    private static void Click(global::Avalonia.Controls.Window window, string content)
    {
        var button = window.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>().First(b => b.Content as string == content);
        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));
    }

    private static List<ThemeColorRow> RowsOf(ThemeBuilderWindow builder)
        => (List<ThemeColorRow>)builder.FindControl<global::Avalonia.Controls.ItemsControl>("Rows")!.ItemsSource!;

    [AvaloniaFact]
    public void The_builder_shows_a_change_at_once_and_Cancel_puts_the_saved_theme_back()
    {
        NewThemeFolder();
        ThemeService.Apply(new UserSettings { Theme = ThemePalette.Light });
        var main = Open();
        var builder = new ThemeBuilderWindow(null);
        builder.Show();

        RowsOf(builder).First(r => r.Key == "windowBackground").Hex = "#123456";
        Assert.Equal("#123456", Hex(main.Background));

        Click(builder, "Cancel");
        Assert.Equal(ThemePalette.LightPalette.Colors["windowBackground"], Hex(main.Background));
    }

    [AvaloniaFact]
    public void The_builder_saves_a_theme_file_that_can_be_chosen()
    {
        var folder = NewThemeFolder();
        var builder = new ThemeBuilderWindow(ThemePalette.Dark);
        builder.Show();
        builder.FindControl<global::Avalonia.Controls.TextBox>("NameBox")!.Text = "Sea";
        RowsOf(builder).First(r => r.Key == "accent").Hex = "#00AACC";

        Click(builder, "Save");

        var file = Path.Combine(folder, "Sea.yml");
        Assert.True(File.Exists(file));
        Assert.Equal("#00AACC", ThemeFile.Parse(File.ReadAllText(file), "x").Palette!.Colors["accent"]);
        Assert.Contains("Sea", ThemeService.Names);
    }

    [AvaloniaFact]
    public void The_builder_refuses_a_built_in_name_and_a_bad_colour()
    {
        var folder = NewThemeFolder();
        var builder = new ThemeBuilderWindow(ThemePalette.Dark);
        builder.Show();
        var name = builder.FindControl<global::Avalonia.Controls.TextBox>("NameBox")!;
        var message = builder.FindControl<global::Avalonia.Controls.TextBlock>("Message")!;

        name.Text = "Dark";
        Click(builder, "Save");
        Assert.True(message.IsVisible);

        name.Text = "Fine";
        RowsOf(builder).First(r => r.Key == "text").Hex = "nope";
        Click(builder, "Save");
        Assert.Contains("red", message.Text);
        Assert.Empty(Directory.GetFiles(folder, "*.yml").Where(f => !f.EndsWith("monokai.yml") && !f.EndsWith("tokyo-night.yml")));
    }
}
