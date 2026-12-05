using System.Globalization;
using Avalonia;
using Tempo.Desktop.Sample;

namespace Tempo.Desktop.ViewModels;

public enum CalendarViewMode { Day, Week, Month, Year }

public sealed record NavItem(string Title, CalendarViewMode Mode)
{
    // Matches an "Icon{Name}" glyph in Styles/Icons.axaml.
    public string IconKind => Mode.ToString();
    public string Tooltip => Shortcuts.Tip($"{Title} view", Shortcuts.ViewAction(Mode));
}

public sealed record DayColumn(DateOnly Date, bool IsToday, bool IsWeekend, double NowOffset)
{
    public string Weekday => Date.ToString("ddd", CultureInfo.CurrentCulture).ToUpperInvariant();
    public string DayNumber => Date.Day.ToString(CultureInfo.CurrentCulture);
    public Thickness NowMargin => new(0, NowOffset, 0, 0);
    public IReadOnlyList<int> HourSlots => CalendarMath.Slots;
    public IReadOnlyList<EventItem> AllDay { get; init; } = [];
    public IReadOnlyList<EventItem> Timed { get; init; } = [];
}

public sealed record MonthCell(DateOnly Date, bool InMonth, bool IsToday, bool IsWeekend)
{
    public string DayNumber => Date.Day.ToString(CultureInfo.CurrentCulture);
    public IReadOnlyList<EventItem> VisibleEvents { get; init; } = [];
    public int More { get; init; }
    public bool HasMore => More > 0;
    public string MoreText => $"+{More} more";
}

public static class CalendarMath
{
    public const double HourHeight = 56;
    public static readonly IReadOnlyList<int> Slots = Enumerable.Range(0, 24).ToList();

    public static IReadOnlyList<string> WeekdayHeaders() =>
        Enumerable.Range(0, 7).Select(i => WeekStart(new DateOnly(2024, 1, 1)).AddDays(i)
            .ToString("ddd", CultureInfo.CurrentCulture).ToUpperInvariant()).ToList();

    // Always 6 Monday-first weeks so the grid height never jumps between months.
    public static IReadOnlyList<MonthCell> MonthCells(DateOnly anchor, DateOnly today)
    {
        var first = new DateOnly(anchor.Year, anchor.Month, 1);
        var start = WeekStart(first);
        return Enumerable.Range(0, 42).Select(i =>
        {
            var d = start.AddDays(i);
            return new MonthCell(d, d.Month == anchor.Month, d == today,
                d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        }).ToList();
    }

    public static DateOnly WeekStart(DateOnly date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7; // Monday-first
        return date.AddDays(-diff);
    }

    public static DateOnly Shift(DateOnly date, CalendarViewMode mode, int direction) => mode switch
    {
        CalendarViewMode.Day => date.AddDays(direction),
        CalendarViewMode.Week => date.AddDays(7 * direction),
        CalendarViewMode.Month => date.AddMonths(direction),
        _ => date.AddYears(direction),
    };

    public static string Title(DateOnly date, CalendarViewMode mode)
    {
        var c = CultureInfo.CurrentCulture;
        switch (mode)
        {
            case CalendarViewMode.Day:
                return date.ToString("dddd, MMMM d, yyyy", c);
            case CalendarViewMode.Week:
                var s = WeekStart(date);
                var e = s.AddDays(6);
                if (s.Year != e.Year) return $"{s.ToString("MMM d, yyyy", c)} – {e.ToString("MMM d, yyyy", c)}";
                if (s.Month != e.Month) return $"{s.ToString("MMM d", c)} – {e.ToString("MMM d", c)}, {e.Year}";
                return $"{s.ToString("MMMM d", c)} – {e.Day}, {e.Year}";
            case CalendarViewMode.Month:
                return date.ToString("MMMM yyyy", c);
            default:
                return date.Year.ToString(c);
        }
    }

    public static IReadOnlyList<DayColumn> WeekDays(DateOnly date, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var offset = now.TimeOfDay.TotalHours * HourHeight;
        var start = WeekStart(date);
        return Enumerable.Range(0, 7).Select(i =>
        {
            var d = start.AddDays(i);
            return new DayColumn(d, d == today, d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday, offset);
        }).ToList();
    }
}

public sealed class CalendarPageViewModel : ViewModelBase
{
    public CalendarPageViewModel(CalendarViewMode mode) : this(mode, DateOnly.FromDateTime(DateTime.Today), DateTime.Now) { }

