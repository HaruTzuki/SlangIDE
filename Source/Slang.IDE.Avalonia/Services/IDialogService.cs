namespace Slang.IDE.Avalonia.Services;

/// <summary>Small modal dialogs a view model can ask for without knowing about windows.</summary>
public interface IDialogService
{
    /// <summary>Asks for a text. <paramref name="validate"/> returns an error message or null. Returns null when cancelled.</summary>
    Task<string?> PromptAsync(string title, string message, string initialText, string confirmText, Func<string, string?> validate);

    /// <summary>Shows the preferences dialog. Returns true when the user saved changes.</summary>
    Task<bool> ShowPreferencesAsync();

    Task<bool> ConfirmAsync(string title, string message, string confirmText);
}
