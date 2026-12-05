using Avalonia.Input;
using Tempo.Desktop.State;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Tests;

public class DragDropTests
{
    private static readonly DateOnly Tue = new(2026, 3, 10);
    private static readonly DateOnly Wed = Tue.AddDays(1);
    private static readonly DateOnly Thu = Tue.AddDays(2);

    private static DateTime At(DateOnly d, int hour, int minute = 0) => d.ToDateTime(new TimeOnly(hour, minute));

    // A page over an in-memory store only (no generated sample data), rebuilt after every applied change like the app does.
    private sealed class Harness : IEventScheduler
    {
        private readonly CalendarViewMode _mode;
        private readonly DateOnly _anchor;

        public Harness(CalendarViewMode mode = CalendarViewMode.Week, DateOnly? anchor = null)
        {
            (_mode, _anchor) = (mode, anchor ?? Tue);
            Rebuild();
        }

        public InMemoryEventStore Store { get; } = new();
        public int SnapMinutes { get; set; } = 15;
        public int Applied { get; private set; }
        public CalendarPageViewModel Page { get; private set; } = null!;

        public Guid Add(string title, DateTime start, DateTime end, bool allDay = false)
        {
            var e = new UserEvent(title, start, end, allDay, new CalendarOption("Work", 3), "", "", new ReminderOption("None", null));
            Store.Add(e);
            Rebuild();
            return e.Id;
        }

        public EventItem Item(string title, DateOnly? date = null) =>
            Page.WeekDays.SelectMany(d => d.Timed.Concat(d.AllDay))
                .Concat(Page.MonthCells.SelectMany(c => c.VisibleEvents))
                .First(e => e.Title == title && (date is null || e.Date == date));

        public UserEvent Stored(string title) => Store.All.Single(e => e.Title == title);

        public UserEvent? Resolve(EventItem item) => item.OwnerId is { } id ? Store.Find(id) : null;

        public void Apply(EventItem item, UserEvent updated)
        {
            Store.Replace(updated);
            Applied++;
            Rebuild();
        }

        private void Rebuild() => Page = new CalendarPageViewModel(_mode, _anchor, At(Tue, 12), Store, this);
    }

    private static EventDragSession Begin(Harness h, EventItem item, DragKind kind, int pressMinute) =>
        h.Page.BeginDrag(item, kind, pressMinute) ?? throw new InvalidOperationException("drag was refused");