    public CalendarPageViewModel(CalendarViewMode mode, DateOnly anchor, DateTime now, ISampleEventSource? events = null)
    {
        Mode = mode;
        Title = mode.ToString();
        Subtitle = $"{mode} view — layout arrives in a later milestone.";
        var source = events ?? new SampleEventSource();
        var today = DateOnly.FromDateTime(now);

        if (mode == CalendarViewMode.Week)
        {
            var days = CalendarMath.WeekDays(anchor, now);
            var byDate = Load(source, days[0].Date, days[^1].Date);
            WeekDays = days.Select(d =>
            {
                var list = byDate.GetValueOrDefault(d.Date) ?? [];
                var timed = list.Where(e => !e.IsAllDay).ToList();
                var layout = EventLayout.Arrange(timed.Select(e => (e.StartMinutes, e.EndMinutes)).ToList());
                for (var i = 0; i < timed.Count; i++) (timed[i].Column, timed[i].Columns) = layout[i];
                return d with { AllDay = list.Where(e => e.IsAllDay).ToList(), Timed = timed };
            }).ToList();
            HasAllDay = WeekDays.Any(d => d.AllDay.Count > 0);
        }
        else WeekDays = [];

        if (mode == CalendarViewMode.Month)
        {
            var cells = CalendarMath.MonthCells(anchor, today);
            var byDate = Load(source, cells[0].Date, cells[^1].Date);
            MonthCells = cells.Select(c =>
            {
                var list = byDate.GetValueOrDefault(c.Date) ?? [];
                var more = list.Count > 3 ? list.Count - 2 : 0;
                return c with { VisibleEvents = more > 0 ? list.Take(2).ToList() : list, More = more };
            }).ToList();
        }
        else MonthCells = [];

        WeekdayHeaders = CalendarMath.WeekdayHeaders();
        Hours = Enumerable.Range(0, 24)
            .Select(h => h == 0 ? "" : DateTime.Today.AddHours(h).ToString("h tt", CultureInfo.CurrentCulture))
            .ToList();
    }

    public bool HasAllDay { get; }

    // All-day first, then by start time.
    private Dictionary<DateOnly, List<EventItem>> Load(ISampleEventSource source, DateOnly from, DateOnly to) =>
        source.GetEvents(from, to)
            .Select(e => (e.Date, Item: new EventItem(e, Select)))
            .GroupBy(x => x.Date)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Item)
                .OrderByDescending(i => i.IsAllDay).ThenBy(i => i.StartMinutes).ToList());

    private EventItem? _selected;

    public EventItem? SelectedEvent => _selected;

    public bool ClearSelection()
    {
        if (_selected is null) return false;
        _selected.IsSelected = false;
        _selected = null;
        OnChanged(nameof(SelectedEvent));
        return true;
    }

    private void Select(EventItem item)
    {
        if (_selected is not null) _selected.IsSelected = false;
        _selected = ReferenceEquals(_selected, item) ? null : item;
        if (_selected is not null) _selected.IsSelected = true;
        OnChanged(nameof(SelectedEvent));
    }

    public CalendarViewMode Mode { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public bool IsWeek => Mode == CalendarViewMode.Week;
    public bool IsPlaceholder => Mode is CalendarViewMode.Day or CalendarViewMode.Year;
    public bool IsMonth => Mode == CalendarViewMode.Month;
    public IReadOnlyList<MonthCell> MonthCells { get; }
    public IReadOnlyList<string> WeekdayHeaders { get; }
    public IReadOnlyList<DayColumn> WeekDays { get; }
    public IReadOnlyList<string> Hours { get; }
    public IReadOnlyList<int> HourSlots => CalendarMath.Slots;
}
