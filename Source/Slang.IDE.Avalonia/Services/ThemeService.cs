using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Slang.IDE.Core.Settings;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Avalonia.Services;

/// <summary>
/// Applies the chosen theme: tells the standard controls to be light or dark, and puts every colour of the palette into the
/// application resources as "Slang{Name}Brush" (the views use them with DynamicResource, so they change at once).
/// </summary>
public static class ThemeService
{
    /// <summary>Brushes for code that cannot use DynamicResource. Their colour changes in place, so users of them update at once.</summary>
    public static SolidColorBrush Caret { get; } = new();
    public static SolidColorBrush Selection { get; } = new();
    public static SolidColorBrush CurrentLine { get; } = new();
    public static SolidColorBrush LineNumbers { get; } = new();

    /// <summary>The palette that is in use now.</summary>
    public static ThemePalette Current { get; private set; } = ThemePalette.LightPalette;

    /// <summary>Raised after the colours changed; things that were built from colours (syntax highlighting) rebuild themselves.</summary>
    public static event Action? Changed;

    private static string _choice = ThemePalette.Light;
    private static bool _watching;
    private static IReadOnlyDictionary<string, ThemePalette> _custom = new Dictionary<string, ThemePalette>();
    private static ThemePalette? _preview;
    private static string _folder = ThemeCatalog.DefaultFolder;
    private static FileSystemWatcher? _watcher;
    private static Timer? _debounce;

    /// <summary>What is wrong with the theme files (bad colours, unreadable files). Shown in Preferences.</summary>
    public static IReadOnlyList<string> Problems { get; private set; } = Array.Empty<string>();

    /// <summary>The names to choose from: the built-in ones, then the theme files.</summary>
    public static IReadOnlyList<string> Names => new[] { ThemePalette.Light, ThemePalette.Dark, ThemePalette.System }
        .Concat(_custom.Keys.OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)).ToList();

    /// <summary>Raised after the theme files were read again (a file was added, changed or removed).</summary>
    public static event Action? ThemesReloaded;

    /// <summary>
    /// Reads the theme files in <paramref name="folder"/> (creating it with the example themes the first time) and watches it:
    /// a saved change shows in the IDE at once.
    /// </summary>
    public static void UseFolder(string folder)
    {
        _folder = folder;
        ThemeCatalog.CreateWithSamples(folder);
        _watcher?.Dispose();
        Reload(folder);

        _watcher = new FileSystemWatcher(folder) { EnableRaisingEvents = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
        // An editor saves in several steps; wait until it is quiet.
        void Changed(object? s, EventArgs e)
            => (_debounce ??= new Timer(_ => Dispatcher.UIThread.Post(() => Reload(folder)))).Change(250, Timeout.Infinite);
        _watcher.Changed += Changed;
        _watcher.Created += Changed;
        _watcher.Deleted += Changed;
        _watcher.Renamed += Changed;
    }

    /// <summary>The folder of the theme files.</summary>
    public static string Folder => _folder;

    /// <summary>Reads the theme files now (after the app itself wrote one).</summary>
    public static void Refresh() => Reload(_folder);

    /// <summary>Shows a theme that is not saved (the theme builder). <see cref="Apply(UserSettings)"/> or <see cref="EndPreview"/> ends it.</summary>
    public static void Preview(ThemePalette palette)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        _preview = palette;
        app.RequestedThemeVariant = palette.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
        ApplyPalette(app);
    }

    public static void EndPreview()
    {
        if (_preview is not null && Application.Current is { } app)
        {
            Apply(app, _choice);
        }
    }

    private static void Reload(string folder)
    {
        var result = ThemeCatalog.Load(folder);
        _custom = result.Themes;
        Problems = result.Problems;
        ThemesReloaded?.Invoke();

        // The theme in use may be one of these files: show its new colours (or go back to Light when it is gone).
        if (Application.Current is { } app && _preview is null && _choice is not (ThemePalette.Light or ThemePalette.Dark or ThemePalette.System))
        {
            Apply(app, _choice);
        }
    }

    public static void Apply(UserSettings settings)
    {
        if (Application.Current is { } app)
        {
            Apply(app, settings.Theme);
        }
    }

    private static void Apply(Application app, string choice)
    {
        _preview = null;
        _choice = choice;
        app.RequestedThemeVariant = ThemeOf(_choice) switch
        {
            { } custom => custom.IsDark ? ThemeVariant.Dark : ThemeVariant.Light,
            _ when _choice == ThemePalette.Dark => ThemeVariant.Dark,
            _ when _choice == ThemePalette.System => ThemeVariant.Default,
            _ => ThemeVariant.Light,
        };

        if (!_watching)
        {
            // "System": the operating system changes while the IDE is open.
            app.ActualThemeVariantChanged += (_, _) => ApplyPalette(app);
            _watching = true;
        }

        ApplyPalette(app);
    }

    /// <summary>A built-in or custom theme by name, or null.</summary>
    public static ThemePalette? Find(string name)
        => name switch
        {
            ThemePalette.Light => ThemePalette.LightPalette,
            ThemePalette.Dark => ThemePalette.DarkPalette,
            _ => ThemeOf(name),
        };

    private static ThemePalette? ThemeOf(string name) => _custom.TryGetValue(name, out var palette) ? palette : null;

    private static void ApplyPalette(Application app)
    {
        Current = _preview ?? ThemeOf(_choice) ?? ThemePalette.BuiltIn(app.ActualThemeVariant == ThemeVariant.Dark);

        foreach (var (name, hex) in Current.Colors)
        {
            var color = Color.Parse(hex);
            var key = "Slang" + char.ToUpperInvariant(name[0]) + name[1..] + "Brush";
            if (app.Resources.TryGetValue(key, out var existing) && existing is SolidColorBrush brush)
            {
                brush.Color = color;
            }
            else
            {
                app.Resources[key] = new SolidColorBrush(color);
            }
        }

        Caret.Color = Color.Parse(Current.Colors["caret"]);
        Selection.Color = Color.Parse(Current.Colors["selection"]);
        CurrentLine.Color = Color.Parse(Current.Colors["currentLine"]);
        LineNumbers.Color = Color.Parse(Current.Colors["lineNumbers"]);
        Changed?.Invoke();
    }
}
