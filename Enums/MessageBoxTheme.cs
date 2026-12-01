namespace FluentDialogs.Enums;

/// <summary>
/// Specifies the theme to apply to message box dialogs.
/// </summary>
public enum MessageBoxTheme
{
    /// <summary>
    /// Light theme with light background and dark text.
    /// </summary>
    Light,

    /// <summary>
    /// Dark theme with dark background and light text.
    /// </summary>
    Dark,

    /// <summary>
    /// Follows the Windows app mode (Settings › Personalization › Colors) and switches
    /// between <see cref="Light"/> and <see cref="Dark"/> live when the user changes it.
    /// </summary>
    System
}
