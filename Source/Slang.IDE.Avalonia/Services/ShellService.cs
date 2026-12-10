using System.Diagnostics;

namespace Slang.IDE.Avalonia.Services;

/// <summary>Things that need the operating system's file manager.</summary>
public static class ShellService
{
    /// <summary>Shows a file (selected) or a folder in Explorer / Finder / the default Linux file manager.</summary>
    public static void RevealInFileManager(string path)
    {
        var isFile = File.Exists(path);

        if (OperatingSystem.IsWindows())
        {
            Start("explorer.exe", isFile ? $"/select,\"{path}\"" : $"\"{path}\"");
        }
        else if (OperatingSystem.IsMacOS())
        {
            Start("open", isFile ? $"-R \"{path}\"" : $"\"{path}\"");
        }
        else
        {
            // xdg-open cannot select a file, so open the folder that contains it
            var folder = isFile ? Path.GetDirectoryName(path) ?? path : path;
            Start("xdg-open", $"\"{folder}\"");
        }
    }

    private static void Start(string fileName, string arguments)
        => Process.Start(new ProcessStartInfo(fileName, arguments) { UseShellExecute = false });
}
