#nullable enable
using System.Text;

namespace Slang.IDE.Core.Diagnostics;

/// <summary>Writes unhandled errors to a text file, on every OS and without a separate crash reporter program.</summary>
public static class CrashLog
{
    /// <summary>Returns the path of the written file, or null when even writing failed.</summary>
    public static string? Write(string folder, string appVersion, Exception exception, DateTime? now = null)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var time = now ?? DateTime.Now;
            var path = Path.Combine(folder, $"crash-{time:yyyyMMdd-HHmmss-fff}.txt");

            var sb = new StringBuilder();
            sb.AppendLine($"Slang IDE {appVersion}");
            sb.AppendLine($"Time: {time:O}");
            sb.AppendLine($"OS: {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");
            sb.AppendLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
            sb.AppendLine();
            sb.AppendLine(exception.ToString());

            File.WriteAllText(path, sb.ToString());
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
