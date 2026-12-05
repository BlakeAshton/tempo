using Avalonia.Controls;
using Avalonia.Input;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

public partial class SearchView : UserControl
{
    private readonly OverlayController _overlay;
    private SearchViewModel? _vm;

    public SearchView()
    {
        InitializeComponent();
        _overlay = new OverlayController(this, Scrim, Card, () =>
        {
            QueryBox.Focus();
            QueryBox.SelectAll();
        });
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.ClearRequested -= FocusQuery;
            _vm = DataContext as SearchViewModel;
            if (_vm is not null) _vm.ClearRequested += FocusQuery;
            _overlay.Attach(_vm);
        };
        // Result navigation is local to the search box; app-level shortcuts stay in ShortcutDispatcher.
        QueryBox.KeyDown += OnQueryKeyDown;
        ResultList.Tapped += (_, e) =>
        {
            if (e.Source is Control { DataContext: SearchResult r }) _vm?.Activate(r);
        };
    }

    private void FocusQuery() => QueryBox.Focus();

    private void OnQueryKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down: _vm?.Move(1); e.Handled = true; break;
            case Key.Up: _vm?.Move(-1); e.Handled = true; break;
            case Key.Enter: _vm?.ActivateSelected(); e.Handled = true; break;
        }
    }
}
