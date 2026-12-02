namespace FluentDialogs.Enums;

/// <summary>
/// Specifies why a dialog closed, or is about to close.
/// </summary>
public enum CloseReason
{
    /// <summary>
    /// The dialog has not closed yet.
    /// </summary>
    None,

    /// <summary>
    /// The user clicked a footer button.
    /// </summary>
    Button,

    /// <summary>
    /// The user pressed Enter, which clicked the default button.
    /// </summary>
    DefaultKey,

    /// <summary>
    /// The user pressed Escape.
    /// </summary>
    Escape,

    /// <summary>
    /// The user clicked the close (X) button in the header.
    /// </summary>
    CloseButton,

    /// <summary>
    /// The window was closed some other way: Alt+F4, the system menu, or <c>Window.Close()</c> from code.
    /// </summary>
    External,

    /// <summary>
    /// The auto-close timeout (<c>TimeoutSeconds</c>) expired.
    /// </summary>
    Timeout,

    /// <summary>
    /// <c>MessageBoxOptions.CancellationToken</c> was cancelled.
    /// </summary>
    Cancellation
}
