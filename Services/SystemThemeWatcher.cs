using System.Diagnostics;
using System.Windows.Media;
using Microsoft.Win32;

namespace FluentDialogs.Services;

/// <summary>
/// Reads the Windows app mode (light/dark) and accent color, and reports changes.
/// </summary>
internal sealed class SystemThemeWatcher : IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    private const string DwmKey = @"Software\Microsoft\Windows\DWM";

    private bool _subscribed;

    /// <summary>Raised (on a background thread) when the app mode or accent color may have changed.</summary>
    public event EventHandler? Changed;

    /// <summary>Returns true when Windows apps are set to dark mode.</summary>
    public static bool IsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FluentDialogs] Could not read app mode: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Returns the Windows accent color shade that Fluent uses for accent fills in the given mode,
    /// or null when it cannot be read.
    /// </summary>
    public static Color? GetAccentColor(bool darkMode)
    {
        try
        {
            // AccentPalette: 8 RGBA entries, light3 → dark3. Fluent uses Dark1 (index 4) on light
            // backgrounds and Light2 (index 1) on dark backgrounds.
            using (var key = Registry.CurrentUser.OpenSubKey(AccentKey))
            {
                if (key?.GetValue("AccentPalette") is byte[] { Length: >= 32 } palette)
                {
                    var i = (darkMode ? 1 : 4) * 4;
                    return Color.FromRgb(palette[i], palette[i + 1], palette[i + 2]);
                }
            }

            // Fallback: DWM accent color stored as 0xAABBGGRR.
            using (var key = Registry.CurrentUser.OpenSubKey(DwmKey))
            {
                if (key?.GetValue("AccentColor") is int abgr)
                {
                    var color = Color.FromRgb((byte)(abgr & 0xFF), (byte)((abgr >> 8) & 0xFF), (byte)((abgr >> 16) & 0xFF));
                    return darkMode ? ColorMath.Lighten(color, 0.35) : color;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FluentDialogs] Could not read accent color: {ex.Message}");
        }

        return null;
    }

    /// <summary>Starts listening for Windows personalization changes.</summary>
    public void Start()
    {
        if (_subscribed)
        {
            return;
        }

        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        _subscribed = true;
    }

    /// <summary>Stops listening.</summary>
    public void Stop()
    {
        if (!_subscribed)
        {
            return;
        }

        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _subscribed = false;
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => Stop();
}
