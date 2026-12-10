using Newtonsoft.Json;

namespace Slang.IDE.Core.Layout
{
    /// <summary>Which panels of the main window are shown and how big they are. Saved between sessions.</summary>
    public sealed class WorkspaceLayout
    {
        public bool ExplorerVisible { get; set; } = true;
        public double ExplorerWidth { get; set; } = 260;
        public bool ToolsVisible { get; set; }
        public double ToolsHeight { get; set; } = 220;

        /// <summary>Index of the selected tool tab (0 output, 1 bookmarks, 2 breakpoints).</summary>
        public int SelectedTool { get; set; }

        public const double MinSize = 120;

        /// <summary>Keeps sizes in a usable range, e.g. after a hand edited or damaged file.</summary>
        public WorkspaceLayout Sanitized()
        {
            ExplorerWidth = double.IsNaN(ExplorerWidth) ? 260 : Math.Clamp(ExplorerWidth, MinSize, 1200);
            ToolsHeight = double.IsNaN(ToolsHeight) ? 220 : Math.Clamp(ToolsHeight, MinSize, 1200);
            SelectedTool = Math.Clamp(SelectedTool, 0, 2);
            return this;
        }

        public static WorkspaceLayout Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    return (JsonConvert.DeserializeObject<WorkspaceLayout>(File.ReadAllText(path)) ?? new WorkspaceLayout()).Sanitized();
                }
            }
            catch
            {
                // a broken layout file must never stop the IDE from starting
            }

            return new WorkspaceLayout();
        }

        public void Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, JsonConvert.SerializeObject(Sanitized(), Formatting.Indented));
            }
            catch
            {
                // losing the layout is not worth an error dialog
            }
        }
    }
}
