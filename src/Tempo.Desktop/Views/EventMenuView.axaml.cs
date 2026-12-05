using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class EventMenuView : UserControl
{
    private const double Edge = 12;
    private readonly OverlayController _overlay;
    private EventMenuViewModel? _vm;

    public EventMenuView()
    {
        InitializeComponent();
        _overlay = new OverlayController(this, Scrim, Card, () => EditButton.Focus());
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= OnChanged;
            _vm = DataContext as EventMenuViewModel;
            if (_vm is not null) _vm.PropertyChanged += OnChanged;
            _overlay.Attach(_vm);
        };
    }

    private void OnChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EventMenuViewModel.IsOpen) || _vm is not { IsOpen: true }) return;
        Place(_vm.X, _vm.Y);
    }

    // Opens at the pointer, then slides back inside the window if it would be clipped.
    private void Place(double x, double y)
    {
        Card.Margin = new Thickness(x, y, 0, 0);
        Dispatcher.UIThread.Post(() =>
        {
            Card.Measure(new Size(Card.Width, Bounds.Height - 2 * Edge));
            var size = Card.DesiredSize;
            var left = Math.Max(Edge, Math.Min(x, Bounds.Width - size.Width - Edge));
            var top = Math.Max(Edge, Math.Min(y, Bounds.Height - size.Height - Edge));
            Card.Margin = new Thickness(left, top, 0, 0);
        }, DispatcherPriority.Render);
    }
}
