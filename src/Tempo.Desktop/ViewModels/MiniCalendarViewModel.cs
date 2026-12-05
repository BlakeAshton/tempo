using System.Globalization;
using System.Windows.Input;
using Tempo.Desktop.Sample;

namespace Tempo.Desktop.ViewModels;

public sealed record MiniDay(DateOnly Date, bool InMonth, bool IsToday, bool IsSelected, bool HasEvents)
{
    public string DayNumber => Date.Day.ToString(CultureInfo.CurrentCulture);
    public string Label => Date.ToString("D", CultureInfo.CurrentCulture) + (HasEvents ? ", has events" : "");
}

/// <summary>Sidebar month picker. Shares CalendarMath so it is Monday-first like the main calendar.</summary>
public sealed class MiniCalendarViewModel : ViewModelBase
{
    private readonly ISampleEventSource _source;
    private readonly Action<DateOnly> _pick;
    private DateOnly _month;
    private DateOnly _selected;
    private IReadOnlyList<MiniDay> _days = [];

    public MiniCalendarViewModel(ISampleEventSource source, DateOnly selected, Action<DateOnly> pick)
    {
        _source = source;
        _pick = pick;
        PreviousCommand = new RelayCommand(() => Browse(-1));
        NextCommand = new RelayCommand(() => Browse(1));
        PickCommand = new RelayCommand<MiniDay>(d => _pick(d.Date));
        Sync(selected);
    }

    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand PickCommand { get; }

    public IReadOnlyList<string> Weekdays { get; } =
        CalendarMath.WeekdayHeaders().Select(h => h[..1]).ToList();

    public string Title => _month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);

    public IReadOnlyList<MiniDay> Days
    {
        get => _days;
        private set => Set(ref _days, value);
    }

    /// <summary>Follows the main calendar: shows the month containing the selected date.</summary>
    public void Sync(DateOnly selected)
    {
        _selected = selected;
        _month = new DateOnly(selected.Year, selected.Month, 1);
        Rebuild();
    }

    public void Refresh() => Rebuild();

    private void Browse(int months)
    {
        _month = _month.AddMonths(months);
        Rebuild();
    }

    private void Rebuild()
    {
        var cells = CalendarMath.MonthCells(_month, DateOnly.FromDateTime(DateTime.Today));
        var withEvents = _source.GetEvents(cells[0].Date, cells[^1].Date)
            .Select(e => e.Date).ToHashSet();
        Days = cells.Select(c => new MiniDay(c.Date, c.InMonth, c.IsToday, c.Date == _selected,
            withEvents.Contains(c.Date))).ToList();
        OnChanged(nameof(Title));
    }
}
