using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class EventEditorView : UserControl
{
    private static readonly TimeSpan CloseDelay = TimeSpan.FromMilliseconds(280);
    private EventEditorViewModel? _vm;
    private DispatcherTimer? _hideTimer;

    public EventEditorView()
    {
        InitializeComponent();
        Scrim.PointerPressed += (_, _) => _vm?.Close();
        KeyDown += OnKeyDown;
        DataContextChanged += (_, _) => Attach(DataContext as EventEditorViewModel);
    }

    private void Attach(EventEditorViewModel? vm)
    {
        if (_vm is not null) _vm.PropertyChanged -= OnVmChanged;
        _vm = vm;
        if (_vm is not null) _vm.PropertyChanged += OnVmChanged;
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EventEditorViewModel.IsOpen) || _vm is null) return;
        if (_vm.IsOpen) Show(); else Hide();
    }

    private void Show()
    {
        _hideTimer?.Stop();
        IsVisible = true;
        // Wait a frame so the closed-state values are rendered and the transition actually plays.
        Dispatcher.UIThread.Post(() =>
        {
            Scrim.Classes.Add("open");
            Card.Classes.Add("open");
            TitleBox.Focus();
            TitleBox.SelectAll();
        }, DispatcherPriority.Background);
    }

    private void Hide()
    {
        Scrim.Classes.Remove("open");
        Card.Classes.Remove("open");
        _hideTimer?.Stop();
        _hideTimer = new DispatcherTimer { Interval = CloseDelay };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer?.Stop();
            if (_vm is { IsOpen: false }) IsVisible = false;
        };
        _hideTimer.Start();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers.HasFlag(KeyModifiers.Control) && _vm?.SaveCommand.CanExecute(null) == true)
        {
            _vm.SaveCommand.Execute(null);
            e.Handled = true;
        }
    }
}
