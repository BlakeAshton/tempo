using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Tempo.Desktop.ViewModels;

public sealed record EventColor(IBrush Accent, IBrush Tint, IBrush AllDayFill, IBrush Text);

// Muted hues chosen to sit beside the lavender palette without competing with the purple action colour.
public static class EventPalette
{
    private static EventColor Make(string accent, string text)
    {
        var c = Color.Parse(accent);
        return new EventColor(
            new ImmutableSolidColorBrush(c),
            new ImmutableSolidColorBrush(Color.FromArgb(0x33, c.R, c.G, c.B)),
            new ImmutableSolidColorBrush(Color.FromArgb(0x66, c.R, c.G, c.B)),
            new ImmutableSolidColorBrush(Color.Parse(text)));
    }

    public static readonly IReadOnlyList<EventColor> Colors =
    [
        Make("#A58BD6", "#4B3A82"), // lilac
        Make("#7FAF9E", "#2F5C4D"), // sage
        Make("#D98FA3", "#7A3347"), // rose
        Make("#7FA6D6", "#2F4F7E"), // sky
        Make("#E3A978", "#7A4A1F"), // apricot
        Make("#8F98BD", "#3E4670"), // slate
    ];

    public static EventColor Get(int index) => Colors[index % Colors.Count];
}
