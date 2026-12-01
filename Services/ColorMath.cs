using System.Windows.Media;

namespace FluentDialogs.Services;

/// <summary>
/// Small color helpers used to derive theme tokens (accent states, contrast text, subtle tints).
/// </summary>
internal static class ColorMath
{
    /// <summary>WCAG 2.x relative luminance (0 = black, 1 = white).</summary>
    public static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }

    /// <summary>WCAG contrast ratio between two colors (1 to 21).</summary>
    public static double ContrastRatio(Color a, Color b)
    {
        var la = RelativeLuminance(a);
        var lb = RelativeLuminance(b);
        var (light, dark) = la > lb ? (la, lb) : (lb, la);
        return (light + 0.05) / (dark + 0.05);
    }

    /// <summary>Returns black or white, whichever reads better on <paramref name="background"/>.</summary>
    public static Color ReadableOn(Color background) =>
        ContrastRatio(background, Colors.White) >= ContrastRatio(background, Colors.Black)
            ? Colors.White
            : Colors.Black;

    /// <summary>Whether a surface color is light (used to pick light/dark derivations).</summary>
    public static bool IsLight(Color c) => RelativeLuminance(c) > 0.4;

    /// <summary>
    /// Composites <paramref name="foreground"/> at <paramref name="amount"/> opacity over
    /// <paramref name="background"/> (amount 1 = foreground, 0 = background).
    /// </summary>
    public static Color Blend(Color foreground, Color background, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromArgb(
            255,
            (byte)Math.Round((foreground.R * amount) + (background.R * (1 - amount))),
            (byte)Math.Round((foreground.G * amount) + (background.G * (1 - amount))),
            (byte)Math.Round((foreground.B * amount) + (background.B * (1 - amount))));
    }

    /// <summary>Moves a color toward white by <paramref name="amount"/> (0–1).</summary>
    public static Color Lighten(Color c, double amount) => Blend(Colors.White, c, amount);

    /// <summary>Moves a color toward black by <paramref name="amount"/> (0–1).</summary>
    public static Color Darken(Color c, double amount) => Blend(Colors.Black, c, amount);

    /// <summary>
    /// Lightens <paramref name="color"/> until it reaches <paramref name="minContrast"/> against
    /// <paramref name="background"/> (or darkens, for light backgrounds).
    /// </summary>
    public static Color EnsureContrast(Color color, Color background, double minContrast)
    {
        var lighten = !IsLight(background);
        var result = color;
        for (var i = 0; i < 20 && ContrastRatio(result, background) < minContrast; i++)
        {
            result = lighten ? Lighten(result, 0.12) : Darken(result, 0.12);
        }

        return result;
    }
}
