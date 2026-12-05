using System.Runtime.InteropServices;

namespace Tempo.Desktop.Views;

/// <summary>Reads the Windows "Show animations in Windows" preference (SPI_GETCLIENTAREAANIMATION).</summary>
internal static class Motion
{
    private const uint SpiGetClientAreaAnimation = 0x1042;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint winIni);

    public static bool Reduced =>
        OperatingSystem.IsWindows() && SystemParametersInfo(SpiGetClientAreaAnimation, 0, out var on, 0) && !on;
}
