using NodaTime;
using Tempo.Domain;

namespace Tempo.Domain.Tests;

public class EventTimingTests
{
    private static readonly DateTimeZone NewYork = DateTimeZoneProviders.Tzdb["America/New_York"];

    [Fact]
    public void AllDay_RejectsEndBeforeStart()
        => Assert.Throws<ArgumentException>(() =>
            EventTiming.CreateAllDay(new LocalDate(2026, 5, 10), new LocalDate(2026, 5, 9)));

    [Fact]
    public void AllDay_SingleDayIsValid()
    {
        var t = EventTiming.CreateAllDay(new LocalDate(2026, 5, 10), new LocalDate(2026, 5, 10));
        Assert.Equal(t.Start, t.EndInclusive);
    }

    [Fact]
    public void Timed_RejectsNonPositiveDuration()
    {
        var s = new LocalDateTime(2026, 5, 10, 9, 0).InZoneStrictly(NewYork);
        Assert.Throws<ArgumentException>(() => EventTiming.CreateTimed(s, s));
    }

    [Fact]
    public void Timed_AcrossSpringForwardDst_HasRealElapsedDuration()
    {
        // US DST began 2026-03-08 at 02:00 local; midnight-to-midnight spans 23 real hours.
        var s = new LocalDateTime(2026, 3, 8, 0, 0).InZoneStrictly(NewYork);
        var e = new LocalDateTime(2026, 3, 9, 0, 0).InZoneStrictly(NewYork);
        var t = EventTiming.CreateTimed(s, e);
        Assert.Equal(Duration.FromHours(23), t.End.ToInstant() - t.Start.ToInstant());
    }

    [Fact]
    public void Event_RejectsBlankTitle()
    {
        var timing = EventTiming.CreateAllDay(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 1));
        Assert.Throws<ArgumentException>(() => CalendarEvent.Create(CalendarId.New(), "  ", timing, Instant.FromUnixTimeSeconds(0)));
    }

    [Fact]
    public void Edit_IncrementsRevisionAndUpdatesTimestamp()
    {
        var timing = EventTiming.CreateAllDay(new LocalDate(2026, 1, 1), new LocalDate(2026, 1, 1));
        var ev = CalendarEvent.Create(CalendarId.New(), "A", timing, Instant.FromUnixTimeSeconds(0));
        var edited = ev.Edit("B", null, Instant.FromUnixTimeSeconds(10));
        Assert.Equal(2, edited.Revision);
        Assert.Equal("B", edited.Title);
        Assert.Equal(Instant.FromUnixTimeSeconds(10), edited.UpdatedAt);
        Assert.Equal(ev.CreatedAt, edited.CreatedAt);
    }
}
