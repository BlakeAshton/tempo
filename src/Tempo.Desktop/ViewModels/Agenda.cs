using System.Globalization;
using System.Windows.Input;

namespace Tempo.Desktop.ViewModels;

/// <summary>One date in the agenda, with its events in display order. Empty days are kept so gaps read clearly.</summary>
public sealed record AgendaDay(DateOnly Date, bool IsToday, IReadOnlyList<EventItem> Events)
{
    public bool HasEvents => Events.Count > 0;
    public bool IsEmpty => Events.Count == 0;
    public bool IsWeekend => Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    public string Weekday => Date.ToString("dddd", CultureInfo.CurrentCulture);
    public string DateText => Date.ToString("MMMM d", CultureInfo.CurrentCulture);

    // "Today" marks the current date; other days are identified by their weekday heading.
    public string Relative => IsToday ? "Today" : "";
    public bool HasRelative => Relative.Length > 0;
    public string CountText => Events.Count switch { 0 => "", 1 => "1 event", var n => $"{n} events" };

    /// <summary>Jumps to this date in Day view.</summary>
    public ICommand? OpenDayCommand { get; init; }
}

public static class Agenda
{
    /// <summary>How many consecutive dates one agenda page covers.</summary>
    public const int Days = 30;

    /// <summary>Groups events by date over <paramref name="days"/> dates from <paramref name="start"/>, in chronological order.</summary>
    public static IReadOnlyList<AgendaDay> Build(IEnumerable<EventItem> events, DateOnly start, DateOnly today,
        int days = Days, Action<DateOnly>? openDay = null)
    {
        var byDate = events.GroupBy(e => e.Date).ToDictionary(g => g.Key, g => g
            .OrderByDescending(e => e.IsAllDay).ThenBy(e => e.StartMinutes).ThenBy(e => e.EndMinutes)
            .ThenBy(e => e.Title, StringComparer.CurrentCultureIgnoreCase).ToList());
        return Enumerable.Range(0, days).Select(i =>
        {
            var d = start.AddDays(i);
            return new AgendaDay(d, d == today, (IReadOnlyList<EventItem>?)byDate.GetValueOrDefault(d) ?? [])
            {
                OpenDayCommand = openDay is null ? null : new RelayCommand(() => openDay(d)),
            };
        }).ToList();
    }
}
