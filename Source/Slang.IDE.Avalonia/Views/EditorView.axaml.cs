using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit.Folding;
using Slang.IDE.Avalonia.Editor;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class EditorView : UserControl
{
    private FoldingManager? _folding;
    private DispatcherTimer? _foldingTimer;
    private EditorTabViewModel? _tab;

    public EditorView()
    {
        InitializeComponent();

        var area = Editor.TextArea;
        Editor.SyntaxHighlighting = SlangHighlighting.Definition;
        ApplyFont();
        Editor.Options.HighlightCurrentLine = true;
        Editor.Options.ConvertTabsToSpaces = true;
        Editor.Options.IndentationSize = 4;
        Editor.Options.EnableHyperlinks = false;
        Editor.Options.EnableEmailHyperlinks = false;
        // These brushes change colour in place when the theme changes.
        area.Caret.CaretBrush = ThemeService.Caret;
        area.SelectionBrush = ThemeService.Selection;
        area.SelectionForeground = null;
        area.TextView.CurrentLineBackground = ThemeService.CurrentLine;
        area.TextView.CurrentLineBorder = new Pen(ThemeService.CurrentLine, 0);
        Editor.LineNumbersForeground = ThemeService.LineNumbers;

        // The syntax colours are part of the definition, so it is built again for the new colours.
        Action rebuild = () => Editor.SyntaxHighlighting = SlangHighlighting.Definition;
        AttachedToVisualTree += (_, _) => ThemeService.Changed += rebuild;
        DetachedFromVisualTree += (_, _) => ThemeService.Changed -= rebuild;

        area.Caret.PositionChanged += (_, _) => PublishCaret();
        area.SelectionChanged += (_, _) => PublishSelection();
        Editor.AddHandler(PointerWheelChangedEvent, OnWheel, handledEventsToo: false, routes: global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Editor.KeyDown += OnKeyDown;

        DataContextChanged += (_, _) => Attach();
        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => Editor.TextArea.Focus(), DispatcherPriority.Input);
    }

    private void Attach()
    {
        _tab = DataContext as EditorTabViewModel;
        if (_tab is null)
        {
            return;
        }

        // the folding manager is tied to the document, so it is installed after the document is set
        if (_folding is not null)
        {
            FoldingManager.Uninstall(_folding);
        }

        Editor.Document = _tab.Document;

        // gutter: bookmarks first, then breakpoints, then the line numbers
        Editor.TextArea.LeftMargins.Insert(0, new MarkerMargin(_tab.Bookmarks, Color.Parse(ThemeService.Current.Colors["accent"]), "Bookmark"));
        Editor.TextArea.LeftMargins.Insert(1, new MarkerMargin(_tab.Breakpoints, Color.Parse("#FF003B"), "Breakpoint"));
        _tab.SelectRequested += (start, length) =>
        {
            Editor.Select(start, length);
            Editor.TextArea.Caret.BringCaretToView();
        };
        _tab.EditRequested += action =>
        {
            Editor.TextArea.Focus();
            switch (action)
            {
                case EditAction.Cut: Editor.Cut(); break;
                case EditAction.Copy: Editor.Copy(); break;
                case EditAction.Paste: Editor.Paste(); break;
                case EditAction.SelectAll: Editor.SelectAll(); break;
            }
        };
        _tab.FocusRequested += () => Dispatcher.UIThread.Post(() => Editor.TextArea.Focus());
        _tab.Find.FocusRequested += () =>
            Dispatcher.UIThread.Post(() =>
            {
                FindBox.Focus();
                FindBox.SelectAll();
            });
        _folding = FoldingManager.Install(Editor.TextArea);

        ApplyZoom();
        PublishCaret();
        UpdateFoldings();

        _tab.GoToLineRequested += MoveTo;
        if (_tab.PendingLine is { } pending)
        {
            Dispatcher.UIThread.Post(() => MoveTo(pending), DispatcherPriority.Loaded);
        }

        _tab.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditorTabViewModel.ZoomPercent))
            {
                ApplyZoom();
            }
        };

        _foldingTimer?.Stop();
        _foldingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _foldingTimer.Tick += (_, _) => UpdateFoldings();
        _tab.Document.TextChanged += (_, _) =>
        {
            _foldingTimer.Stop();
            _foldingTimer.Start();
        };
    }

    private void MoveTo(int line)
    {
        if (_tab is null)
        {
            return;
        }

        line = Math.Clamp(line, 1, _tab.Document.LineCount);
        Editor.TextArea.Caret.Line = line;
        Editor.TextArea.Caret.Column = 1;
        Editor.ScrollTo(line, 1);
        Editor.TextArea.Focus();
        _tab.PendingLine = null;
    }

    private void UpdateFoldings()
    {
        _foldingTimer?.Stop();
        if (_folding is not null && _tab is not null)
        {
            BraceFoldingStrategy.UpdateFoldings(_folding, _tab.Document);
        }
    }

    private void PublishSelection()
    {
        if (_tab is null)
        {
            return;
        }

        _tab.SelectionStart = Editor.SelectionStart;
        _tab.SelectionLength = Editor.SelectionLength;
    }

    private void PublishCaret()
    {
        if (_tab is null)
        {
            return;
        }

        var caret = Editor.TextArea.Caret;
        _tab.Line = caret.Line;
        _tab.Column = caret.Column;
        _tab.Position = caret.Offset;
    }

    private void ApplyFont()
    {
        Editor.FontFamily = EditorSettings.FontFamily;
        Editor.FontWeight = EditorSettings.FontWeight;
        Editor.FontStyle = EditorSettings.FontStyle;
        ApplyZoom();
    }

    protected override void OnAttachedToVisualTree(global::Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        EditorSettings.Changed += ApplyFont;
        ApplyFont();
    }

    protected override void OnDetachedFromVisualTree(global::Avalonia.VisualTreeAttachmentEventArgs e)
    {
        EditorSettings.Changed -= ApplyFont;
        base.OnDetachedFromVisualTree(e);
    }

    private void ApplyZoom()
    {
        if (_tab is not null)
        {
            Editor.FontSize = EditorSettings.BaseFontSize * _tab.ZoomPercent / 100.0;
        }
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_tab is null || (e.KeyModifiers & KeyModifiers.Control) == 0)
        {
            return;
        }

        _tab.StepZoom(e.Delta.Y > 0 ? 1 : -1);
        e.Handled = true;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_tab is null || (e.KeyModifiers & KeyModifiers.Control) == 0)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.OemPlus or Key.Add: _tab.StepZoom(1); e.Handled = true; break;
            case Key.OemMinus or Key.Subtract: _tab.StepZoom(-1); e.Handled = true; break;
            case Key.D0 or Key.NumPad0: _tab.ZoomPercent = 100; e.Handled = true; break;
        }
    }

    public void Undo() => Editor.Undo();
    public void Redo() => Editor.Redo();
}
