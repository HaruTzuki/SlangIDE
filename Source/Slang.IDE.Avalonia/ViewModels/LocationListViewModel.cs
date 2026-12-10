using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Slang.IDE.Avalonia.ViewModels;

/// <summary>A bookmark or breakpoint: a line in a project file.</summary>
public sealed record CodeLocation(string Name, string File, int Line, Guid FileId);

/// <summary>Backs the Bookmarks and Breakpoints tool windows. The editor fills it in a later step.</summary>
public partial class LocationListViewModel : ViewModelBase
{
    public LocationListViewModel(string emptyText) => EmptyText = emptyText;

    public string EmptyText { get; }

    public ObservableCollection<CodeLocation> Items { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    private CodeLocation? _selected;

    public bool IsEmpty => Items.Count == 0;

    /// <summary>Raised when an entry is activated (double click / Enter): open the file at the line.</summary>
    public event Action<CodeLocation>? NavigateRequested;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    public void Open()
    {
        if (Selected is { } location)
        {
            NavigateRequested?.Invoke(location);
        }
    }

    private bool CanOpen() => Selected is not null;

    public LocationListViewModel Track()
    {
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        return this;
    }
}
