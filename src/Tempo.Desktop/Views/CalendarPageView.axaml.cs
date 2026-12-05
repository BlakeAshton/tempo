using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Tempo.Desktop.Views;

public partial class CalendarPageView : UserControl
{
    public CalendarPageView()
    {
        InitializeComponent();
        if (!Motion.Reduced) Classes.Add("page-enter");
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
