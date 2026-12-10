namespace Slang.IDE.Core.Projects
{
    /// <summary>
    /// Rules for a new project, valid on Windows, Linux and macOS so a project can be moved between systems.
    /// Every method returns an error message, or null when the value is fine.
    /// </summary>
    public static class ProjectValidation
    {
        private static readonly string[] ReservedNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static string ValidateName(string name) => ValidateFileName(name, "project");

        /// <summary>Rules for any file or folder name inside a project; <paramref name="what"/> is only used in the messages.</summary>
        public static string ValidateFileName(string name, string what)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return $"Enter a {what} name.";
            }

            if (name.Length > 100)
            {
                return $"The {what} name is too long (100 characters max).";
            }

            if (name == "." || name == "..")
            {
                return $"'{name}' is not a valid {what} name.";
            }

            // Windows invalid characters are checked on every OS on purpose.
            var invalid = name.IndexOfAny(Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '|', '?', '*', '/', '\\' }).ToArray());
            if (invalid >= 0)
            {
                return $"The {what} name cannot contain '{name[invalid]}'.";
            }

            if (name.EndsWith('.') || name.EndsWith(' ') || name.StartsWith(' '))
            {
                return $"The {what} name cannot start with a space or end with a space or a dot.";
            }

            if (ReservedNames.Contains(name.Split('.')[0], StringComparer.OrdinalIgnoreCase))
            {
                return $"'{name}' is a reserved name.";
            }

            return null;
        }

        public static string ValidateLocation(string location, string name)
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                return "Choose where to create the project.";
            }

            if (File.Exists(location))
            {
                return "The location is a file, not a folder.";
            }

            if (!Path.IsPathRooted(location))
            {
                return "The location must be an absolute path.";
            }

            var target = Path.Combine(location, name ?? string.Empty);
            if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
            {
                return $"A non-empty folder named '{name}' already exists in this location.";
            }

            return null;
        }

        /// <summary>Full path of the .slangproject file that CreateProject will write.</summary>
        public static string ProjectFilePath(string location, string name)
            => Path.Combine(location, name, name + ".slangproject");
    }
}
