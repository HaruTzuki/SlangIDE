using Slang.IDE.Cache;

namespace Slang.IDE.Core.Tests;

/// <summary>
/// The cache database connection is a process-wide static, so every test uses one shared cache
/// location (configured once). Tests keep their projects apart with unique names.
/// </summary>
internal static class TestEnvironment
{
    private static readonly object Gate = new();
    private static string? _cacheRoot;

    public static string EnsureCache()
    {
        lock (Gate)
        {
            if (_cacheRoot is null)
            {
                _cacheRoot = Path.Combine(Path.GetTempPath(), "slang-tests-cache-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_cacheRoot);
                CacheLocation.Configure(Path.Combine(_cacheRoot, "cache"));
                new Dblite().CreateModel();
            }

            return _cacheRoot;
        }
    }
}
