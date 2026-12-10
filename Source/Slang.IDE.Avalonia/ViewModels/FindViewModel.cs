using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Core.Search;

namespace Slang.IDE.Avalonia.ViewModels;

/// <summary>The find / replace bar. One instance is shared by all editor tabs, so the text survives tab changes.</summary>
public partial class FindViewModel : ViewModelBase
{
    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private bool _showReplace;

    [ObservableProperty]
    private string _findText = string.Empty;

    [ObservableProperty]
    private string _replaceText = string.Empty;

    [ObservableProperty]
    private bool _matchCase;

    [ObservableProperty]
    private bool _wholeWord;

    [ObservableProperty]
    private bool _useRegex;

    [ObservableProperty]
    private string _status = string.Empty;

    /// <summary>The editor the commands work on; set by the main window when the selected tab changes.</summary>
    public EditorTabViewModel? Tab { get; set; }

    /// <summary>Raised when the bar opens, so the view can focus the find box.</summary>
    public event Action? FocusRequested;

    private SearchOptions Options => new(MatchCase, WholeWord, UseRegex);

    public void Open(bool withReplace)
    {
        if (Tab is null)
        {
            return;
        }

        var selected = Tab.GetSelectedText();
        if (!string.IsNullOrEmpty(selected) && !selected.Contains('\n'))
        {
            FindText = selected;
        }

        ShowReplace = withReplace;
        IsOpen = true;
        Status = string.Empty;
        FocusRequested?.Invoke();
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        Tab?.RequestFocus();
    }

    partial void OnFindTextChanged(string value) => Search(forward: true, fromSelectionStart: true);
    partial void OnMatchCaseChanged(bool value) => Search(forward: true, fromSelectionStart: true);
    partial void OnWholeWordChanged(bool value) => Search(forward: true, fromSelectionStart: true);
    partial void OnUseRegexChanged(bool value) => Search(forward: true, fromSelectionStart: true);

    [RelayCommand]
    private void FindNext() => Search(forward: true, fromSelectionStart: false);

    [RelayCommand]
    private void FindPrevious() => Search(forward: false, fromSelectionStart: false);

    private void Search(bool forward, bool fromSelectionStart)
    {
        if (Tab is null || !IsOpen)
        {
            return;
        }

        if (string.IsNullOrEmpty(FindText))
        {
            Status = string.Empty;
            return;
        }

        try
        {
            var text = Tab.Document.Text;
            var hit = forward
                ? TextSearch.FindNext(text, FindText, Options, fromSelectionStart ? Tab.SelectionStart : Tab.SelectionStart + Tab.SelectionLength)
                : TextSearch.FindPrevious(text, FindText, Options, Tab.SelectionStart);

            if (hit is null)
            {
                Status = "No results";
                return;
            }

            var total = TextSearch.Count(text, FindText, Options);
            Status = total == 1 ? "1 match" : $"{total} matches";
            Tab.Select(hit.Start, hit.Length);
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            Status = "Invalid pattern";
        }
    }

    [RelayCommand]
    private void Replace()
    {
        if (Tab is null || string.IsNullOrEmpty(FindText))
        {
            return;
        }

        try
        {
            // only replace when the current selection really is a match, otherwise just move to the next one
            var current = TextSearch.FindNext(Tab.Document.Text, FindText, Options, Tab.SelectionStart, wrap: false);
            if (current is not null && current.Start == Tab.SelectionStart && current.Length == Tab.SelectionLength)
            {
                Tab.Document.Replace(current.Start, current.Length, current.ReplacementFor(ReplaceText));
            }
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            Status = "Invalid pattern";
            return;
        }

        Search(forward: true, fromSelectionStart: false);
    }

    [RelayCommand]
    private void ReplaceAll()
    {
        if (Tab is null || string.IsNullOrEmpty(FindText))
        {
            return;
        }

        try
        {
            var hits = TextSearch.FindAll(Tab.Document.Text, FindText, Options);
            if (hits.Count == 0)
            {
                Status = "No results";
                return;
            }

            // one undo step; going backwards keeps the earlier offsets valid
            using (Tab.Document.RunUpdate())
            {
                foreach (var hit in hits.Reverse())
                {
                    Tab.Document.Replace(hit.Start, hit.Length, hit.ReplacementFor(ReplaceText));
                }
            }

            Status = hits.Count == 1 ? "Replaced 1 match" : $"Replaced {hits.Count} matches";
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            Status = "Invalid pattern";
        }
    }
}
