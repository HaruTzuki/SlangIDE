using Newtonsoft.Json;
using Slang.IDE.Cache.Queries;
using Slang.IDE.Core.Projects;
using Slang.IDE.Domain.Entities.IDE;

namespace Slang.IDE.Core
{
    /// <summary>
    /// UI independent project operations (create / load / save / recent projects).
    /// </summary>
    public static class ProjectService
    {
        #region Project
        public static void CreateProject(string path, string name, Templates templates)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            if (!Directory.Exists(Path.Combine(path, name)))
            {
                Directory.CreateDirectory(Path.Combine(path, name));
            }

            var root = $"{name}";

            var projectFile = new SlangProject()
            {
                FilePath = $"{root}",
                FileType = Slang.IDE.Shared.Enumerations.TreeFileType.Solution,
                Id = Guid.NewGuid(),
                Name = $"{name}"
            };

            var sourceFolder = new SlangProjectFiles()
            {
                FilePath = $"{root}/src",
                FileType = Slang.IDE.Shared.Enumerations.TreeFileType.Folder,
                ParentId = projectFile.Id,
                Name = "src",
                Id = Guid.NewGuid()
            };

            var mainFile = new SlangProjectFiles()
            {
                FilePath = $"{sourceFolder.FilePath}/main.slang",
                FileType = Slang.IDE.Shared.Enumerations.TreeFileType.File,
                Name = "main.slang",
                Id = Guid.NewGuid(),
                ParentId = sourceFolder.Id
            };

            projectFile.Files.Add(sourceFolder);
            projectFile.Files.Add(mainFile);

            // Create Files And Folders
            foreach (var folders in projectFile.Files.Where(x => x.FileType == Slang.IDE.Shared.Enumerations.TreeFileType.Folder))
            {
                if (!Directory.Exists(Path.Combine(path, folders.FilePath)))
                {
                    Directory.CreateDirectory(Path.Combine(path, folders.FilePath));
                }
            }

            foreach (var files in projectFile.Files.Where(x => x.FileType == Slang.IDE.Shared.Enumerations.TreeFileType.File))
            {
                if (!File.Exists(Path.Combine(path, files.FilePath)))
                {
                    File.Create(Path.Combine(path, files.FilePath)).Close();
                }
            }

            // Write Default Code in main.slang

            using var mainSourceFile = new StreamWriter(Path.Combine(path, projectFile.Files.FirstOrDefault(x => x.Name == "main.slang")!.FilePath));
            mainSourceFile.WriteLine(templates.Code);
            mainSourceFile.Close();

            // Create Project File
            var jsonFile = JsonConvert.SerializeObject(projectFile, Formatting.Indented);
            File.WriteAllText(Path.Combine(path, projectFile.FilePath, $"{projectFile.Name}.slangproject"), jsonFile);
            Sessions.SlangProject = projectFile;
            Sessions.ProjectPath = path;

            SaveRecent(path, projectFile);
        }

        public static void UpdateProject()
        {
            var path = Path.Combine(Sessions.ProjectPath, Sessions.SlangProject.FilePath, $"{Sessions.SlangProject.Name}.slangproject");

            // Write a temp file first so a crash never leaves a half written project file.
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(Sessions.SlangProject, Formatting.Indented));
            File.Move(temp, path, overwrite: true);
        }

        public static void LoadProject(string projectPath)
        {
            if (string.IsNullOrEmpty(projectPath))
            {
                throw new ArgumentNullException(nameof(projectPath), "You must provide a path");
            }

            if (!projectPath.EndsWith(".slangproject", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("There is not Slang Project in this directory.", nameof(projectPath));
            }

            var project = JsonConvert.DeserializeObject<SlangProject>(File.ReadAllText(projectPath))
                ?? throw new InvalidOperationException("The project file is empty.");

            // The project file lives in <root>/<FilePath>/<Name>.slangproject; the root is derived from that layout.
            var root = Directory.GetParent(Directory.GetParent(Path.GetFullPath(projectPath))!.FullName)!.FullName;
            var expected = Path.GetFullPath(Path.Combine(root, project.FilePath ?? string.Empty, $"{project.Name}.slangproject"));
            if (!string.Equals(expected, Path.GetFullPath(projectPath), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The project file is not in its project folder, so its files cannot be found. Move it back or recreate the project.");
            }

            Sessions.SlangProject = project;
            Sessions.ProjectPath = root + Path.DirectorySeparatorChar;
        }

        #endregion

        #region Recent
        private static void SaveRecent(string actualPath, SlangProject slangProject)
        {
            ProjectQueriesCollection.Insert(slangProject.Id.ToString(), slangProject.Name, Path.Combine(actualPath, slangProject.FilePath, slangProject.Name + ".slangproject"));
        }

        public static void SaveRecent(Project project)
        {
            ProjectQueriesCollection.Insert(project.Id, project.Name, project.Path);
        }

        public static IEnumerable<Project> LoadRecent()
        {
            return ProjectQueriesCollection.FetchAll();
        }

        public static void UpdateRecentProject(Project project)
        {

            if (!ProjectQueriesCollection.Update(project.Id, project.Name))
                throw new ArgumentException();

        }

        public static void PinRecent(string id) => ProjectQueriesCollection.Pin(id);

        public static void RemoveRecent(string id) => ProjectQueriesCollection.Delete(id);

        /// <summary>
        /// Loads a .slangproject into <see cref="Sessions"/> and registers it in the recent projects
        /// (matching by Id or by path, so the same project is never inserted twice).
        /// </summary>
        public static void OpenProject(string slangProjectPath)
        {
            LoadProject(slangProjectPath);

            var projectId = Sessions.SlangProject.Id.ToString();
            var fullPath = Path.GetFullPath(slangProjectPath);

            var existing = LoadRecent().FirstOrDefault(x =>
                string.Equals(x.Id, projectId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Path.GetFullPath(x.Path), fullPath, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                UpdateRecentProject(existing);
                return;
            }

            SaveRecent(new Project
            {
                Id = projectId,
                Name = Sessions.SlangProject.Name,
                Path = fullPath,
                IsPinned = false
            });
        }
        #endregion
    }
}
