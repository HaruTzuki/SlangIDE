#nullable enable
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Slang.IDE.Core.Execution;

/// <summary>How to start a tool: the program and the arguments that go before the user arguments.</summary>
public sealed record LaunchSpec(string FileName, IReadOnlyList<string> PrefixArguments, string WorkingDirectory);

/// <summary>Result of looking for the tools needed to run a Slang program.</summary>
public sealed record RunnerAvailability(LaunchSpec? Spec, string? Problem)
{
    public bool IsAvailable => Spec is not null;
}

/// <summary>Finds the Slang middleware (<c>smc</c>) and checks that the Slang compiler (<c>slangcli</c>) can run here.</summary>
public static class ToolLocator
{
    public const string MiddlewareEnvironmentVariable = "SLANG_SMC";

    public static string ExecutableName(string name, bool windows) => windows ? name + ".exe" : name;

    /// <summary>A path from the user settings wins, then the environment variable, then the IDE folder.</summary>
    public static RunnerAvailability Locate(string baseDirectory, string? configuredPath = null)
        => Locate(baseDirectory, RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            string.IsNullOrWhiteSpace(configuredPath) ? Environment.GetEnvironmentVariable(MiddlewareEnvironmentVariable) : configuredPath);

    public static RunnerAvailability Locate(string baseDirectory, bool windows, string? overridePath)
    {
        var spec = FindMiddleware(baseDirectory, windows, overridePath);
        if (spec is null)
        {
            return new RunnerAvailability(null,
                $"The Slang middleware ({ExecutableName("smc", windows)}) was not found next to the IDE. " +
                $"Put it in '{baseDirectory}' or set {MiddlewareEnvironmentVariable} to its path.");
        }

        // slangcli is a native Windows executable today; smc launches it by name from its own folder.
        if (!windows)
        {
            return new RunnerAvailability(null,
                "The Slang runtime (slangcli) is only available for Windows at the moment, so programs cannot be run on this platform yet.");
        }

        if (!File.Exists(Path.Combine(spec.WorkingDirectory, "slangcli.exe")))
        {
            return new RunnerAvailability(null,
                $"The Slang compiler (slangcli.exe) was not found next to the middleware in '{spec.WorkingDirectory}'.");
        }

        return new RunnerAvailability(spec, null);
    }

    private static LaunchSpec? FindMiddleware(string baseDirectory, bool windows, string? overridePath)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            candidates.Add(overridePath);
        }

        candidates.Add(Path.Combine(baseDirectory, ExecutableName("smc", windows)));
        candidates.Add(Path.Combine(baseDirectory, "smc.dll"));

        foreach (var candidate in candidates)
        {
            if (!File.Exists(candidate))
            {
                continue;
            }

            var dir = Path.GetDirectoryName(Path.GetFullPath(candidate))!;
            return candidate.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                ? new LaunchSpec("dotnet", new[] { candidate }, dir)
                : new LaunchSpec(candidate, Array.Empty<string>(), dir);
        }

        return null;
    }
}

/// <summary>Runs a tool, streams its output line by line and can stop it.</summary>
public sealed class SlangRunner
{
    private readonly LaunchSpec _spec;

    public SlangRunner(LaunchSpec spec) => _spec = spec;

    /// <summary>smc always exits with 0; the compiler reports the real result as "PROGRAM EXITED WITH CODE n".</summary>
    public static bool TryParseProgramExit(string line, out int code)
    {
        const string marker = "PROGRAM EXITED WITH CODE";
        code = 0;
        var at = line.IndexOf(marker, StringComparison.Ordinal);
        return at >= 0 && int.TryParse(line.AsSpan(at + marker.Length).Trim(), out code);
    }

    public RunHandle Start(string mainFile, Action<string, bool> onLine)
    {
        var info = new ProcessStartInfo
        {
            FileName = _spec.FileName,
            WorkingDirectory = _spec.WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in _spec.PrefixArguments)
        {
            info.ArgumentList.Add(arg);
        }

        info.ArgumentList.Add(mainFile);

        var process = new Process { StartInfo = info, EnableRaisingEvents = true };
        var started = DateTime.UtcNow;
        var reported = new int?[1];
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            if (TryParseProgramExit(e.Data, out var code))
            {
                reported[0] = code;
            }

            onLine(e.Data, false);
        };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) onLine(e.Data, true); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return new RunHandle(process, started, reported);
    }
}

public sealed class RunHandle
{
    private readonly Process _process;
    private readonly DateTime _started;
    private readonly int?[] _reported;
    private volatile bool _stopped;

    internal RunHandle(Process process, DateTime started, int?[] reported)
    {
        _process = process;
        _started = started;
        _reported = reported;
        Completion = WaitAsync();
    }

    public bool WasStopped => _stopped;

    public Task<RunResult> Completion { get; }

    /// <summary>Kills the process and everything it started (smc starts slangcli).</summary>
    public void Stop()
    {
        _stopped = true;
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Already gone, or exiting right now.
        }
    }

    private async Task<RunResult> WaitAsync()
    {
        await _process.WaitForExitAsync();
        // Second wait flushes the redirected output readers.
        _process.WaitForExit();
        var code = _process.ExitCode;
        if (code == 0 && _reported[0] is { } reportedCode)
        {
            code = reportedCode;
        }

        _process.Dispose();
        return new RunResult(code, _stopped, DateTime.UtcNow - _started);
    }
}

public sealed record RunResult(int ExitCode, bool Stopped, TimeSpan Elapsed);
