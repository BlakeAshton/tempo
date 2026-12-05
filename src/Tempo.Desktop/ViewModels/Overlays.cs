using System.Globalization;
using System.Windows.Input;
using Avalonia.Media;
using Tempo.Desktop.Sample;

namespace Tempo.Desktop.ViewModels;

public interface IOverlay : System.ComponentModel.INotifyPropertyChanged
{
    bool IsOpen { get; }
    void Close();
}

public sealed class ConfirmViewModel : ViewModelBase, IOverlay
{
    private Action? _onConfirm;
    private bool _isOpen;

    public ConfirmViewModel()
    {
        AcceptCommand = new RelayCommand(Accept);
        CancelCommand = new RelayCommand(Close);
    }

    public string Title { get; private set; } = "";
    public string Message { get; private set; } = "";
    public string ConfirmText { get; private set; } = "Confirm";
    public ICommand AcceptCommand { get; }
    public ICommand CancelCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        private set => Set(ref _isOpen, value);
    }

    public void Ask(string title, string message, string confirmText, Action onConfirm)
    {
        (Title, Message, ConfirmText, _onConfirm) = (title, message, confirmText, onConfirm);
        OnChanged(nameof(Title));
        OnChanged(nameof(Message));
        OnChanged(nameof(ConfirmText));
        IsOpen = true;
    }

    public void Accept()
    {
        var action = _onConfirm;
        IsOpen = false;
        action?.Invoke();
    }

    public void Close() => IsOpen = false;
}

public sealed record ShortcutRow(string Label, IReadOnlyList<string> Keys);
public sealed record ShortcutGroup(string Title, IReadOnlyList<ShortcutRow> Rows);

public sealed class SettingsViewModel : ViewModelBase, IOverlay
{
    private bool _isOpen;

    public SettingsViewModel()
    {
        CloseCommand = new RelayCommand(Close);
        ShortcutGroups = Shortcuts.All
            .GroupBy(s => s.Group)
            .Select(g => new ShortcutGroup(g.Key, g.Select(s => new ShortcutRow(s.Label, s.KeyParts)).ToList()))
            .ToList();
    }

    public IReadOnlyList<ShortcutGroup> ShortcutGroups { get; }
    public ICommand CloseCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        private set => Set(ref _isOpen, value);
    }

    public void Open() => IsOpen = true;
    public void Close() => IsOpen = false;
}

public sealed record SearchResult(string Title, DateOnly Date, string TimeText, IBrush Accent)
{
    public string DateText => Date.ToString("ddd, MMM d, yyyy", CultureInfo.CurrentCulture);
}

public sealed class SearchViewModel : ViewModelBase, IOverlay
{
    private const int Radius = 365;
    private const int MaxResults = 40;

    private readonly ISampleEventSource _source;
    private readonly Func<DateOnly> _anchor;
    private readonly Action<DateOnly> _go;
    private IReadOnlyList<SampleEvent> _pool = [];
    private IReadOnlyList<SearchResult> _results = [];
    private SearchResult? _selected;
    private string _query = "";
    private bool _isOpen;

    public SearchViewModel(ISampleEventSource source, Func<DateOnly> anchor, Action<DateOnly> go)
    {
        (_source, _anchor, _go) = (source, anchor, go);
        CloseCommand = new RelayCommand(Close);
    }

    public ICommand CloseCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        private set => Set(ref _isOpen, value);
    }

    public string Query
    {
        get => _query;
        set { if (Set(ref _query, value ?? "")) Refilter(); }
    }

    public IReadOnlyList<SearchResult> Results
    {
        get => _results;
        private set { Set(ref _results, value); OnChanged(nameof(ShowEmpty)); OnChanged(nameof(EmptyText)); }
    }

    public SearchResult? SelectedResult
    {
        get => _selected;
        set => Set(ref _selected, value);
    }

    public bool ShowEmpty => Results.Count == 0;
    public string EmptyText => string.IsNullOrWhiteSpace(_query) ? "Type to search your events" : "No matching events";

    // Events within a year either side of the date being viewed are searched.
    public void Open()
    {
        var a = _anchor();
        _pool = _source.GetEvents(a.AddDays(-Radius), a.AddDays(Radius));
        _query = "";
        OnChanged(nameof(Query));
        Refilter();
        IsOpen = true;
    }

    public void Close() => IsOpen = false;

    public void Move(int delta)
    {
        if (Results.Count == 0) return;
        var i = _selected is null ? -1 : Results.ToList().IndexOf(_selected);
        SelectedResult = Results[Math.Clamp(i + delta, 0, Results.Count - 1)];
    }

    public void ActivateSelected()
    {
        if ((_selected ?? Results.FirstOrDefault()) is { } r) Activate(r);
    }

    public void Activate(SearchResult result)
    {
        Close();
        _go(result.Date);
    }

    private void Refilter()
    {
        var q = _query.Trim();
        if (q.Length == 0)
        {
            Results = [];
            SelectedResult = null;
            return;
        }
        var anchor = _anchor();
        Results = _pool
            .Where(e => e.Title.Contains(q, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(e => Math.Abs(e.Date.DayNumber - anchor.DayNumber)).ThenBy(e => e.Start)
            .Take(MaxResults)
            .Select(e => new SearchResult(e.Title, e.Date,
                e.IsAllDay ? "All day" : e.Start.ToString("h:mm tt", CultureInfo.CurrentCulture),
                EventPalette.Get(e.Palette).Accent))
            .ToList();
        SelectedResult = Results.FirstOrDefault();
    }
}
