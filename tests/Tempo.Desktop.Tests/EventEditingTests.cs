using Avalonia.Input;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Tests;

public class EventEditingTests
{
    private static MainViewModel Create(CalendarViewMode mode)
    {
        var vm = new MainViewModel();
        vm.SelectView(mode);
        return vm;
    }

    private static CalendarPageViewModel Page(MainViewModel vm) => (CalendarPageViewModel)vm.CurrentPage;

    private static IEnumerable<EventItem> Items(MainViewModel vm) =>
        Page(vm).WeekDays.SelectMany(d => d.Timed.Concat(d.AllDay)).Concat(Page(vm).MonthCells.SelectMany(c => c.VisibleEvents));

    private static EventItem Find(MainViewModel vm, Guid id) => Items(vm).First(e => e.OwnerId == id);

    // All-day events always sort first, so they stay visible in a Month cell and in every other view.
    private static Guid CreateAllDay(MainViewModel vm, string title)
    {
        vm.Editor.Open(DateOnly.FromDateTime(DateTime.Today));
        vm.Editor.Title = title;
        vm.Editor.IsAllDay = true;
        vm.Editor.SaveCommand.Execute(null);
        return vm.Editor.LastSavedId!.Value;
    }

    public static TheoryData<CalendarViewMode> AllViews => new() { CalendarViewMode.Month, CalendarViewMode.Week, CalendarViewMode.Day };

    [Theory, MemberData(nameof(AllViews))]
    public void A_saved_event_is_selected(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Fresh");
        Assert.Equal(id, Page(vm).SelectedEvent?.OwnerId);
        Assert.True(Find(vm, id).IsSelected);
    }

    [Theory, MemberData(nameof(AllViews))]
    public void Double_click_selects_and_opens_even_after_click_toggling(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Double");
        Page(vm).ClearSelection();
        var item = Find(vm, id);

        // A real double-click delivers two clicks (select, then deselect) before the gesture arrives.
        item.SelectCommand.Execute(null);
        item.SelectCommand.Execute(null);
        Assert.Null(Page(vm).SelectedEvent);

        Page(vm).Open(item);
        Assert.True(vm.Editor.IsOpen);
        Assert.Equal("Double", vm.Editor.Title);
        Assert.Same(item, Page(vm).SelectedEvent);
    }

    [Theory, MemberData(nameof(AllViews))]
    public void Editing_dates_and_text_keeps_the_event_selected(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Original");
        var tomorrow = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

        vm.Edit(Find(vm, id));
        vm.Editor.Title = "Renamed";
        vm.Editor.Location = "Cafe";
        vm.Editor.Description = "Bring notes";
        vm.Editor.StartDate = tomorrow.ToDateTime(TimeOnly.MinValue);
        vm.Editor.SaveCommand.Execute(null);

        var item = Find(vm, id);
        Assert.Equal("Renamed", item.Title);
        Assert.Equal(tomorrow, item.Date);
        Assert.Same(item, Page(vm).SelectedEvent);
        Assert.DoesNotContain(Items(vm), e => e.Title == "Original");

        vm.Edit(item);
        Assert.Equal("Cafe", vm.Editor.Location);
        Assert.Equal("Bring notes", vm.Editor.Description);
        Assert.True(vm.Editor.IsEditing);
    }

    [Theory]
    [InlineData(CalendarViewMode.Week)]
    [InlineData(CalendarViewMode.Day)]
    public void Editing_times_updates_the_timed_chip(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Meeting");

        vm.Edit(Find(vm, id));
        vm.Editor.IsAllDay = false;
        vm.Editor.StartTime = new TimeOnly(10, 0);
        vm.Editor.EndTime = new TimeOnly(11, 30);
        vm.Editor.SaveCommand.Execute(null);

        var item = Find(vm, id);
        Assert.False(item.IsAllDay);
        Assert.Equal((600, 690), (item.StartMinutes, item.EndMinutes));
        Assert.Same(item, Page(vm).SelectedEvent);
    }

