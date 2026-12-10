using Slang.IDE.Core.Diagnostics;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class CrashLogTests
{
    [Fact]
    public void Writes_Version_And_Exception_Into_A_New_Folder()
    {
        var dir = Path.Combine(Path.GetTempPath(), "slangcrash-" + Guid.NewGuid().ToString("N"), "crash");
        var path = CrashLog.Write(dir, "1.2.3", new InvalidOperationException("boom"));
        Assert.NotNull(path);
        var text = File.ReadAllText(path!);
        Assert.Contains("Slang IDE 1.2.3", text);
        Assert.Contains("InvalidOperationException: boom", text);
    }

    [Fact]
    public void Returns_Null_When_The_Folder_Cannot_Be_Created()
    {
        var file = Path.GetTempFileName();
        // A folder below an existing *file* can never be created.
        Assert.Null(CrashLog.Write(Path.Combine(file, "sub"), "1", new Exception("x")));
    }
}
