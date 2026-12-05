using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class MainWindow : Window
{
    private ShortcutDispatcher? _shortcuts;

    public MainWindow()
    {
        InitializeComponent();
        ApplyMotionPreference();
        // Pick up a change to the Windows setting whenever the user returns to the app.
        Activated += (_, _) => ApplyMotionPreference();
        // Tunnel so shortcuts win over a focused button's own Enter handling.
        AddHandler(KeyDownEvent, OnShortcutKeyDown, RoutingStrategies.Tunnel);
    }

    private void ApplyMotionPreference() => Classes.Set("reduce-motion", Motion.Reduced);

    private void OnShortcutKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        _shortcuts ??= new ShortcutDispatcher(vm);
        if (_shortcuts.Handle(e.Key, e.KeyModifiers, Probe(FocusManager?.GetFocusedElement())))
            e.Handled = true;
    }

    private static ShortcutContext Probe(object? focused) => new(
        InTextInput: focused is TextBox or ComboBox or CalendarDatePicker,
        // Event chips are buttons too, but Enter on them should open the event.
        OnActivatable: focused is Button b && !b.Classes.Contains("event"));
}
