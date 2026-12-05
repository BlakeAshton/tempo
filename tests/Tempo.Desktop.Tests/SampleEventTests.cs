using Tempo.Desktop.Sample;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Tests;

public class SampleEventTests
{
    [Fact]
    public void Overlapping_EventsShareColumns_AndLaterEventGetsFullWidth()
    {
        var layout = EventLayout.Arrange([(540, 600), (570, 630), (630, 660)]);
        Assert.Equal((0, 2), layout[0]);
        Assert.Equal((1, 2), layout[1]);
        Assert.Equal((0, 1), layout[2]);
    }

    [Fact]
    public void Source_IsDeterministicAndVariesByDate()
    {
        var src = new SampleEventSource();
        var a = src.GetEvents(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13));
        var b = src.GetEvents(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13));
        Assert.Equal(a, b);
        var next = src.GetEvents(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20));
        Assert.NotEqual(a.Select(e => e.Title), next.Select(e => e.Title));
        Assert.All(a.Where(e => !e.IsAllDay), e => Assert.True(e.End > e.Start));
    }

    [Fact]
    public void Source_ProducesAllDayAndMultipleEventsPerDayOverAMonth()
    {
        var events = new SampleEventSource().GetEvents(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));
        Assert.Contains(events, e => e.IsAllDay);
        Assert.Contains(events.GroupBy(e => e.Date), g => g.Count() >= 3);
    }

    [Fact]
    public void MonthPage_CapsVisibleEventsAndReportsMore()
    {
        var page = new CalendarPageViewModel(CalendarViewMode.Month, new DateOnly(2026, 12, 5),
            new DateTime(2026, 12, 5), new SampleEventSource());
        Assert.All(page.MonthCells, c => Assert.True(c.VisibleEvents.Count <= 3));
        Assert.All(page.MonthCells.Where(c => c.HasMore), c => Assert.Equal(2, c.VisibleEvents.Count));
        Assert.Contains(page.MonthCells, c => c.VisibleEvents.Count > 0);
    }

    [Fact]
    public void WeekPage_SelectingEvent_IsExclusiveAndToggles()
    {
        var page = new CalendarPageViewModel(CalendarViewMode.Week, new DateOnly(2026, 12, 7),
            new DateTime(2026, 12, 7), new SampleEventSource());
        var events = page.WeekDays.SelectMany(d => d.Timed).Take(2).ToList();
        events[0].SelectCommand.Execute(null);
        events[1].SelectCommand.Execute(null);
        Assert.False(events[0].IsSelected);
        Assert.True(events[1].IsSelected);
        events[1].SelectCommand.Execute(null);
        Assert.Null(page.SelectedEvent);
    }

    [Fact]
    public void NavigatingChangesEvents()
    {
        var vm = new MainViewModel();
        var first = ((CalendarPageViewModel)vm.CurrentPage).MonthCells.SelectMany(c => c.VisibleEvents).Select(e => e.Title).ToList();
        vm.NextCommand.Execute(null);
        var second = ((CalendarPageViewModel)vm.CurrentPage).MonthCells.SelectMany(c => c.VisibleEvents).Select(e => e.Title).ToList();
        Assert.NotEqual(first, second);
    }
}
