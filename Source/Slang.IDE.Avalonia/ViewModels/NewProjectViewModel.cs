using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Core;
using Slang.IDE.Core.Projects;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class NewProjectViewModel : ViewModelBase
{
    public NewProjectViewModel()
    {
        foreach (var template in TemplateCatalog.GetAll())
        {
            Templates.Add(template);
        }

        SelectedTemplate = Templates.FirstOrDefault();
        _location = DefaultLocation();
    }

    /// <summary>Set by the window: shows the folder picker and returns the chosen folder.</summary>
    public Func<Task<string?>>? PickFolder { get; set; }

    /// <summary>Set by the window: closes the dialog, passing the created .slangproject path (or null).</summary>
    public Action<string?>? CloseRequested { get; set; }

    public ObservableCollection<Templates> Templates { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    private Templates? _selectedTemplate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationMessage), nameof(HasValidationMessage), nameof(PreviewPath))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    private string _projectName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationMessage), nameof(HasValidationMessage), nameof(PreviewPath))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    private string _location;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage), nameof(ValidationMessage))]
    private string? _createError;

    private string? Validation =>
        ProjectValidation.ValidateName(ProjectName.Trim()) is { } nameError
            ? (string.IsNullOrWhiteSpace(ProjectName) ? null : nameError)   // do not nag before the user typed anything
            : ProjectValidation.ValidateLocation(Location.Trim(), ProjectName.Trim());

    private bool IsValid =>
        ProjectValidation.ValidateName(ProjectName.Trim()) is null
        && ProjectValidation.ValidateLocation(Location.Trim(), ProjectName.Trim()) is null
        && SelectedTemplate is not null;

    public string? ValidationMessage => CreateError ?? Validation;

    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    public string PreviewPath => string.IsNullOrWhiteSpace(ProjectName) || string.IsNullOrWhiteSpace(Location)
        ? "The project will be created in a new folder named after it."
        : ProjectValidation.ProjectFilePath(Location.Trim(), ProjectName.Trim());

    partial void OnProjectNameChanged(string value) => CreateError = null;

    partial void OnLocationChanged(string value) => CreateError = null;

    [RelayCommand]
    private async Task Browse()
    {
        if (PickFolder is null)
        {
            return;
        }

        var folder = await PickFolder();
        if (!string.IsNullOrEmpty(folder))
        {
            Location = folder;
        }
    }

    [RelayCommand(CanExecute = nameof(IsValid))]
    private void Create()
    {
        var name = ProjectName.Trim();
        var location = Location.Trim();

        try
        {
            ProjectService.CreateProject(location, name, SelectedTemplate!);
            CloseRequested?.Invoke(ProjectValidation.ProjectFilePath(location, name));
        }
        catch (Exception ex)
        {
            CreateError = $"Could not create the project: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(null);

    private static string DefaultLocation()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrEmpty(documents))
        {
            documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(documents, "Slang");
    }
}
