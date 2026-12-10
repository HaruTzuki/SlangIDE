using Slang.IDE.Cache.Properties;

namespace Slang.IDE.Cache
{
    /// <summary>
    /// Where the cache database lives. Defaults to the relative "cache" folder (legacy behaviour);
    /// an application can call <see cref="Configure"/> once at startup, before any query is executed.
    /// </summary>
    public static class CacheLocation
    {
        public static string Folder { get; private set; } = Resources.CacheFolder;

        public static void Configure(string folder)
        {
            Folder = folder;
        }
    }
}
