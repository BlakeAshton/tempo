using System.Windows.Input;
using Tempo.Desktop.Sample;
using Tempo.Desktop.State;

namespace Tempo.Desktop.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private NavItem _selected;
    private ViewModelBase _currentPage;
    private DateOnly _anchor = DateOnly.FromDateTime(DateTime.Today);

    private readonly InMemoryEventStore _store = new();
    private readonly ISampleEventSource _source;

    public MainViewModel()
    {
        _source = new CompositeEventSource(new SampleEventSource(), _store);
        Editor = new EventEditorViewModel(_store, OnEventSaved);
        Items =
        [
            new NavItem("Day", CalendarViewMode.Day),
            new NavItem("Week", CalendarViewMode.Week),
            new NavItem("Month", CalendarViewMode.Month),
            new NavItem("Year", CalendarViewMode.Year),
        ];
        _selected = Items[2];
        _currentPage = CreatePage(_selected.Mode);
        PreviousCommand = new RelayCommand(() => Move(-1));
        NextCommand = new RelayCommand(() => Move(1));
        TodayCommand = new RelayCommand(GoToday);
        NewEventCommand = new RelayCommand(() => Editor.Open(_anchor));
        Mini = new MiniCalendarViewModel(_source, _anchor, GoTo);
        Search = new SearchViewModel(_source, () => _anchor, GoTo);
        Settings = new SettingsViewModel();
        Confirm = new ConfirmViewModel();
        OpenSearchCommand = new RelayCommand(Search.Open);
        OpenSettingsCommand = new RelayCommand(Settings.Open);
    }

    public MiniCalendarViewModel Mini { get; }
    public SearchViewModel Search { get; }
    public SettingsViewModel Settings { get; }
    public ConfirmViewModel Confirm { get; }
    public ICommand OpenSearchCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public bool HasOverlay => Editor.IsOpen || Search.IsOpen || Settings.IsOpen || Confirm.IsOpen;

    // Topmost first: a confirmation sits above whatever opened it.
    public void CloseTopOverlay()
    {
        if (Confirm.IsOpen) Confirm.Close();
        else if (Settings.IsOpen) Settings.Close();
        else if (Search.IsOpen) Search.Close();
        else if (Editor.IsOpen) Editor.Close();
    }

    public void GoToday() => GoTo(DateOnly.FromDateTime(DateTime.Today));

    public void GoTo(DateOnly date)
    {
        _anchor = date;
        Refresh();
    }

    public void SelectView(CalendarViewMode mode) => Selected = Items.First(i => i.Mode == mode);

    private EventItem? SelectedEvent => (CurrentPage as CalendarPageViewModel)?.SelectedEvent;

    public bool ClearSelection() => (CurrentPage as CalendarPageViewModel)?.ClearSelection() ?? false;

    // Only events created in the app can be changed; sample events are read-only.
    private UserEvent? SelectedUserEvent =>
        SelectedEvent?.OwnerId is { } id ? _store.Find(id) : null;

    public bool OpenSelected()
    {
        if (SelectedUserEvent is not { } e) return false;
        Editor.Edit(e);
        return true;
    }

    public bool RequestDeleteSelected()
    {
        if (SelectedUserEvent is not { } e) return false;
        Confirm.Ask($"Delete “{e.Title}”?", "This event will be removed from your calendar.", "Delete", () =>
        {
            _store.Remove(e.Id);
            Refresh();
        });
        return true;
    }

    public EventEditorViewModel Editor { get; }
    public ICommand NewEventCommand { get; }

    public IReadOnlyList<NavItem> Items { get; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand TodayCommand { get; }

    public NavItem Selected
    {
        get => _selected;
        set
        {
            if (value is null) return;
            if (Set(ref _selected, value))
                Refresh();
        }
    }

    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set => Set(ref _currentPage, value);
    }

    public string RangeTitle => CalendarMath.Title(_anchor, _selected.Mode);

    private CalendarPageViewModel CreatePage(CalendarViewMode mode) => new(mode, _anchor, DateTime.Now, _source);

    // Jump to the new event so it is visible straight away.
    private void OnEventSaved(DateTime start)
    {
        _anchor = DateOnly.FromDateTime(start);
        Refresh();
    }

    public void Move(int direction)
    {
        _anchor = CalendarMath.Shift(_anchor, _selected.Mode, direction);
        Refresh();
    }

    private void Refresh()
    {
        CurrentPage = CreatePage(_selected.Mode);
        Mini?.Sync(_anchor);
        OnChanged(nameof(RangeTitle));
    }
}
