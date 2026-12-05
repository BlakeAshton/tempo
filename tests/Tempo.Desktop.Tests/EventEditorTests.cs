using Tempo.Desktop.State;
using Tempo.Desktop.ViewModels;
using Xunit;

namespace Tempo.Desktop.Tests;

public class EventEditorTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 14, 20, 0);

    private static (EventEditorViewModel Editor, InMemoryEventStore Store, List<DateTime> Saved) Create()
    {
        var store = new InMemoryEventStore();
        var saved = new List<DateTime>();
        return (new EventEditorViewModel(store, saved.Add, () => Now), store, saved);
    }

    [Fact]
    public void Open_prefills_next_hour_for_today_and_nine_for_other_days()
    {
        var (editor, _, _) = Create();
        editor.Open(new DateOnly(2026, 12, 5));
        Assert.True(editor.IsOpen);
        Assert.Equal(new TimeOnly(15, 0), editor.StartTime);
        Assert.Equal(new TimeOnly(16, 0), editor.EndTime);

        editor.Open(new DateOnly(2026, 12, 9));
        Assert.Equal(new TimeOnly(9, 0), editor.StartTime);
        Assert.Equal(new TimeOnly(10, 0), editor.EndTime);
    }

    [Fact]
    public void Save_requires_a_title_and_a_valid_range()
    {
        var (editor, store, _) = Create();
        editor.Open(new DateOnly(2026, 12, 9));
        Assert.False(editor.CanSave);

        editor.Title = "Planning";
        Assert.True(editor.CanSave);

        editor.EndTime = new TimeOnly(8, 0);
        Assert.True(editor.HasError);
        Assert.False(editor.SaveCommand.CanExecute(null));
        editor.SaveCommand.Execute(null);
        Assert.Empty(store.All);
    }

    [Fact]
    public void Moving_start_keeps_duration_and_edited_duration_is_remembered()
    {
        var (editor, _, _) = Create();
        editor.Open(new DateOnly(2026, 12, 9));
        editor.EndTime = new TimeOnly(10, 30);

        editor.StartTime = new TimeOnly(13, 0);
        Assert.Equal(new TimeOnly(14, 30), editor.EndTime);

        editor.StartDate = new DateTime(2026, 12, 11);
        Assert.Equal(new DateTime(2026, 12, 11), editor.EndDate);
        Assert.Equal(new TimeOnly(14, 30), editor.EndTime);
    }

    [Fact]
    public void Save_stores_event_closes_editor_and_reports_start()
    {
        var (editor, store, saved) = Create();
        editor.Open(new DateOnly(2026, 12, 9));
        editor.Title = "  Dentist  ";
        editor.Location = "Main St";
        editor.SelectedCalendar = editor.Calendars[1];
        editor.SelectedReminder = editor.Reminders[5];
        editor.SaveCommand.Execute(null);

        var e = Assert.Single(store.All);
        Assert.Equal("Dentist", e.Title);
        Assert.Equal(new DateTime(2026, 12, 9, 9, 0, 0), e.Start);
        Assert.Equal("Work", e.Calendar.Name);
        Assert.Equal(60, e.Reminder.MinutesBefore);
        Assert.False(editor.IsOpen);
        Assert.Equal([new DateTime(2026, 12, 9, 9, 0, 0)], saved);
    }

    [Fact]
    public void All_day_hides_times_and_shifts_end_with_start()
    {
        var (editor, store, _) = Create();
        editor.Open(new DateOnly(2026, 12, 9));
        editor.Title = "Trip";
        editor.IsAllDay = true;
        editor.EndDate = new DateTime(2026, 12, 11);
        Assert.False(editor.ShowTimes);

        editor.StartDate = new DateTime(2026, 12, 14);
        Assert.Equal(new DateTime(2026, 12, 16), editor.EndDate);

        editor.SaveCommand.Execute(null);
        var days = store.GetEvents(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));
        Assert.Equal(3, days.Count);
        Assert.All(days, d => Assert.True(d.IsAllDay));
    }

    [Fact]
    public void Store_splits_multi_day_events_and_is_visible_in_a_composite_source()
    {
        var store = new InMemoryEventStore();
        var cal = new CalendarOption("Personal", 0);
        store.Add(new UserEvent("Red-eye", new(2026, 12, 9, 22, 0, 0), new(2026, 12, 10, 6, 0, 0), false, cal, "", "", new("None", null)));
        store.Add(new UserEvent("Late", new(2026, 12, 9, 23, 0, 0), new(2026, 12, 10, 0, 0, 0), false, cal, "", "", new("None", null)));

        var list = store.GetEvents(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 10));
        Assert.Equal(3, list.Count);
        Assert.Contains(list, e => e.Title == "Red-eye" && e.Date == new DateOnly(2026, 12, 9) && e.End == new TimeOnly(23, 59));
        Assert.Contains(list, e => e.Title == "Red-eye" && e.Date == new DateOnly(2026, 12, 10) && e.Start == TimeOnly.MinValue);

        var composite = new CompositeEventSource(store, new Tempo.Desktop.Sample.SampleEventSource());
        Assert.True(composite.GetEvents(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 10)).Count > 3);
    }

    [Fact]
    public void Saving_from_main_view_model_shows_event_in_month_page()
    {
        var main = new MainViewModel();
        main.NewEventCommand.Execute(null);
        main.Editor.Title = "Unique-Test-Event";
        main.Editor.SaveCommand.Execute(null);

        var page = Assert.IsType<CalendarPageViewModel>(main.CurrentPage);
        Assert.Contains(page.MonthCells.SelectMany(c => c.VisibleEvents), e => e.Title == "Unique-Test-Event")
        ;
    }
}
