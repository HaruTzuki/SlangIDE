using System.Runtime.InteropServices;
using Slang.IDE.Core.Execution;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class RunnerTests
{
    private static string NewDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "slangrun-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Theory]
    [InlineData(true, "smc.exe")]
    [InlineData(false, "smc")]
    public void ExecutableName_Adds_Exe_Only_On_Windows(bool windows, string expected)
        => Assert.Equal(expected, ToolLocator.ExecutableName("smc", windows));

    [Fact]
    public void Missing_Middleware_Is_Reported()
    {
        var dir = NewDir();
        var result = ToolLocator.Locate(dir, windows: true, overridePath: null);
        Assert.False(result.IsAvailable);
        Assert.Contains("smc.exe", result.Problem);
    }

    [Fact]
    public void Missing_Compiler_Is_Reported_On_Windows()
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, "smc.exe"), "");
        var result = ToolLocator.Locate(dir, windows: true, overridePath: null);
        Assert.False(result.IsAvailable);
        Assert.Contains("slangcli.exe", result.Problem);
    }

    [Fact]
    public void Windows_With_Both_Tools_Is_Available()
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, "smc.exe"), "");
        File.WriteAllText(Path.Combine(dir, "slangcli.exe"), "");
        var result = ToolLocator.Locate(dir, windows: true, overridePath: null);
        Assert.True(result.IsAvailable);
        Assert.Equal(Path.Combine(dir, "smc.exe"), result.Spec!.FileName);
    }

    [Fact]
    public void Non_Windows_Says_Runtime_Not_Available()
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, "smc"), "");
        var result = ToolLocator.Locate(dir, windows: false, overridePath: null);
        Assert.False(result.IsAvailable);
        Assert.Contains("only available for Windows", result.Problem);
    }

    [Fact]
    public void Dll_Middleware_Runs_Through_Dotnet()
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, "smc.dll"), "");
        File.WriteAllText(Path.Combine(dir, "slangcli.exe"), "");
        var result = ToolLocator.Locate(dir, windows: true, overridePath: null);
        Assert.Equal("dotnet", result.Spec!.FileName);
    }

    [Theory]
    [InlineData("PROGRAM EXITED WITH CODE 1", true, 1)]
    [InlineData("PROGRAM EXITED WITH CODE 0", true, 0)]
    [InlineData("42", false, 0)]
    public void Program_Exit_Line_Is_Parsed(string line, bool ok, int expected)
    {
        Assert.Equal(ok, SlangRunner.TryParseProgramExit(line, out var code));
        Assert.Equal(expected, code);
    }

    [Fact]
    public async Task Output_Is_Streamed_And_Exit_Code_Returned()
    {
        var lines = new List<string>();
        var spec = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? new LaunchSpec("cmd", new[] { "/c", "echo", "hello" }, Path.GetTempPath())
            : new LaunchSpec("echo", new[] { "hello" }, Path.GetTempPath());
        var runner = new SlangRunner(spec);
        var handle = runner.Start("ignored.slang", (l, _) => { lock (lines) lines.Add(l); });
        var result = await handle.Completion;
        Assert.Equal(0, result.ExitCode);
        Assert.False(result.Stopped);
        Assert.Contains(lines, l => l.Contains("hello"));
    }

    [Fact]
    public async Task Stop_Kills_A_Long_Running_Process()
    {
        var windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        var spec = windows
            ? new LaunchSpec("ping", new[] { "-n", "60", "127.0.0.1", "-w" }, Path.GetTempPath())
            : new LaunchSpec("sh", new[] { "-c", "sleep 60" }, Path.GetTempPath()); // the main file argument becomes $0
        var handle = new SlangRunner(spec).Start("1000", (_, _) => { });
        await Task.Delay(300);
        handle.Stop();
        var result = await handle.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(result.Stopped);
        Assert.True(result.Elapsed < TimeSpan.FromSeconds(20));
    }
}
