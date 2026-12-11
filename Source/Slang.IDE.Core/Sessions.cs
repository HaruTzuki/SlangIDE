using Slang.IDE.Core.Projects;

namespace Slang.IDE.Core
{
    public static class Sessions
    {
        public static SlangProject SlangProject { get; set; } = new SlangProject();
        public static string ProjectPath { get; set; } = string.Empty;
    }
}
