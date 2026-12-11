using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Avalonia.ViewModels;

/// <summary>One colour of the theme builder: its name, the "#RRGGBB" text the user can type, and a swatch.</summary>
public sealed partial class ThemeColorRow : ObservableObject
{
    public ThemeColorRow(string key, string group, string hex)
    {
        Key = key;
        Group = group;
        _hex = hex;
        Update(hex);
    }

    public string Key { get; }
    public string Group { get; }

    [ObservableProperty]
    private string _hex;

    [ObservableProperty]
    private IBrush _swatch = Brushes.Transparent;

    [ObservableProperty]
    private bool _isValid = true;

    /// <summary>Used by the colour picker; setting it writes the text.</summary>
    public Color Color
    {
        get => IsValid ? Color.Parse(ThemeFile.Normalize(Hex)!) : Colors.Transparent;
        set
        {
            var text = $"#{value.R:X2}{value.G:X2}{value.B:X2}";
            if (!string.Equals(Hex, text, StringComparison.OrdinalIgnoreCase))
            {
                Hex = text;
            }
        }
    }

    public event Action? Edited;

    partial void OnHexChanged(string value)
    {
        Update(value);
        OnPropertyChanged(nameof(Color));
        Edited?.Invoke();
    }

    private void Update(string value)
    {
        var normal = ThemeFile.Normalize(value.Trim());
        IsValid = normal is not null;
        if (normal is not null)
        {
            Swatch = new SolidColorBrush(Color.Parse(normal));
        }
    }

    /// <summary>The value for the theme file, or null while the text is not a colour.</summary>
    public string? Value => ThemeFile.Normalize(Hex.Trim());
}
