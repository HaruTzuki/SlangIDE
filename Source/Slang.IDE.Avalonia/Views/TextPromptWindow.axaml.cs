using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Slang.IDE.Avalonia.Views;

public partial class TextPromptWindow : Window
{
    private readonly Func<string, string?> _validate = _ => null;

    public TextPromptWindow()
    {
        InitializeComponent();
    }

    public TextPromptWindow(string title, string message, string initialText, string confirmText, Func<string, string?> validate) : this()
    {
        _validate = validate;
        Title = title;
        MessageText.Text = message;
        OkButton.Content = confirmText;
        InputBox.Text = initialText;
        InputBox.TextChanged += (_, _) => Revalidate();
        Opened += (_, _) =>
        {
            InputBox.Focus();
            // select the file name without its extension, like most file managers do
            var text = initialText;
            var dot = text.LastIndexOf('.');
            InputBox.SelectionStart = 0;
            InputBox.SelectionEnd = dot > 0 ? dot : text.Length;
        };
        Revalidate(showError: false);
    }

    private void Revalidate(bool showError = true)
    {
        var error = _validate(InputBox.Text ?? string.Empty);
        OkButton.IsEnabled = error is null;
        ErrorText.Text = showError && !string.IsNullOrEmpty(InputBox.Text) ? error : null;
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (_validate(InputBox.Text ?? string.Empty) is null)
        {
            Close(InputBox.Text);
        }
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
