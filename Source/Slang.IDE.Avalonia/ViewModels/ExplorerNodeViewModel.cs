using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Slang.IDE.Shared.Enumerations;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class ExplorerNodeViewModel : ViewModelBase
{
    public ExplorerNodeViewModel(Guid id, string name, TreeFileType kind, ExplorerNodeViewModel? parent)
    {
        Id = id;
        _name = name;
        Kind = kind;
        Parent = parent;
    }

    public Guid Id { get; }
    public TreeFileType Kind { get; }
    public ExplorerNodeViewModel? Parent { get; }

    public ObservableCollection<ExplorerNodeViewModel> Children { get; } = new();

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private bool _isExpanded;

    private static readonly Geometry FolderGeometry = Geometry.Parse("M2,5 L2,19 L22,19 L22,7 L12,7 L10,5 Z");
    private static readonly Geometry FileGeometry = Geometry.Parse("M5,2 L14,2 L19,7 L19,22 L5,22 Z");
    private static readonly Geometry ProjectGeometry = Geometry.Parse("M12,2 L22,8 L22,16 L12,22 L2,16 L2,8 Z");
    private static readonly IBrush FolderBrush = new SolidColorBrush(Color.Parse("#E8B04A"));
    private static readonly IBrush FileBrush = new SolidColorBrush(Color.Parse("#6CB6FF"));
    private static readonly IBrush ProjectBrush = new SolidColorBrush(Color.Parse("#F2A22C"));

    public Geometry IconData => Kind switch
    {
        TreeFileType.Solution => ProjectGeometry,
        TreeFileType.Folder => FolderGeometry,
        _ => FileGeometry
    };

    public IBrush IconBrush => Kind switch
    {
        TreeFileType.Solution => ProjectBrush,
        TreeFileType.Folder => FolderBrush,
        _ => FileBrush
    };

    public bool IsSolution => Kind == TreeFileType.Solution;
    public bool IsFolder => Kind == TreeFileType.Folder;
    public bool IsFile => Kind == TreeFileType.File;

    /// <summary>Folders first, then files, each alphabetical.</summary>
    public void InsertSorted(ExplorerNodeViewModel child)
    {
        var index = 0;
        while (index < Children.Count && Compare(Children[index], child) <= 0)
        {
            index++;
        }

        Children.Insert(index, child);
    }

    private static int Compare(ExplorerNodeViewModel a, ExplorerNodeViewModel b)
    {
        if (a.IsFolder != b.IsFolder)
        {
            return a.IsFolder ? -1 : 1;
        }

        return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
    }

    public void Resort()
    {
        var sorted = Children.OrderBy(c => c, Comparer<ExplorerNodeViewModel>.Create(Compare)).ToList();
        Children.Clear();
        foreach (var c in sorted)
        {
            Children.Add(c);
        }
    }
}
