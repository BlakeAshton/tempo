using System.Globalization;
using System.Windows.Input;
using Avalonia.Media;
using Tempo.Desktop.Sample;

namespace Tempo.Desktop.ViewModels;

public sealed class EventItem : ViewModelBase
{
    private bool _isSelected;

    public EventItem(SampleEvent source, Action<EventItem> onSelect)
    {
        Title = source.Title;
        OwnerId = source.OwnerId;
        IsAllDay = source.IsAllDay;
        StartMinutes = (int)source.Start.ToTimeSpan().TotalMinutes;
        EndMinutes = (int)source.End.ToTimeSpan().TotalMinutes;
        var color = EventPalette.Get(source.Palette);
        Accent = color.Accent;
        TextBrush = color.Text;
        Fill = IsAllDay ? color.AllDayFill : color.Tint;
        ShortTime = IsAllDay ? "" : Compact(source.Start);
        TimeText = IsAllDay ? "All day" : $"{Clock(source.Start)} – {Clock(source.End)}";
        Height = Math.Max((EndMinutes - StartMinutes) * CalendarMath.HourHeight / 60 - 2, 22);
        Top = StartMinutes * CalendarMath.HourHeight / 60 + 1;
        SelectCommand = new RelayCommand(() => onSelect(this));
    }

    public string Title { get; }
    /// <summary>Set only for events created in the app; sample events are read-only.</summary>
    public Guid? OwnerId { get; }
    public bool IsAllDay { get; }
    public int StartMinutes { get; }
    public int EndMinutes { get; }
    public IBrush Accent { get; }
    public IBrush Fill { get; }
    public IBrush TextBrush { get; }
    public string ShortTime { get; }
    public string TimeText { get; }
    public double Top { get; }
    public double Height { get; }
    public bool ShowTimeLine => Height >= 40;
    public ICommand SelectCommand { get; }

    // Assigned by the page after overlap layout.
    public int Column { get; set; }
    public int Columns { get; set; } = 1;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    private static string Clock(TimeOnly t) => t.ToString("h:mm tt", CultureInfo.CurrentCulture);

    // "9a", "9:30a": compact enough for month chips.
    private static string Compact(TimeOnly t)
    {
        var h = t.Hour % 12 == 0 ? 12 : t.Hour % 12;
        var suffix = t.Hour < 12 ? "a" : "p";
        return t.Minute == 0 ? $"{h}{suffix}" : $"{h}:{t.Minute:00}{suffix}";
    }
}