    [Fact]
    public void An_invalid_edit_cannot_be_saved_and_changes_nothing()
    {
        var vm = Create(CalendarViewMode.Week);
        var id = CreateAllDay(vm, "Stable");
        vm.Edit(Find(vm, id));
        vm.Editor.Title = "   ";
        Assert.False(vm.Editor.CanSave);
        vm.Editor.SaveCommand.Execute(null);
        vm.Editor.Close();
        Assert.Equal("Stable", Find(vm, id).Title);
    }

    [Theory, MemberData(nameof(AllViews))]
    public void Duplicate_makes_an_independent_selected_copy(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Twin");

        vm.Duplicate(Find(vm, id));

        var twins = Items(vm).Where(e => e.Title == "Twin").ToList();
        Assert.Equal(2, twins.Count);
        var copy = Page(vm).SelectedEvent!;
        Assert.NotEqual(id, copy.OwnerId);
        Assert.Equal("Twin", copy.Title);

        // Changing the copy must not touch the original.
        vm.SetColor(copy, 5);
        Assert.NotEqual(5, Find(vm, id).Palette);
    }

    [Fact]
    public void Duplicating_a_sample_event_keeps_the_original()
    {
        var vm = Create(CalendarViewMode.Week);
        var sample = Items(vm).First(e => e.OwnerId is null && !e.IsAllDay);
        var before = Items(vm).Count();
        vm.Duplicate(sample);
        Assert.Equal(before + 1, Items(vm).Count());
        Assert.NotNull(Page(vm).SelectedEvent?.OwnerId);
    }

    [Theory, MemberData(nameof(AllViews))]
    public void Delete_needs_confirmation(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Doomed");

        vm.RequestDelete(Find(vm, id));
        Assert.True(vm.Confirm.IsOpen);
        Assert.Contains(Items(vm), e => e.OwnerId == id);

        vm.Confirm.Close();
        Assert.Contains(Items(vm), e => e.OwnerId == id);

        vm.RequestDelete(Find(vm, id));
        vm.Confirm.Accept();
        Assert.DoesNotContain(Items(vm), e => e.OwnerId == id);
        Assert.Null(Page(vm).SelectedEvent);
    }

    [Fact]
    public void Deleting_a_sample_event_hides_it_for_good()
    {
        var vm = Create(CalendarViewMode.Week);
        var sample = Items(vm).First(e => e.OwnerId is null && !e.IsAllDay);
        var before = Items(vm).Count();

        vm.RequestDelete(sample);
        vm.Confirm.Accept();
        Assert.Equal(before - 1, Items(vm).Count());

        vm.Move(1);
        vm.Move(-1);
        Assert.Equal(before - 1, Items(vm).Count());
    }

    [Theory, MemberData(nameof(AllViews))]
    public void Colour_and_calendar_changes_apply_and_stay_selected(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Tinted");
        var work = vm.Editor.Calendars.First(c => c.Name == "Work");

        vm.SetColor(Find(vm, id), 5);
        Assert.Equal(5, Find(vm, id).Palette);
        Assert.Same(Find(vm, id), Page(vm).SelectedEvent);

        // Moving to another calendar means the event takes that calendar's colour again.
        vm.SetCalendar(Find(vm, id), work);
        Assert.Equal(work.Palette, Find(vm, id).Palette);
        Assert.Equal(work, vm.CalendarOf(Find(vm, id)));
        Assert.Same(Find(vm, id), Page(vm).SelectedEvent);
    }

    [Fact]
    public void The_editor_saves_a_chosen_colour_and_resets_it_when_the_calendar_changes()
    {
        var vm = Create(CalendarViewMode.Week);
        var id = CreateAllDay(vm, "Picked");

        vm.Edit(Find(vm, id));
        vm.Editor.Swatches[4].PickCommand.Execute(null);
        Assert.True(vm.Editor.Swatches[4].IsSelected);
        vm.Editor.SaveCommand.Execute(null);
        Assert.Equal(4, Find(vm, id).Palette);

        vm.Edit(Find(vm, id));
        Assert.True(vm.Editor.Swatches[4].IsSelected);
        vm.Editor.SelectedCalendar = vm.Editor.Calendars[1];
        Assert.True(vm.Editor.Swatches[vm.Editor.Calendars[1].Palette].IsSelected);
        vm.Editor.SaveCommand.Execute(null);
        Assert.Equal(vm.Editor.Calendars[1].Palette, Find(vm, id).Palette);
    }

