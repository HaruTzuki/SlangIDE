using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Slang.IDE.Avalonia.Editor;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Avalonia.Views;

/// <summary>
/// Make a theme by changing its colours: every change shows at once in the whole IDE. Save writes a .yml file in the themes folder
/// (the same file you could write by hand); Cancel puts the saved theme back. Closes with the saved theme name, or null.
/// </summary>
public partial class ThemeBuilderWindow : Window
{
    private const string SampleCode = """
        // Adds two numbers
        fn add(a:int, b:int):int {
            return a + b;
        }

        fn main() {
            total = add(2, 3);
            message = "total";
            printer(total);
        }
        """;

    private readonly List<ThemeColorRow> _rows = new();
    private bool _saved;
    private bool _loading;

    public ThemeBuilderWindow() : this(null)
    {
    }

    /// <param name="startFrom">The theme to start from: a built-in name or a theme file name. Null: the one in use.</param>
    public ThemeBuilderWindow(string? startFrom)
    {
        InitializeComponent();

        Sample.Document = new AvaloniaEdit.Document.TextDocument(SampleCode);
        Sample.FontFamily = EditorSettings.FontFamily;
        Sample.FontSize = EditorSettings.BaseFontSize;
        Sample.SyntaxHighlighting = SlangHighlighting.Definition;
        Sample.TextArea.TextView.CurrentLineBackground = ThemeService.CurrentLine;
        Sample.LineNumbersForeground = ThemeService.LineNumbers;
        Action rebuild = () => Sample.SyntaxHighlighting = SlangHighlighting.Definition;
        ThemeService.Changed += rebuild;

        BaseBox.ItemsSource = ThemeService.Names.Where(n => n != ThemePalette.System).ToList();
        BaseBox.SelectedItem = startFrom is not null && ThemeService.Names.Contains(startFrom) && startFrom != ThemePalette.System
            ? startFrom
            : (ThemeService.Current.IsDark ? ThemePalette.Dark : ThemePalette.Light);
        BaseBox.SelectionChanged += (_, _) => LoadBase();
        DarkBox.IsCheckedChanged += (_, _) => Changed();
        NameBox.TextChanged += (_, _) => ShowMessage(null);
        LoadBase();

        Closed += (_, _) =>
        {
            ThemeService.Changed -= rebuild;
            if (!_saved)
            {
                ThemeService.EndPreview();
            }
        };
    }

    // Starts again from a theme: its colours fill the list. A custom theme also gives its name (editing it).
    private void LoadBase()
    {
        if (BaseBox.SelectedItem is not string name)
        {
            return;
        }

        var palette = ThemeService.Find(name) ?? ThemePalette.LightPalette;
        Show(palette);
        if (name is not (ThemePalette.Light or ThemePalette.Dark))
        {
            NameBox.Text = name;
        }
    }

    private void Show(ThemePalette palette)
    {
        _loading = true;
        foreach (var row in _rows)
        {
            row.Edited -= Changed;
        }

        _rows.Clear();
        foreach (var (key, value) in palette.Colors)
        {
            var row = new ThemeColorRow(key, key.StartsWith("syntax", StringComparison.Ordinal) ? "syntax" : "colors", value);
            row.Edited += Changed;
            _rows.Add(row);
        }

        Rows.ItemsSource = _rows;
        DarkBox.IsChecked = palette.IsDark;
        _loading = false;
        Changed();
    }

    // The theme as it is in the list now; null while one of the colours is not a colour yet.
    private ThemePalette? Build()
    {
        if (_rows.Any(r => r.Value is null))
        {
            return null;
        }

        return new ThemePalette(NameBox.Text?.Trim() ?? string.Empty, DarkBox.IsChecked == true, _rows.ToDictionary(r => r.Key, r => r.Value!));
    }

    private void Changed()
    {
        if (_loading)
        {
            return;
        }

        var palette = Build();
        if (palette is null)
        {
            return;
        }

        ThemeService.Preview(palette);
        Warnings.Text = string.Join("\n", ThemeCheck.Warnings(palette.Colors));
    }

    private void ShowMessage(string? text)
    {
        Message.Text = text;
        Message.IsVisible = !string.IsNullOrEmpty(text);
    }

    // The theme ready to be written, or null (and a message) when something is wrong.
    private ThemePalette? Validated()
    {
        if (ThemeFile.ValidateName(NameBox.Text) is { } nameError)
        {
            ShowMessage(nameError);
            return null;
        }

        var palette = Build();
        if (palette is null)
        {
            ShowMessage("Fix the colours that are marked in red: use a colour like #1a1b26.");
        }

        return palette;
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        if (Validated() is not { } palette)
        {
            return;
        }

        var path = Path.Combine(ThemeService.Folder, ThemeFile.FileNameFor(palette.Name));
        try
        {
            // Another theme file with this name (a different file) would make two themes with one name.
            var holder = File.Exists(path) ? ThemeFile.Parse(File.ReadAllText(path), string.Empty).Palette?.Name : null;
            if ((File.Exists(path) && !string.Equals(holder, palette.Name, StringComparison.OrdinalIgnoreCase))
                || (holder is null && ThemeService.Find(palette.Name) is not null))
            {
                ShowMessage($"There is already a file or theme named \"{palette.Name}\". Choose another name.");
                return;
            }

            Directory.CreateDirectory(ThemeService.Folder);
            var temp = path + ".tmp";
            File.WriteAllText(temp, ThemeFile.Write(palette));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowMessage($"Could not save the theme: {ex.Message}");
            return;
        }

        ThemeService.Refresh();
        _saved = true;
        Close(palette.Name);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);

    private async void OnExport(object? sender, RoutedEventArgs e)
    {
        if (Validated() is not { } palette)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export theme",
            SuggestedFileName = ThemeFile.FileNameFor(palette.Name),
            DefaultExtension = "yml",
            FileTypeChoices = new[] { new FilePickerFileType("Slang IDE theme") { Patterns = new[] { "*.yml" } } },
        });

        if (file?.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            File.WriteAllText(path, ThemeFile.Write(palette));
            ShowMessage(null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowMessage($"Could not export the theme: {ex.Message}");
        }
    }

    private async void OnImport(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import theme",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Slang IDE theme") { Patterns = new[] { "*.yml", "*.yaml" } } },
        });

        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            var load = ThemeFile.Parse(File.ReadAllText(path), Path.GetFileNameWithoutExtension(path));
            if (load.Palette is null)
            {
                ShowMessage(string.Join(" ", load.Problems));
                return;
            }

            // It is only loaded into the builder; Save puts it in the themes folder.
            NameBox.Text = load.Palette.Name;
            Show(load.Palette);
            ShowMessage(load.Problems.Count == 0 ? null : "Some lines were skipped: " + string.Join(" ", load.Problems));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowMessage($"Could not read the file: {ex.Message}");
        }
    }
}
