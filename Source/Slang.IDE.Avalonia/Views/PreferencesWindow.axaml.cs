using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core.Settings;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Avalonia.Views;

public partial class PreferencesWindow : Window
{
    public PreferencesWindow()
    {
        InitializeComponent();

        var fonts = FontManager.Current.SystemFonts.Select(f => f.Name).Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
        var current = SettingsStore.Current;
        // Keep a saved font in the list even if it is not installed on this machine.
        if (!fonts.Contains(current.EditorFontFamily, StringComparer.OrdinalIgnoreCase))
        {
            fonts.Insert(0, current.EditorFontFamily);
        }

        FillThemes();
        FontBox.ItemsSource = fonts;
        Load(current);

        // The theme shows at once while the window is open; Cancel (or closing it) puts the saved one back.
        ThemeBox.SelectionChanged += (_, _) =>
        {
            if (ThemeBox.SelectedItem is string)
            {
                ThemeService.Apply(Read());
            }
        };
        ThemeService.ThemesReloaded += FillThemes;
        Closed += (_, _) =>
        {
            ThemeService.ThemesReloaded -= FillThemes;
            if (!_saved)
            {
                ThemeService.Apply(SettingsStore.Current);
            }
        };

        FontBox.SelectionChanged += (_, _) => UpdatePreview();
        SizeBox.ValueChanged += (_, _) => UpdatePreview();
        BoldBox.IsCheckedChanged += (_, _) => UpdatePreview();
        ItalicBox.IsCheckedChanged += (_, _) => UpdatePreview();
    }

    private bool _saved;

    // Also called when a theme file changed while this window is open.
    private void FillThemes()
    {
        var selected = ThemeBox.SelectedItem as string ?? SettingsStore.Current.Theme;
        ThemeBox.ItemsSource = ThemeService.Names;
        ThemeBox.SelectedItem = ThemeService.Names.FirstOrDefault(n => n == selected) ?? ThemePalette.Light;
        ThemeProblems.Text = string.Join("\n", ThemeService.Problems);
        ThemeProblems.IsVisible = ThemeService.Problems.Count > 0;
    }

    private async void OnThemeBuilder(object? sender, RoutedEventArgs e)
    {
        var saved = await new ThemeBuilderWindow(ThemeBox.SelectedItem as string).ShowDialog<string?>(this);
        if (saved is not null)
        {
            // The builder wrote a file: choosing it here applies it and saves it with the other preferences.
            FillThemes();
            ThemeBox.SelectedItem = saved;
        }
    }

    private void OnOpenThemes(object? sender, RoutedEventArgs e) => ShellService.RevealInFileManager(AppInfo.ThemesFolder);

    private void Load(UserSettings s)
    {
        var fonts = (IEnumerable<string>)FontBox.ItemsSource!;
        FontBox.SelectedItem = fonts.FirstOrDefault(f => string.Equals(f, s.EditorFontFamily, StringComparison.OrdinalIgnoreCase));
        ThemeBox.SelectedItem = s.Theme;
        SizeBox.Value = s.EditorFontSize;
        BoldBox.IsChecked = s.EditorBold;
        ItalicBox.IsChecked = s.EditorItalic;
        MiddlewareBox.Text = s.MiddlewarePath;
        UpdatePreview();
    }

    private UserSettings Read()
    {
        var s = SettingsStore.Current.Clone();
        s.Theme = ThemeBox.SelectedItem as string ?? ThemePalette.Light;
        s.EditorFontFamily = FontBox.SelectedItem as string ?? UserSettings.DefaultFontFamily;
        s.EditorFontSize = (int)Math.Round(SizeBox.Value ?? 10);
        s.EditorBold = BoldBox.IsChecked == true;
        s.EditorItalic = ItalicBox.IsChecked == true;
        s.MiddlewarePath = MiddlewareBox.Text ?? string.Empty;
        return s;
    }

    private void UpdatePreview()
    {
        var s = Read();
        s.Normalize();
        Preview.FontFamily = new FontFamily(s.EditorFontFamily);
        Preview.FontSize = s.EditorFontSize * 96.0 / 72.0;
        Preview.FontWeight = s.EditorBold ? FontWeight.Bold : FontWeight.Normal;
        Preview.FontStyle = s.EditorItalic ? FontStyle.Italic : FontStyle.Normal;
    }

    private void OnReset(object? sender, RoutedEventArgs e) => Load(new UserSettings { MiddlewarePath = MiddlewareBox.Text ?? string.Empty });

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        try
        {
            SettingsStore.Update(Read());
            _saved = true;
            Close(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Title = $"Preferences - could not save: {ex.Message}";
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