    [Fact]
    public void Editing_a_sample_event_replaces_it_and_cancelling_leaves_it()
    {
        var vm = Create(CalendarViewMode.Week);
        var sample = Items(vm).First(e => e.OwnerId is null && !e.IsAllDay);
        var key = (sample.Title, sample.Date, sample.StartMinutes);
        bool Original(EventItem e) => e.OwnerId is null && (e.Title, e.Date, e.StartMinutes) == key;

        vm.Edit(sample);
        vm.Editor.Close();
        Assert.Contains(Items(vm), Original);

        vm.Edit(sample);
        vm.Editor.Title = "Mine now";
        vm.Editor.SaveCommand.Execute(null);

        Assert.DoesNotContain(Items(vm), Original);
        var mine = Items(vm).Single(e => e.Title == "Mine now");
        Assert.NotNull(mine.OwnerId);
        Assert.Same(mine, Page(vm).SelectedEvent);
    }

    [Theory, MemberData(nameof(AllViews))]
    public void The_context_menu_selects_runs_one_action_and_closes(CalendarViewMode mode)
    {
        var vm = Create(mode);
        var id = CreateAllDay(vm, "Menu");
        Page(vm).ClearSelection();
        var item = Find(vm, id);

        Page(vm).OpenMenu(item, 120, 160);
        Assert.True(vm.Menu.IsOpen);
        Assert.Equal("Menu", vm.Menu.Title);
        Assert.Same(item, Page(vm).SelectedEvent);

        vm.Menu.DuplicateCommand.Execute(null);
        Assert.False(vm.Menu.IsOpen);
        Assert.Equal(2, Items(vm).Count(e => e.Title == "Menu"));

        Page(vm).OpenMenu(Find(vm, id), 10, 10);
        vm.Menu.DeleteCommand.Execute(null);
        Assert.False(vm.Menu.IsOpen);
        Assert.True(vm.Confirm.IsOpen);
    }

    [Fact]
    public void The_context_menu_reflects_current_colour_and_calendar()
    {
        var vm = Create(CalendarViewMode.Week);
        var id = CreateAllDay(vm, "Marked");
        vm.SetColor(Find(vm, id), 4);

        Page(vm).OpenMenu(Find(vm, id), 50, 50);
        Assert.True(vm.Menu.Swatches[4].IsSelected);
        Assert.Single(vm.Menu.Swatches, s => s.IsSelected);
        Assert.Equal("Personal", Assert.Single(vm.Menu.Calendars, c => c.IsCurrent).Name);

        vm.Menu.Swatches[2].PickCommand.Execute(null);
        Assert.Equal(2, Find(vm, id).Palette);
        vm.Menu.Calendars.First(c => c.Name == "Work").PickCommand.Execute(null);
        Assert.Equal(3, Find(vm, id).Palette);
    }

    [Fact]
    public void Escape_closes_the_menu_but_keeps_the_selection_and_other_popups_block_it()
    {
        var vm = Create(CalendarViewMode.Week);
        var keys = new ShortcutDispatcher(vm);
        var id = CreateAllDay(vm, "Esc");

        Page(vm).OpenMenu(Find(vm, id), 50, 50);
        Assert.True(keys.Handle(Key.Escape, KeyModifiers.None, new ShortcutContext(false, false)));
        Assert.False(vm.Menu.IsOpen);
        Assert.NotNull(Page(vm).SelectedEvent);

        vm.Editor.Open(DateOnly.FromDateTime(DateTime.Today));
        Page(vm).OpenMenu(Find(vm, id), 50, 50);
        Assert.False(vm.Menu.IsOpen);
    }

    [Fact]
    public void Ctrl_D_duplicates_the_selected_event()
    {
        var vm = Create(CalendarViewMode.Week);
        var keys = new ShortcutDispatcher(vm);
        CreateAllDay(vm, "Keyed");
        Assert.True(keys.Handle(Key.D, KeyModifiers.Control, new ShortcutContext(false, false)));
        Assert.Equal(2, Items(vm).Count(e => e.Title == "Keyed"));
    }
}
