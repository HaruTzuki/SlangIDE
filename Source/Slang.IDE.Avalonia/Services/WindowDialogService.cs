using Avalonia.Controls;
using Slang.IDE.Avalonia.Views;

namespace Slang.IDE.Avalonia.Services;

public sealed class WindowDialogService : IDialogService
{
    private readonly Window _owner;

    public WindowDialogService(Window owner) => _owner = owner;

    public Task<string?> PromptAsync(string title, string message, string initialText, string confirmText, Func<string, string?> validate)
        => new TextPromptWindow(title, message, initialText, confirmText, validate).ShowDialog<string?>(_owner);

    public Task<bool> ShowPreferencesAsync() => new PreferencesWindow().ShowDialog<bool>(_owner);

    public Task<bool> ConfirmAsync(string title, string message, string confirmText)
        => new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(_owner);
}
