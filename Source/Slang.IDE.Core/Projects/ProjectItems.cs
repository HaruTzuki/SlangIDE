using Slang.IDE.Shared.Enumerations;

namespace Slang.IDE.Core.Projects
{
    /// <summary>
    /// File and folder operations on the open project (new file/folder, rename, delete).
    /// Works on <see cref="Sessions"/>; keeps the disk and the .slangproject in sync.
    /// Paths stored in the .slangproject are relative to the project root and use '/'.
    /// </summary>
    public static class ProjectItems
    {
        public const string SlangExtension = ".slang";

        public static Guid RootId => Sessions.SlangProject.Id;

        public static SlangProjectFiles Find(Guid id) => Sessions.SlangProject.Files.FirstOrDefault(f => f.Id == id);

        public static bool IsRoot(Guid id) => id == RootId;

        /// <summary>Full path on disk of the project root (id = project id) or of a file/folder.</summary>
        public static string GetFullPath(Guid id)
        {
            var relative = IsRoot(id)
                ? Sessions.SlangProject.FilePath
                : (Find(id) ?? throw new InvalidOperationException("The item does not exist in the project.")).FilePath;

            return Path.GetFullPath(Path.Combine(Sessions.ProjectPath, relative ?? string.Empty));
        }

        public static IEnumerable<SlangProjectFiles> Children(Guid parentId)
            => Sessions.SlangProject.Files.Where(f => f.ParentId == parentId);

        public static SlangProjectFiles AddFolder(Guid parentId, string name) => Add(parentId, name.Trim(), TreeFileType.Folder);

        public static SlangProjectFiles AddFile(Guid parentId, string name)
        {
            name = name.Trim();
            if (!name.EndsWith(SlangExtension, StringComparison.OrdinalIgnoreCase))
            {
                name += SlangExtension;
            }

            return Add(parentId, name, TreeFileType.File);
        }

        public static void Rename(Guid id, string newName)
        {
            if (IsRoot(id))
            {
                throw new InvalidOperationException("The project itself cannot be renamed here.");
            }

            var item = Find(id) ?? throw new InvalidOperationException("The item does not exist in the project.");
            newName = newName.Trim();

            if (item.FileType == TreeFileType.File && !newName.EndsWith(SlangExtension, StringComparison.OrdinalIgnoreCase))
            {
                newName += SlangExtension;
            }

            if (string.Equals(newName, item.Name, StringComparison.Ordinal))
            {
                return;
            }

            ThrowIfInvalid(newName, item.FileType);

            var oldFull = GetFullPath(id);
            var newFull = Path.Combine(Path.GetDirectoryName(oldFull)!, newName);
            var caseOnly = string.Equals(oldFull, newFull, StringComparison.OrdinalIgnoreCase);

            if (!caseOnly && (File.Exists(newFull) || Directory.Exists(newFull)))
            {
                throw new InvalidOperationException($"'{newName}' already exists in this folder.");
            }

            if (item.FileType == TreeFileType.Folder)
            {
                Directory.Move(oldFull, newFull);
            }
            else
            {
                File.Move(oldFull, newFull);
            }

            var oldRelative = item.FilePath;
            var parentRelative = oldRelative.Substring(0, oldRelative.Length - item.Name.Length);
            var newRelative = parentRelative + newName;

            item.Name = newName;
            item.FilePath = newRelative;

            // everything below a renamed folder keeps its place under the new folder path
            foreach (var other in Sessions.SlangProject.Files.Where(f => f.Id != id))
            {
                if (other.FilePath.StartsWith(oldRelative + "/", StringComparison.Ordinal))
                {
                    other.FilePath = newRelative + other.FilePath.Substring(oldRelative.Length);
                }
            }

            ProjectService.UpdateProject();
        }

        public static void Delete(Guid id)
        {
            if (IsRoot(id))
            {
                throw new InvalidOperationException("The project itself cannot be deleted.");
            }

            var item = Find(id) ?? throw new InvalidOperationException("The item does not exist in the project.");
            var full = GetFullPath(id);

            if (item.FileType == TreeFileType.Folder)
            {
                if (Directory.Exists(full))
                {
                    Directory.Delete(full, true);
                }
            }
            else if (File.Exists(full))
            {
                File.Delete(full);
            }

            RemoveFromSession(id);
            ProjectService.UpdateProject();
        }

        private static SlangProjectFiles Add(Guid parentId, string name, TreeFileType type)
        {
            ThrowIfInvalid(name, type);

            string parentRelative;
            if (IsRoot(parentId))
            {
                parentRelative = Sessions.SlangProject.FilePath;
            }
            else
            {
                var parent = Find(parentId) ?? throw new InvalidOperationException("The parent folder does not exist in the project.");
                if (parent.FileType != TreeFileType.Folder)
                {
                    throw new InvalidOperationException("New items can only be created inside a folder.");
                }

                parentRelative = parent.FilePath;
            }

            var full = Path.Combine(GetFullPath(parentId), name);
            if (File.Exists(full) || Directory.Exists(full))
            {
                throw new InvalidOperationException(type == TreeFileType.Folder
                    ? "There is already a folder or file with the same name in this directory."
                    : "There is already a file or folder with the same name in this directory.");
            }

            if (type == TreeFileType.Folder)
            {
                Directory.CreateDirectory(full);
            }
            else
            {
                File.Create(full).Close();
            }

            var item = new SlangProjectFiles
            {
                Id = Guid.NewGuid(),
                Name = name,
                FilePath = parentRelative + "/" + name,
                FileType = type,
                ParentId = parentId
            };

            Sessions.SlangProject.Files.Add(item);
            ProjectService.UpdateProject();
            return item;
        }

        private static void ThrowIfInvalid(string name, TreeFileType type)
        {
            var error = ProjectValidation.ValidateFileName(name, type == TreeFileType.Folder ? "folder" : "file");
            if (error != null)
            {
                throw new InvalidOperationException(error);
            }
        }

        private static void RemoveFromSession(Guid id)
        {
            foreach (var child in Children(id).ToList())
            {
                RemoveFromSession(child.Id);
            }

            var item = Find(id);
            if (item != null)
            {
                Sessions.SlangProject.Files.Remove(item);
            }
        }
    }
}
