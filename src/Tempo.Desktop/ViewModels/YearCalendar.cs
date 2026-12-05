using System.Globalization;
using System.Windows.Input;

namespace Tempo.Desktop.ViewModels;

public sealed record YearDay(DateOnly Date, bool InMonth, bool IsToday, bool HasEvents)
{
    public string DayNumber => InMonth ? Date.Day.ToString(CultureInfo.CurrentCulture) : "";
    public string Label => Date.ToString("dddd, MMMM d", CultureInfo.CurrentCulture) + (HasEvents ? ", has events" : "");
    public ICommand? OpenCommand { get; init; }
}

public sealed record YearMonth(DateOnly First, bool IsCurrent, IReadOnlyList<YearDay> Days)
{
    public string Title => First.ToString("MMMM", CultureInfo.CurrentCulture);
    public ICommand? OpenCommand { get; init; }
}

public static class YearCalendar
{
    /// <summary>Twelve Monday-first month grids for a year, reusing the same 6-week layout as the Month view.</summary>
    public static IReadOnlyList<YearMonth> Build(int year, DateOnly today, ISet<DateOnly> eventDates,
        Action<DateOnly>? openDay = null, Action<DateOnly>? openMonth = null) =>
        Enumerable.Range(1, 12).Select(m =>
        {
            var first = new DateOnly(year, m, 1);
            var days = CalendarMath.MonthCells(first, today).Select(c => new YearDay(c.Date, c.InMonth, c.InMonth && c.IsToday, c.InMonth && eventDates.Contains(c.Date))
            {
                OpenCommand = openDay is null || !c.InMonth ? null : new RelayCommand(() => openDay(c.Date)),
            }).ToList();
            return new YearMonth(first, first.Year == today.Year && first.Month == today.Month, days)
            {
                OpenCommand = openMonth is null ? null : new RelayCommand(() => openMonth(first)),
            };
        }).ToList();
}
