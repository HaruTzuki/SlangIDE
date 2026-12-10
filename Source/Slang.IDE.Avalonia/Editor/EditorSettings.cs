using Avalonia.Media;
using Slang.IDE.Core.Settings;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>
/// Editor look, taken from the user settings (defaults match WinForms: Cascadia Mono, 10 pt, bold).
/// Editors listen to <see cref="Changed"/> so preferences apply without a restart.
/// </summary>
public static class EditorSettings
{
    private const string Fallbacks = "Consolas, Menlo, DejaVu Sans Mono, monospace";

    public static event Action? Changed;

    public static FontFamily FontFamily { get; private set; } = new($"{UserSettings.DefaultFontFamily}, {Fallbacks}");

    /// <summary>Points to device independent pixels: 10 pt is about 13 px.</summary>
    public static double BaseFontSize { get; private set; } = 10 * 96.0 / 72.0;

    public static FontWeight FontWeight { get; private set; } = FontWeight.Bold;
    public static FontStyle FontStyle { get; private set; } = FontStyle.Normal;

    public static readonly int[] ZoomSteps = { 20, 50, 70, 85, 100, 125, 150, 200, 250 };

    public static void Apply(UserSettings settings)
    {
        FontFamily = new FontFamily($"{settings.EditorFontFamily}, {Fallbacks}");
        BaseFontSize = settings.EditorFontSize * 96.0 / 72.0;
        FontWeight = settings.EditorBold ? FontWeight.Bold : FontWeight.Normal;
        FontStyle = settings.EditorItalic ? FontStyle.Italic : FontStyle.Normal;
        Changed?.Invoke();
    }
}
