using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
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

    public static void Apply(UserSettings settings)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        _choice = settings.Theme;
        app.RequestedThemeVariant = _choice switch
        {
            ThemePalette.Dark => ThemeVariant.Dark,
            ThemePalette.System => ThemeVariant.Default,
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

    private static void ApplyPalette(Application app)
    {
        Current = ThemePalette.BuiltIn(app.ActualThemeVariant == ThemeVariant.Dark);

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
