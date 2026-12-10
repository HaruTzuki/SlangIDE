using IDE.Helper;
using IDE.Helper.Custom;
using IDE.Preferences;
using Slang.IDE.Cache;
using Slang.IDE.Domain.Entities.IDE;

namespace IDE.Views
{
    public partial class FrmSplashScreen : SlangIDEForm
    {
        private readonly string[] _args;

        public FrmSplashScreen(string[] args)
        {
            InitializeComponent();


            _args = args;
        }

        private async void FrmSplashScreen_Shown(object sender, EventArgs e)
        {
            await Task.Delay(5000);

            // Create Database and Tables
            var sqlite = new Dblite();
            sqlite.CreateModel();


            if (_args.Length > 0)
            {
                await OpenFromFile();
            }
            else
            {
                await OpenFromApp();
            }
        }

        private Task OpenFromFile()
        {
            ProjectService.LoadProject(_args[0]);

            var recentProjects = ProjectService.LoadRecent().ToList();

            // Match by project Id as well as path: the Id is the primary key, so a path that differs only
            // in separators/case must not be inserted again (UNIQUE constraint failed: Projects.Id).
            var projectId = Sessions.SlangProject.Id.ToString();
            var existing = recentProjects.FirstOrDefault(x => string.Equals(x.Id, projectId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Path.GetFullPath(x.Path), Path.GetFullPath(_args[0]), StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                ProjectService.UpdateRecentProject(existing);
            }
            else
            {
                var recentProject = new Project()
                {
                    Id = Sessions.SlangProject.Id.ToString(),
                    Name = Sessions.SlangProject.Name,
                    Path = _args[0],
                    IsPinned = false
                };

                ProjectService.SaveRecent(recentProject);
            }

            var form = new FrmMain();
            this.Hide();
            form.ShowDialog();
            return Task.CompletedTask;
        }

        private Task OpenFromApp()
        {
            var form = new FrmStartup();
            this.Hide();
            form.ShowDialog();
            return Task.CompletedTask;
        }
    }
}
