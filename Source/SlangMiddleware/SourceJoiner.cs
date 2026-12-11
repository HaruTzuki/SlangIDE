using System.Text;
using System.Text.RegularExpressions;

namespace SlangMiddleware;

/// <summary>
/// Joins main.slang and the files it pulls in with <c>#add "name"</c> into one program.
/// The Slang compiler has no comments and cannot start main() itself, so both are handled here.
/// </summary>
public static class SourceJoiner
{
    private static readonly Regex AddLine = new(@"^#add\s+""([^""]+)""", RegexOptions.Compiled);
    private static readonly Regex MainDeclaration = new(@"\bfn\s+main\s*\(", RegexOptions.Compiled);

    /// <summary>Removes a <c>//</c> comment. Slang strings are "..." without escapes, so a '//' between quotes is text.</summary>
    public static string StripComment(string line)
    {
        var inString = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"')
            {
                inString = !inString;
            }
            else if (!inString && line[i] == '/' && i + 1 < line.Length && line[i + 1] == '/')
            {
                return line[..i];
            }
        }

        return line;
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> with a message for the user when a file is missing or an #add line is wrong.</summary>
    public static string Join(string mainFile)
    {
        var sb = new StringBuilder();
        sb.AppendLine("fn printer(x:int) { x; }");

        // A file that was already added is skipped: this also ends circular #add chains.
        var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Append(sb, Path.GetFullPath(mainFile), Path.GetDirectoryName(Path.GetFullPath(mainFile))!, added);

        // The compiler cannot call main() on its own, so it is called once, after everything else.
        if (MainDeclaration.IsMatch(sb.ToString()))
        {
            sb.AppendLine("main();");
        }

        return sb.ToString();
    }

    private static void Append(StringBuilder sb, string file, string mainFolder, HashSet<string> added)
    {
        if (!added.Add(file))
        {
            return;
        }

        if (!File.Exists(file))
        {
            throw new InvalidOperationException($"The file '{file}' does not exist.");
        }

        var lineNumber = 0;
        foreach (var raw in File.ReadLines(file))
        {
            lineNumber++;
            var line = StripComment(raw);
            if (!line.StartsWith("#add", StringComparison.Ordinal))
            {
                sb.AppendLine(line);
                continue;
            }

            var match = AddLine.Match(line);
            if (!match.Success)
            {
                throw new InvalidOperationException($"{Path.GetFileName(file)}:{lineNumber}: expected #add \"file\".");
            }

            Append(sb, Path.GetFullPath(Path.Combine(mainFolder, match.Groups[1].Value + ".slang")), mainFolder, added);
        }
    }
}
