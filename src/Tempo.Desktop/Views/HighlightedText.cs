using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Tempo.Desktop.ViewModels;

namespace Tempo.Desktop.Views;

/// <summary>A TextBlock that renders matched runs in the accent colour and semi-bold weight.</summary>
public sealed class HighlightedText : TextBlock
{
    public static readonly StyledProperty<IReadOnlyList<TextRun>?> RunsProperty =
        AvaloniaProperty.Register<HighlightedText, IReadOnlyList<TextRun>?>(nameof(Runs));

    static HighlightedText() => RunsProperty.Changed.AddClassHandler<HighlightedText>((t, _) => t.Rebuild());

    public IReadOnlyList<TextRun>? Runs
    {
        get => GetValue(RunsProperty);
        set => SetValue(RunsProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TextBlock);

    private void Rebuild()
    {
        Inlines?.Clear();
        if (Runs is null) return;
        var accent = this.TryFindResource("ActionBrush", ActualThemeVariant, out var b) ? b as IBrush : null;
        var tint = this.TryFindResource("AccentTintBrush", ActualThemeVariant, out var t) ? t as IBrush : null;
        Inlines ??= new InlineCollection();
        foreach (var r in Runs)
        {
            var run = new Run(r.Text);
            if (r.IsMatch)
            {
                run.FontWeight = FontWeight.SemiBold;
                if (accent is not null) run.Foreground = accent;
                if (tint is not null) run.Background = tint;
            }
            Inlines.Add(run);
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Rebuild();
    }
}
