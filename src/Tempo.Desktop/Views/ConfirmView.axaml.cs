using Avalonia.Controls;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class ConfirmView : UserControl
{
    private readonly OverlayController _overlay;

    public ConfirmView()
    {
        InitializeComponent();
        _overlay = new OverlayController(this, Scrim, Card, () => ConfirmButton.Focus());
        DataContextChanged += (_, _) => _overlay.Attach(DataContext as ConfirmViewModel);
    }
}
