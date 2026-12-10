using AvaloniaEdit.Document;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>
/// A set of marked lines (bookmarks or breakpoints). The marks are anchored in the document,
/// so they move with the text when lines are inserted or removed above them.
/// </summary>
public sealed class LineMarkers
{
    private readonly TextDocument _document;
    private readonly List<TextAnchor> _anchors = new();

    public LineMarkers(TextDocument document) => _document = document;

    /// <summary>Raised when a mark is added or removed.</summary>
    public event Action? Changed;

    /// <summary>1 based line numbers, ascending.</summary>
    public IReadOnlyList<int> Lines
    {
        get
        {
            _anchors.RemoveAll(a => a.IsDeleted);
            return _anchors
                .Select(a => _document.GetLineByOffset(a.Offset).LineNumber)
                .Distinct()
                .OrderBy(l => l)
                .ToList();
        }
    }

    public bool Contains(int line) => Lines.Contains(line);

    public void Toggle(int line)
    {
        if (!Remove(line))
        {
            Add(line);
        }

        Changed?.Invoke();
    }

    public void Set(IEnumerable<int> lines)
    {
        _anchors.Clear();
        foreach (var line in lines.Where(l => l >= 1 && l <= _document.LineCount))
        {
            AddAnchor(line);
        }
    }

    public void Clear()
    {
        if (_anchors.Count == 0)
        {
            return;
        }

        _anchors.Clear();
        Changed?.Invoke();
    }

    /// <summary>The next marked line after <paramref name="line"/>, wrapping around; null when there is none.</summary>
    public int? Next(int line)
    {
        var lines = Lines;
        return lines.Count == 0 ? null : lines.FirstOrDefault(l => l > line, lines[0]);
    }

    public int? Previous(int line)
    {
        var lines = Lines;
        return lines.Count == 0 ? null : lines.LastOrDefault(l => l < line, lines[^1]);
    }

    private void Add(int line)
    {
        if (line >= 1 && line <= _document.LineCount)
        {
            AddAnchor(line);
        }
    }

    private void AddAnchor(int line)
    {
        var anchor = _document.CreateAnchor(_document.GetLineByNumber(line).Offset);
        anchor.MovementType = AnchorMovementType.AfterInsertion;
        _anchors.Add(anchor);
    }

    private bool Remove(int line)
    {
        var found = _anchors.RemoveAll(a => !a.IsDeleted && _document.GetLineByOffset(a.Offset).LineNumber == line);
        return found > 0;
    }
}
