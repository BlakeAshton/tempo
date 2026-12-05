using Avalonia.Controls;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class SettingsView : UserControl
{
    private readonly OverlayController _overlay;

    public SettingsView()
    {
        InitializeComponent();
        _overlay = new OverlayController(this, Scrim, Card, () => { });
        DataContextChanged += (_, _) => _overlay.Attach(DataContext as SettingsViewModel);
    }
}
