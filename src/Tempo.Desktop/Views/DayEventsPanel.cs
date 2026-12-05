using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

/// <summary>Positions timed events in a day column using precomputed top/height and overlap columns.</summary>
public sealed class DayEventsPanel : Panel
{
    private const double Gap = 3;

    private static EventItem? ItemOf(Control c) =>
        (c as ContentPresenter)?.Content as EventItem ?? c.DataContext as EventItem;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            if (ItemOf(child) is not { } e) continue;
            var w = Math.Max(0, availableSize.Width / e.Columns - Gap);
            child.Measure(new Size(w, e.Height));
        }
        return new Size(availableSize.Width, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (ItemOf(child) is not { } e) continue;
            var colWidth = finalSize.Width / e.Columns;
            child.Arrange(new Rect(e.Column * colWidth + 1, e.Top, Math.Max(0, colWidth - Gap), e.Height));
        }
        return finalSize;
    }
}
