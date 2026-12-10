using AvaloniaEdit.Document;
using AvaloniaEdit.Folding;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>Folds every { ... } block that spans more than one line.</summary>
public static class BraceFoldingStrategy
{
    public static void UpdateFoldings(FoldingManager manager, TextDocument document)
    {
        var foldings = new List<NewFolding>();
        var starts = new Stack<int>();
        var text = document.Text;
        var inString = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (inString)
            {
                if (c == '\\') i++;
                else if (c == '"' || c == '\n') inString = false;
                continue;
            }

            if (c == '"') inString = true;
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n') i++;
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 1;
            }
            else if (c == '{') starts.Push(i);
            else if (c == '}' && starts.Count > 0)
            {
                var start = starts.Pop();
                if (document.GetLineByOffset(start).LineNumber != document.GetLineByOffset(i).LineNumber)
                {
                    foldings.Add(new NewFolding(start, i + 1) { Name = "{...}" });
                }
            }
        }

        foldings.Sort((a, b) => a.StartOffset.CompareTo(b.StartOffset));
        manager.UpdateFoldings(foldings, -1);
    }
}
