using Tempo.Desktop.Sample;

namespace Tempo.Desktop.State;

public sealed record CalendarOption(string Name, int Palette)
{
    public Avalonia.Media.IBrush Accent => ViewModels.EventPalette.Get(Palette).Accent;
}

public sealed record ReminderOption(string Label, int? MinutesBefore);

/// <summary>An event created in the running app. Lives in memory only; nothing is persisted or synced.</summary>
public sealed record UserEvent(
    string Title,
    DateTime Start,
    DateTime End,
    bool IsAllDay,
    CalendarOption Calendar,
    string Location,
    string Description,
    ReminderOption Reminder)
{
    public Guid Id { get; init; } = Guid.NewGuid();
}

public sealed class InMemoryEventStore : ISampleEventSource
{
    private readonly List<UserEvent> _events = [];

    public IReadOnlyList<UserEvent> All => _events;

    public void Add(UserEvent e) => _events.Add(e);

    public UserEvent? Find(Guid id) => _events.FirstOrDefault(e => e.Id == id);

    public bool Remove(Guid id) => _events.RemoveAll(e => e.Id == id) > 0;

    public void Replace(UserEvent updated)
    {
        var i = _events.FindIndex(e => e.Id == updated.Id);
        if (i >= 0) _events[i] = updated; else _events.Add(updated);
    }

    // Multi-day events are split into one entry per visible day so Month and Week need no special cases.
    public IReadOnlyList<SampleEvent> GetEvents(DateOnly from, DateOnly to)
    {
        var result = new List<SampleEvent>();
        foreach (var e in _events)
        {
            var first = DateOnly.FromDateTime(e.Start);
            var last = DateOnly.FromDateTime(e.End);
            if (!e.IsAllDay && last > first && TimeOnly.FromDateTime(e.End) == TimeOnly.MinValue)
                last = last.AddDays(-1);

            for (var d = first < from ? from : first; d <= last && d <= to; d = d.AddDays(1))
            {
                if (e.IsAllDay)
                {
                    result.Add(new SampleEvent(e.Title, d, TimeOnly.MinValue, TimeOnly.MinValue, true, e.Calendar.Palette, e.Id));
                    continue;
                }
                var start = d == first ? TimeOnly.FromDateTime(e.Start) : TimeOnly.MinValue;
                var end = d == last ? TimeOnly.FromDateTime(e.End) : new TimeOnly(23, 59);
                result.Add(new SampleEvent(e.Title, d, start, end, false, e.Calendar.Palette, e.Id));
            }
        }
        return result;
    }
}

public sealed class CompositeEventSource(params ISampleEventSource[] sources) : ISampleEventSource
{
    public IReadOnlyList<SampleEvent> GetEvents(DateOnly from, DateOnly to) =>
        sources.SelectMany(s => s.GetEvents(from, to)).ToList();
}
