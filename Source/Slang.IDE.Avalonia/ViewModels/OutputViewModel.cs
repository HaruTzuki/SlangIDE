using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;

namespace Slang.IDE.Avalonia.ViewModels;

public sealed record OutputLine(string Text, IBrush Brush);

/// <summary>The output tool window. Safe to write to from any thread (e.g. a running process).</summary>
public partial class OutputViewModel : ViewModelBase
{
    // Their colour follows the theme and changes in place, so lines that are already shown change too.
    public static readonly IBrush DefaultBrush = new SolidColorBrush(Color.Parse(ThemeService.Current.Colors["outputText"]));
    public static readonly IBrush SuccessBrush = new SolidColorBrush(Color.Parse(ThemeService.Current.Colors["success"]));
    public static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse(ThemeService.Current.Colors["danger"]));

    static OutputViewModel()
    {
        void Follow() => ((SolidColorBrush)DefaultBrush).Color = Color.Parse(ThemeService.Current.Colors["outputText"]);
        ThemeService.Changed += () =>
        {
            Follow();
            ((SolidColorBrush)SuccessBrush).Color = Color.Parse(ThemeService.Current.Colors["success"]);
            ((SolidColorBrush)ErrorBrush).Color = Color.Parse(ThemeService.Current.Colors["danger"]);
        };
    }

    // A program that prints in a loop must not fill the memory.
    private const int MaxLines = 10_000;

    public ObservableCollection<OutputLine> Lines { get; } = new();

    private void Add(OutputLine line)
    {
        Lines.Add(line);
        if (Lines.Count > MaxLines)
        {
            Lines.RemoveAt(0);
        }
    }

    public void WriteLine(string text, IBrush? brush = null)
    {
        var line = new OutputLine(text, brush ?? DefaultBrush);
        if (Dispatcher.UIThread.CheckAccess())
        {
            Add(line);
        }
        else
        {
            Dispatcher.UIThread.Post(() => Add(line));
        }
    }

    [RelayCommand]
    public void Clear() => Lines.Clear();
}
