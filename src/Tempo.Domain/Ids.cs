namespace Tempo.Domain;

public readonly record struct CalendarId(Guid Value)
{
    public static CalendarId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString("D");
}

public readonly record struct EventId(Guid Value)
{
    public static EventId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString("D");
}
