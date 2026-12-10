using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using AvaloniaEdit.Editing;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>A narrow gutter column that draws a dot on marked lines; a click toggles the mark.</summary>
public sealed class MarkerMargin : AbstractMargin
{
    private readonly LineMarkers _markers;
    private readonly IBrush _brush;
    private readonly string _tooltip;

    public MarkerMargin(LineMarkers markers, Color color, string tooltip)
    {
        _markers = markers;
        _brush = new SolidColorBrush(color);
        _tooltip = tooltip;
        Cursor = new Cursor(StandardCursorType.Hand);
        _markers.Changed += InvalidateVisual;
    }

    protected override Size MeasureOverride(Size availableSize) => new(18, 0);

    protected override void OnTextViewChanged(AvaloniaEdit.Rendering.TextView? oldTextView, AvaloniaEdit.Rendering.TextView? newTextView)
    {
        if (oldTextView is not null)
        {
            oldTextView.VisualLinesChanged -= OnVisualLinesChanged;
        }

        base.OnTextViewChanged(oldTextView, newTextView);

        if (newTextView is not null)
        {
            newTextView.VisualLinesChanged += OnVisualLinesChanged;
        }
    }

    private void OnVisualLinesChanged(object? sender, EventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context)
    {
        var textView = TextView;
        if (textView is null || !textView.VisualLinesValid)
        {
            return;
        }

        var marked = _markers.Lines;
        foreach (var visualLine in textView.VisualLines)
        {
            if (!marked.Contains(visualLine.FirstDocumentLine.LineNumber))
            {
                continue;
            }

            var top = visualLine.VisualTop - textView.VerticalOffset;
            var size = Math.Min(11, visualLine.Height - 4);
            var centre = new Point(Bounds.Width / 2, top + visualLine.Height / 2);
            context.DrawEllipse(_brush, null, centre, size / 2, size / 2);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var textView = TextView;
        if (textView is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var y = e.GetPosition(this).Y + textView.VerticalOffset;
        foreach (var visualLine in textView.VisualLines)
        {
            if (y >= visualLine.VisualTop && y < visualLine.VisualTop + visualLine.Height)
            {
                _markers.Toggle(visualLine.FirstDocumentLine.LineNumber);
                e.Handled = true;
                return;
            }
        }
    }
}
