using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

/// <summary>Shared open/close motion for popover overlays: fade-and-rise in, quicker fade out, then hide.</summary>
internal sealed class OverlayController
{
    private static readonly TimeSpan CloseDelay = TimeSpan.FromMilliseconds(280);

    private readonly Control _root;
    private readonly Control _scrim;
    private readonly Control _card;
    private readonly Action _onShown;
    private IOverlay? _vm;
    private DispatcherTimer? _hideTimer;

    public OverlayController(Control root, Control scrim, Control card, Action onShown)
    {
        (_root, _scrim, _card, _onShown) = (root, scrim, card, onShown);
        scrim.PointerPressed += (_, _) => _vm?.Close();
    }

    public void Attach(IOverlay? vm)
    {
        if (_vm is not null) _vm.PropertyChanged -= OnChanged;
        _vm = vm;
        if (_vm is not null) _vm.PropertyChanged += OnChanged;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IOverlay.IsOpen) || _vm is null) return;
        if (_vm.IsOpen) Show(); else Hide();
    }

    private void Show()
    {
        _hideTimer?.Stop();
        _root.IsVisible = true;
        // Wait a frame so the closed-state values render and the transition plays.
        Dispatcher.UIThread.Post(() =>
        {
            _scrim.Classes.Add("open");
            _card.Classes.Add("open");
            _onShown();
        }, DispatcherPriority.Background);
    }

    private void Hide()
    {
        _scrim.Classes.Remove("open");
        _card.Classes.Remove("open");
        _hideTimer?.Stop();
        _hideTimer = new DispatcherTimer { Interval = CloseDelay };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer?.Stop();
            if (_vm is { IsOpen: false }) _root.IsVisible = false;
        };
        _hideTimer.Start();
    }
}
