using SlangMiddleware;
using SlangMiddleware.Properties;
using System.Diagnostics;

if (args.Length == 0)
{
    Console.Error.WriteLine("You must provide the path of the .slang file which has the main function");
    return 1;
}

var sourceFile = args[0];
Console.WriteLine(sourceFile);

string program;
try
{
    program = SourceJoiner.Join(sourceFile);
}
catch (Exception ex) when (ex is InvalidOperationException or IOException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

// -s shows the combined code.
if (args.Skip(1).Contains("-s"))
{
    Console.WriteLine(program);
}

// The program is run from the system temp folder; the file is removed afterwards.
// Stop kills smc before it can clean up, so files left by an earlier run are removed here.
foreach (var old in Directory.EnumerateFiles(Path.GetTempPath(), "slang-*.slang").Where(f => File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-1)))
{
    try { File.Delete(old); } catch (IOException) { }
}

var tempFile = Path.Combine(Path.GetTempPath(), $"slang-{Guid.NewGuid():N}.slang");
try
{
    File.WriteAllText(tempFile, program);
    await RunCompiler(tempFile);
}
finally
{
    File.Delete(tempFile);
}

return 0;

static async Task RunCompiler(string file)
{
    var startInfo = new ProcessStartInfo
    {
        FileName = Resources.SLANG_COMPILER_WIN,
        Arguments = file,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true,
    };

    using var process = new Process { StartInfo = startInfo };
    process.OutputDataReceived += (_, e) => { if (e.Data is not null) Console.WriteLine(e.Data); };
    process.ErrorDataReceived += (_, e) => { if (e.Data is not null) Console.Error.WriteLine(e.Data); };

    process.Start();
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    await process.WaitForExitAsync();
    // Second wait flushes the redirected output readers.
    process.WaitForExit();
}
