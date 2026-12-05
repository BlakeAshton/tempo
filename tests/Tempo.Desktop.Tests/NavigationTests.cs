using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Tests;

public class NavigationTests
{
    [Fact]
    public void StartsOnMonth()
    {
        var vm = new MainViewModel();
        Assert.Equal(CalendarViewMode.Month, vm.Selected.Mode);
        Assert.Equal(CalendarViewMode.Month, ((CalendarPageViewModel)vm.CurrentPage).Mode);
    }

    [Fact]
    public void SelectingItem_ChangesPageAndRaisesNotification()
    {
        var vm = new MainViewModel();
        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        vm.Selected = vm.Items.Single(i => i.Mode == CalendarViewMode.Week);

        Assert.Equal(CalendarViewMode.Week, ((CalendarPageViewModel)vm.CurrentPage).Mode);
        Assert.Contains(nameof(MainViewModel.CurrentPage), raised);
    }

    [Fact]
    public void SelectingNull_IsIgnored()
    {
        var vm = new MainViewModel();
        var before = vm.Selected;
        vm.Selected = null!;
        Assert.Same(before, vm.Selected);
    }
}
