using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;

namespace Slang.IDE.Avalonia.ViewModels;

public sealed record OutputLine(string Text, IBrush Brush);

/// <summary>The output tool window. Safe to write to from any thread (e.g. a running process).</summary>
public partial class OutputViewModel : ViewModelBase
{
    public static readonly IBrush DefaultBrush = new SolidColorBrush(Color.Parse("#CCCCCC"));
    public static readonly IBrush SuccessBrush = new SolidColorBrush(Color.Parse("#4EC94E"));
    public static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#E5645F"));

    public ObservableCollection<OutputLine> Lines { get; } = new();

    public void WriteLine(string text, IBrush? brush = null)
    {
        var line = new OutputLine(text, brush ?? DefaultBrush);
        if (Dispatcher.UIThread.CheckAccess())
        {
            Lines.Add(line);
        }
        else
        {
            Dispatcher.UIThread.Post(() => Lines.Add(line));
        }
    }

    [RelayCommand]
    public void Clear() => Lines.Clear();
}
