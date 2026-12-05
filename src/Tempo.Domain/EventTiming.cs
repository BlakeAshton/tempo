using NodaTime;

namespace Tempo.Domain;

/// <summary>
/// Event time representation. All-day events use date-only values (no time zone, no instant);
/// timed events use zoned date-times so the original zone survives round-trips.
/// </summary>
public abstract record EventTiming
{
    private EventTiming() { }

    public sealed record AllDay(LocalDate Start, LocalDate EndInclusive) : EventTiming;

    public sealed record Timed(ZonedDateTime Start, ZonedDateTime End) : EventTiming;

    public static AllDay CreateAllDay(LocalDate start, LocalDate endInclusive)
    {
        if (endInclusive < start)
            throw new ArgumentException("All-day end date must not precede the start date.", nameof(endInclusive));
        return new AllDay(start, endInclusive);
    }

    public static Timed CreateTimed(ZonedDateTime start, ZonedDateTime end)
    {
        if (end.ToInstant() <= start.ToInstant())
            throw new ArgumentException("Timed event end must be after its start.", nameof(end));
        return new Timed(start, end);
    }
}
