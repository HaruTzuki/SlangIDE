namespace Slang.IDE.Avalonia;

public static class TimeText
{
    /// <summary>"just now", "5 minutes ago", "yesterday", or the date for older entries.</summary>
    public static string Ago(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;

        if (span < TimeSpan.FromMinutes(1)) return "Just now";
        if (span < TimeSpan.FromHours(1)) return Plural((int)span.TotalMinutes, "minute");
        if (span < TimeSpan.FromDays(1)) return Plural((int)span.TotalHours, "hour");
        if (span < TimeSpan.FromDays(2)) return "Yesterday";
        if (span < TimeSpan.FromDays(30)) return Plural((int)span.TotalDays, "day");

        return utc.ToLocalTime().ToString("d MMM yyyy");
    }

    private static string Plural(int n, string unit) => $"{n} {unit}{(n == 1 ? "" : "s")} ago";
}