    [Fact]
    public void Moving_to_another_day_and_time_snaps_to_the_interval()
    {
        var h = new Harness();
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));
        var s = Begin(h, h.Item("Alpha"), DragKind.Move, 10 * 60 + 10);

        s.Update(Thu, 12 * 60 + 33); // pointer moved 143 min; nearest 15-min step is 150
        Assert.True(s.HasTarget);
        Assert.Equal(At(Thu, 12, 30), s.Start);
        Assert.Equal(At(Thu, 13, 30), s.End);
        Assert.Equal("12:30 PM – 1:30 PM", s.PreviewLabel.Replace('\u202f', ' '));

        Assert.True(s.Commit());
        var moved = h.Stored("Alpha");
        Assert.Equal((At(Thu, 12, 30), At(Thu, 13, 30)), (moved.Start, moved.End));
        Assert.Equal(Thu, h.Item("Alpha").Date);
        Assert.Empty(h.Page.WeekDays.Single(d => d.Date == Tue).Timed);
    }

    [Theory]
    [InlineData(5, 40, 40)]
    [InlineData(15, 40, 45)]
    [InlineData(30, 40, 30)]
    [InlineData(60, 40, 60)]
    public void Snap_interval_is_configurable(int snap, int pointerDelta, int expectedDelta)
    {
        var h = new Harness { SnapMinutes = snap };
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));
        var s = Begin(h, h.Item("Alpha"), DragKind.Move, 600);
        s.Update(Tue, 600 + pointerDelta);
        Assert.Equal(At(Tue, 10).AddMinutes(expectedDelta), s.Start);
    }

    [Fact]
    public void Settings_snap_value_drives_the_app_scheduler()
    {
        var vm = new MainViewModel();
        Assert.Equal(15, vm.SnapMinutes);
        vm.Settings.SnapMinutes = 30;
        Assert.Equal(30, vm.SnapMinutes);
        Assert.Contains(30, vm.Settings.SnapOptions);
    }

    [Fact]
    public void Timed_events_cannot_be_dragged_across_midnight_by_accident()
    {
        var h = new Harness();
        h.Add("Late", At(Tue, 22, 30), At(Tue, 23, 30));
        var s = Begin(h, h.Item("Late"), DragKind.Move, 22 * 60 + 30);

        s.Update(Tue, 22 * 60 + 30 + 180);
        Assert.Equal((At(Tue, 23), At(Wed, 0)), (s.Start, s.End)); // clamped so it ends at the day's end

        s.Update(Tue, 0);
        Assert.Equal(At(Tue, 0), s.Start);
        s.Commit();
    }

    [Fact]
    public void Event_ending_at_midnight_stays_on_its_day()
    {
        var h = new Harness();
        h.Add("Late", At(Tue, 23), At(Wed, 0));
        var item = h.Item("Late");
        Assert.Equal(Tue, item.Date);
        Assert.Equal(1439, item.EndMinutes);
        Assert.Empty(h.Page.WeekDays.Single(d => d.Date == Wed).Timed);
    }

    [Fact]
    public void Month_drag_moves_by_whole_days_across_the_month_boundary_and_keeps_the_time()
    {
        var jan31 = new DateOnly(2026, 1, 31);
        var h = new Harness(CalendarViewMode.Month, jan31);
        h.Add("Review", At(jan31, 10, 20), At(jan31, 11, 5));
        var s = Begin(h, h.Item("Review"), DragKind.Move, 0);

        s.Update(new DateOnly(2026, 2, 1), 0);
        Assert.Equal("Sun, Feb 1", s.PreviewLabel);
        Assert.True(s.Commit());
        var moved = h.Stored("Review");
        Assert.Equal((At(new DateOnly(2026, 2, 1), 10, 20), At(new DateOnly(2026, 2, 1), 11, 5)), (moved.Start, moved.End));
    }

    [Fact]
    public void Moving_a_multi_day_event_keeps_its_duration()
    {
        var h = new Harness();
        h.Add("Trip", At(Tue, 22), At(Wed, 2));
        var s = Begin(h, h.Item("Trip", Tue), DragKind.Move, 22 * 60);

        s.Update(Thu, 22 * 60); // first segment dropped two days later
        Assert.Equal((At(Thu, 22), At(Thu.AddDays(1), 2)), (s.Start, s.End));
        s.Commit();
        Assert.Equal(TimeSpan.FromHours(4), h.Stored("Trip").End - h.Stored("Trip").Start);
    }

    [Fact]
    public void All_day_events_move_by_days_only()
    {
        var h = new Harness();
        h.Add("Holiday", Tue.ToDateTime(TimeOnly.MinValue), Tue.ToDateTime(TimeOnly.MinValue), allDay: true);
        var s = Begin(h, h.Item("Holiday"), DragKind.Move, 300);
        s.Update(Thu, 900);
        Assert.Equal((Thu.ToDateTime(TimeOnly.MinValue), Thu.ToDateTime(TimeOnly.MinValue)), (s.Start, s.End));
        Assert.True(s.Commit());
        Assert.Equal(Thu, h.Item("Holiday").Date);
    }

    [Fact]
    public void Resizing_the_end_snaps_and_respects_the_minimum_and_the_end_of_day()
    {
        var h = new Harness();
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));
        var s = Begin(h, h.Item("Alpha"), DragKind.ResizeEnd, 660);

        s.Update(Tue, 700);
        Assert.Equal((At(Tue, 10), At(Tue, 11, 45)), (s.Start, s.End));

        s.Update(Tue, 100); // far above the start: shrinks to one step, never inverts
        Assert.Equal(At(Tue, 10, 15), s.End);

        s.Update(Tue, 5000); // far below: stops at midnight
        Assert.Equal(At(Wed, 0), s.End);
        Assert.Equal("10:00 AM – 12:00 AM", s.PreviewLabel.Replace('\u202f', ' '));

        s.Update(Tue, 700);
        Assert.True(s.Commit());
        Assert.Equal(At(Tue, 11, 45), h.Stored("Alpha").End);
        Assert.Equal(At(Tue, 10), h.Stored("Alpha").Start);
    }

    [Fact]
    public void Resizing_the_start_keeps_the_end_fixed()
    {
        var h = new Harness { SnapMinutes = 30 };
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));
        var s = Begin(h, h.Item("Alpha"), DragKind.ResizeStart, 600);

        s.Update(Tue, 600 - 90);
        Assert.Equal((At(Tue, 8, 30), At(Tue, 11)), (s.Start, s.End));

        s.Update(Tue, 600 + 600); // past the end: leaves one step
        Assert.Equal(At(Tue, 10, 30), s.Start);

        s.Update(Tue, -2000);
        Assert.Equal(At(Tue, 0), s.Start);
    }

    [Fact]
    public void Resizing_is_refused_where_it_makes_no_sense()
    {
        var h = new Harness();
        h.Add("Holiday", Tue.ToDateTime(TimeOnly.MinValue), Tue.ToDateTime(TimeOnly.MinValue), allDay: true);
        h.Add("Trip", At(Tue, 22), At(Thu, 2));
        Assert.Null(h.Page.BeginDrag(h.Item("Holiday"), DragKind.ResizeEnd, 0));
        Assert.Null(h.Page.BeginDrag(h.Item("Trip", Tue), DragKind.ResizeEnd, 0)); // not the last day
        Assert.Null(h.Page.BeginDrag(h.Item("Trip", Wed), DragKind.ResizeStart, 0)); // not the first day
        Assert.NotNull(h.Page.BeginDrag(h.Item("Trip", Thu), DragKind.ResizeEnd, 0));

        var month = new Harness(CalendarViewMode.Month);
        month.Add("Alpha", At(Tue, 10), At(Tue, 11));
        Assert.Null(month.Page.BeginDrag(month.Item("Alpha"), DragKind.ResizeEnd, 0));
    }

    [Fact]
    public void Cancelling_changes_nothing()
    {
        var h = new Harness();
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));
        var item = h.Item("Alpha");
        var s = Begin(h, item, DragKind.Move, 600);
        s.Update(Thu, 900);
        Assert.True(item.IsDragging);
        Assert.True(h.Page.IsDragging);

        h.Page.CancelDrag();

        Assert.False(item.IsDragging);
        Assert.False(h.Page.IsDragging);
        Assert.False(s.Commit()); // a finished session can't be committed
        Assert.Equal(0, h.Applied);
        Assert.Equal((At(Tue, 10), At(Tue, 11)), (h.Stored("Alpha").Start, h.Stored("Alpha").End));
    }

    [Fact]
    public void Dropping_outside_any_target_or_without_moving_changes_nothing()
    {
        var h = new Harness();
        h.Add("Alpha", At(Tue, 10), At(Tue, 11));

        var outside = Begin(h, h.Item("Alpha"), DragKind.Move, 600);
        outside.Update(Thu, 900);
        outside.Update(null, 900); // pointer left the grid
        Assert.False(outside.HasTarget);
        Assert.False(outside.Commit());

        var still = Begin(h, h.Item("Alpha"), DragKind.Move, 600);
        still.Update(Tue, 603); // wobble smaller than half a step
        Assert.False(still.Changed);
        Assert.False(still.Commit());
        Assert.Equal(0, h.Applied);
    }

    [Fact]
    public void A_plain_click_is_not_a_drag()
    {
        Assert.False(EventDragSession.ExceedsThreshold(1, 1));
        Assert.False(EventDragSession.ExceedsThreshold(0, 3));
        Assert.True(EventDragSession.ExceedsThreshold(4, 0));
        Assert.True(EventDragSession.ExceedsThreshold(3, 3));
    }

    [Fact]
    public void Dropping_onto_an_overlapping_event_lays_both_out_side_by_side()
    {
        var h = new Harness();
        h.Add("First", At(Tue, 10), At(Tue, 11));
        h.Add("Second", At(Tue, 14), At(Tue, 15));
        Assert.Equal(1, h.Item("Second").Columns);

        var s = Begin(h, h.Item("Second"), DragKind.Move, 14 * 60);
        s.Update(Tue, 10 * 60 + 30);
        s.Commit();

        var (a, b) = (h.Item("First"), h.Item("Second"));
        Assert.Equal(At(Tue, 10, 30), h.Stored("Second").Start);
        Assert.Equal(2, a.Columns);
        Assert.Equal(2, b.Columns);
        Assert.NotEqual(a.Column, b.Column);
    }

    [Fact]
    public void Day_view_is_a_single_column_time_grid_that_supports_dragging()
    {
        var h = new Harness(CalendarViewMode.Day);
        Assert.Single(h.Page.WeekDays);
        Assert.True(h.Page.IsTimeGrid);
        h.Add("Alpha", At(Tue, 9), At(Tue, 10));
        var s = Begin(h, h.Item("Alpha"), DragKind.Move, 540);
        s.Update(Tue, 540 + 120);
        s.Commit();
        Assert.Equal(At(Tue, 11), h.Stored("Alpha").Start);
    }

    [Fact]
    public void Dragging_a_sample_event_turns_it_into_an_editable_copy_and_selects_it()
    {
        var vm = new MainViewModel();
        vm.SelectView(CalendarViewMode.Week);
        var page = (CalendarPageViewModel)vm.CurrentPage;
        var original = page.WeekDays.SelectMany(d => d.Timed).First();
        var target = page.WeekDays.First(d => d.Date != original.Date).Date;

        var s = page.BeginDrag(original, DragKind.Move, original.StartMinutes)!;
        s.Update(target, original.StartMinutes + 60);
        Assert.True(s.Commit());

        var after = (CalendarPageViewModel)vm.CurrentPage;
        var moved = after.WeekDays.SelectMany(d => d.Timed)
            .Single(e => e.OwnerId is not null && e.Title == original.Title && e.Date == target);
        Assert.Equal(original.StartMinutes + 60, moved.StartMinutes);
        Assert.Equal(moved, after.SelectedEvent);
        Assert.DoesNotContain(after.WeekDays.SelectMany(d => d.Timed),
            e => e.OwnerId is null && e.Title == original.Title && e.Date == original.Date && e.StartMinutes == original.StartMinutes);
    }

    [Fact]
    public void Escape_cancels_a_drag_and_other_shortcuts_wait_until_it_ends()
    {
        var vm = new MainViewModel();
        var keys = new ShortcutDispatcher(vm);
        vm.SelectView(CalendarViewMode.Week);
        var page = (CalendarPageViewModel)vm.CurrentPage;
        var item = page.WeekDays.SelectMany(d => d.Timed).First();
        var s = page.BeginDrag(item, DragKind.Move, item.StartMinutes)!;
        s.Update(page.WeekDays[^1].Date, item.StartMinutes + 30);

        Assert.True(vm.IsDragging);
        Assert.True(keys.Handle(Key.N, KeyModifiers.Control, new ShortcutContext(false, false)));
        Assert.False(vm.Editor.IsOpen);
        Assert.True(vm.IsDragging);

        Assert.True(keys.Handle(Key.Escape, KeyModifiers.None, new ShortcutContext(false, false)));
        Assert.False(vm.IsDragging);
        Assert.False(item.IsDragging);
        Assert.Null(((CalendarPageViewModel)vm.CurrentPage).Drag);
        Assert.All(((CalendarPageViewModel)vm.CurrentPage).WeekDays.SelectMany(d => d.Timed), e => Assert.Null(e.OwnerId));
    }
}
