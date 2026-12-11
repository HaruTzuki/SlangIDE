using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Slang.IDE.Avalonia;
using Slang.IDE.Avalonia.ViewModels;
using Slang.IDE.Avalonia.Views;
using Slang.IDE.Cache;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Slang.IDE.Avalonia.Tests.TestApp))]

namespace Slang.IDE.Avalonia.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public class ShortcutTests
{
    private static MainWindow Open(out MainWindowViewModel vm)
    {
        CacheLocation.Configure(Path.Combine(Path.GetTempPath(), "slang-ui-tests-" + Guid.NewGuid().ToString("N")));
        new Dblite().CreateModel();

        vm = new MainWindowViewModel("Test", "test.slangproject");
        var window = new MainWindow { DataContext = vm };
        window.Show();
        // The menu shows the keys after the bindings are set.
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void Ctrl_Shift_N_runs_New_Project_without_opening_the_menu()
    {
        var window = Open(out var vm);
        var called = false;
        vm.ShowNewProjectDialog = () => { called = true; return Task.FromResult<string?>(null); };

        var cmd = Application.Current!.PlatformSettings!.HotkeyConfiguration.CommandModifiers;
        window.KeyPress(Key.N, ToRaw(cmd | KeyModifiers.Shift), PhysicalKey.N, "n");

        Assert.True(called);
    }

    [AvaloniaFact]
    public void Every_shortcut_in_the_menu_is_bound_to_a_key()
    {
        var window = Open(out _);
        var menu = window.FindControl<Menu>("MainMenu")!;

        var shown = All(menu).Where(i => i.InputGesture is not null && i.Command is not null).ToList();
        Assert.True(shown.Count >= 15, $"only {shown.Count} menu items show a key");

        // Keys the editor handles itself are shown but not bound; all others must have a window binding.
        var editorKeys = new[] { Key.Z, Key.Y, Key.X, Key.C, Key.V, Key.A };
        foreach (var item in shown.Where(i => i.InputGesture!.Key != Key.F4 && !editorKeys.Contains(i.InputGesture.Key)))
        {
            Assert.Contains(window.KeyBindings, b => b.Gesture.Equals(item.InputGesture) && ReferenceEquals(b.Command, item.Command));
        }
    }

    private static RawInputModifiers ToRaw(KeyModifiers m)
    {
        var raw = RawInputModifiers.None;
        if (m.HasFlag(KeyModifiers.Control)) raw |= RawInputModifiers.Control;
        if (m.HasFlag(KeyModifiers.Meta)) raw |= RawInputModifiers.Meta;
        if (m.HasFlag(KeyModifiers.Shift)) raw |= RawInputModifiers.Shift;
        if (m.HasFlag(KeyModifiers.Alt)) raw |= RawInputModifiers.Alt;
        return raw;
    }

    private static IEnumerable<MenuItem> All(ItemsControl parent)
    {
        foreach (var item in parent.Items.OfType<MenuItem>())
        {
            yield return item;
            foreach (var child in All(item)) yield return child;
        }
    }
}
