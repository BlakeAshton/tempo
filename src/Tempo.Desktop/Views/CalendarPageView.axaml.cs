using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Tempo.Desktop.Views;

public partial class CalendarPageView : UserControl
{
    private readonly CalendarDragController _drag;

    public CalendarPageView()
    {
        InitializeComponent();
        _drag = new CalendarDragController(this, WeekColumns, WeekScroller, WeekLayer, MonthGrid, MonthLayer);
        if (!Motion.Reduced) Classes.Add("page-enter");

        // One place for chip gestures, so Month, Week and Day behave identically.
        AddHandler(Gestures.DoubleTappedEvent, OnDoubleTapped, RoutingStrategies.Bubble, true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel, true);
    }

    private ViewModels.CalendarPageViewModel? Page => DataContext as ViewModels.CalendarPageViewModel;

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (Page is not { IsDragging: false } page || CalendarDragController.Hit(e.Source as Visual) is not { } hit) return;
        e.Handled = true;
        page.Open(hit.Item);
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton != MouseButton.Right) return;
        if (Page is not { IsDragging: false } page || CalendarDragController.Hit(e.Source as Visual) is not { } hit) return;
        if (TopLevel.GetTopLevel(this) is not { } top) return;
        e.Handled = true;
        var p = e.GetPosition(top);
        page.OpenMenu(hit.Item, p.X, p.Y);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Let the hidden state render for a frame so the fade actually plays.
        if (Classes.Contains("page-enter"))
            Dispatcher.UIThread.Post(() => Classes.Add("in"), DispatcherPriority.Background);
        // Start the week grid around the working day rather than midnight.
        Dispatcher.UIThread.Post(() => WeekScroller.Offset = new Vector(0, 7 * ViewModels.CalendarMath.HourHeight - 14),
            DispatcherPriority.Loaded);
    }
}
