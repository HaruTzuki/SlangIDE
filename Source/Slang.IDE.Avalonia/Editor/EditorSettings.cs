using Avalonia.Media;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>
/// Editor look. Defaults match the WinForms settings (Cascadia Mono, 10 pt, bold);
/// they become user settings in the preferences step (#17).
/// </summary>
public static class EditorSettings
{
    public static FontFamily FontFamily { get; set; } =
        new("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");

    /// <summary>10 pt in WinForms is about 13 device independent pixels.</summary>
    public static double BaseFontSize { get; set; } = 13;

    public static FontWeight FontWeight { get; set; } = FontWeight.Bold;
    public static FontStyle FontStyle { get; set; } = FontStyle.Normal;

    public static readonly int[] ZoomSteps = { 20, 50, 70, 85, 100, 125, 150, 200, 250 };
}
