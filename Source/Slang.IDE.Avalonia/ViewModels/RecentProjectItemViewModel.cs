using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Domain.Entities.IDE;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class RecentProjectItemViewModel : ViewModelBase
{
    private readonly Action<RecentProjectItemViewModel> _open;
    private readonly Action<RecentProjectItemViewModel> _pin;
    private readonly Action<RecentProjectItemViewModel> _remove;

    public RecentProjectItemViewModel(Project project,
        Action<RecentProjectItemViewModel> open,
        Action<RecentProjectItemViewModel> pin,
        Action<RecentProjectItemViewModel> remove)
    {
        Id = project.Id;
        Name = project.Name;
        Path = project.Path;
        Updated = project.Updated;
        _isPinned = project.IsPinned;
        Exists = File.Exists(project.Path);
        _open = open;
        _pin = pin;
        _remove = remove;
    }

    public string Id { get; }
    public string Name { get; }
    public string Path { get; }
    public DateTime Updated { get; }
    public bool Exists { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PinToolTip))]
    private bool _isPinned;

    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[..1].ToUpperInvariant();

    public string PinToolTip => IsPinned ? "Unpin" : "Pin to top";

    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? Path;

    public string LastOpened => Exists ? TimeText.Ago(Updated) : "Not found";

    [RelayCommand]
    private void Open() => _open(this);

    [RelayCommand]
    private void TogglePin() => _pin(this);

    [RelayCommand]
    private void Remove() => _remove(this);
}
