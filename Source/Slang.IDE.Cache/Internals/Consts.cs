using Slang.IDE.Cache.Properties;

namespace Slang.IDE.Cache.Internals
{
    internal static class Consts
    {
        internal static string ConnectionString => $"Data Source={CacheLocation.Folder}/{Resources.CacheFile};Version=3;";
    }
}
