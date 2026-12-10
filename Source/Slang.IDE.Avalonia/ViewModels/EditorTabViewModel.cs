using AvaloniaEdit.Document;
using CommunityToolkit.Mvvm.ComponentModel;
using Slang.IDE.Core.Projects;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class EditorTabViewModel : ViewModelBase
{
    public EditorTabViewModel(Guid fileId, string title)
    {
        FileId = fileId;
        _title = title;
        Document = new TextDocument(File.ReadAllText(FullPath));
        Document.UndoStack.MarkAsOriginalFile();
        Document.TextChanged += (_, _) => IsDirty = !Document.UndoStack.IsOriginalFile;
        Document.UndoStack.PropertyChanged += (_, _) => IsDirty = !Document.UndoStack.IsOriginalFile;
    }

    public Guid FileId { get; }
    public TextDocument Document { get; }

    /// <summary>Resolved on demand so it stays right when a parent folder is renamed.</summary>
    public string FullPath => ProjectItems.GetFullPath(FileId);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Header))]
    private string _title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Header))]
    private bool _isDirty;

    [ObservableProperty]
    private int _line = 1;

    [ObservableProperty]
    private int _column = 1;

    [ObservableProperty]
    private int _position;

    [ObservableProperty]
    private int _zoomPercent = 100;

    /// <summary>Line to move the caret to once the editor view exists (set when a tab is opened from a bookmark).</summary>
    public int? PendingLine { get; set; }

    /// <summary>Raised to move the caret of an already visible editor.</summary>
    public event Action<int>? GoToLineRequested;

    public void GoToLine(int line)
    {
        PendingLine = line;
        GoToLineRequested?.Invoke(line);
    }

    public void StepZoom(int direction)
    {
        var steps = Editor.EditorSettings.ZoomSteps;
        var next = direction > 0 ? steps.FirstOrDefault(z => z > ZoomPercent) : steps.LastOrDefault(z => z < ZoomPercent);
        if (next != 0)
        {
            ZoomPercent = next;
        }
    }

    public string Header => IsDirty ? Title + " *" : Title;

    public void Save()
    {
        File.WriteAllText(FullPath, Document.Text);
        Document.UndoStack.MarkAsOriginalFile();
        IsDirty = false;
    }
}
