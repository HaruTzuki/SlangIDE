#nullable enable
using System.Text.RegularExpressions;

namespace Slang.IDE.Core.Diagnostics;

/// <summary>Builds the address of a pre-filled GitHub issue. The user reads it and sends it; nothing is sent by the IDE.</summary>
public static class ProblemReport
{
    public const string NewIssueUrl = "https://github.com/HaruTzuki/SlangIDE/issues/new";

    // Browsers and shells cut long addresses; stay well below the usual 8 KB.
    private const int MaxEncodedBody = 6000;

    /// <summary>Replaces the home folder, the user name and the machine name, which are private. Everything else stays.</summary>
    public static string Redact(string text, string homePath, string userName, string machineName)
    {
        foreach (var home in new[] { homePath, homePath.Replace('\\', '/'), homePath.Replace('/', '\\') }.Distinct())
        {
            if (home.Length > 0)
            {
                text = text.Replace(home, "<home>", StringComparison.OrdinalIgnoreCase);
            }
        }

        return Mask(Mask(text, userName, "<user>"), machineName, "<machine>");
    }

    // Whole words only, so a user called "a" does not damage every word.
    private static string Mask(string text, string value, string replacement)
        => value.Length == 0
            ? text
            : Regex.Replace(text, $@"(?<![A-Za-z0-9]){Regex.Escape(value)}(?![A-Za-z0-9])", replacement, RegexOptions.IgnoreCase);

    public static string BuildUrl(string appVersion, string os, string runtime, string? crashTrace, string homePath, string userName, string machineName)
    {
        var trace = string.IsNullOrWhiteSpace(crashTrace) ? null : Redact(crashTrace, homePath, userName, machineName);
        var body = Compose(appVersion, os, runtime, trace);

        // Cut the end of the trace until the whole address fits.
        while (trace is not null && Uri.EscapeDataString(body).Length > MaxEncodedBody)
        {
            trace = trace.Length <= 200 ? null : trace[..(trace.Length * 3 / 4)] + "\n...(cut)";
            body = Compose(appVersion, os, runtime, trace);
        }

        return $"{NewIssueUrl}?labels=bug&title={Uri.EscapeDataString("[BUG] ")}&body={Uri.EscapeDataString(body)}";
    }

    private static string Compose(string appVersion, string os, string runtime, string? trace)
    {
        var text = $"**What happened?**\n\n\n**Steps to reproduce**\n\n\n**Environment**\n- Slang IDE: {appVersion}\n- OS: {os}\n- Runtime: {runtime}\n";
        return trace is null ? text : text + $"\n**Crash report**\n```\n{trace}\n```\n";
    }
}
