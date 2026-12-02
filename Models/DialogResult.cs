using System.Windows;

namespace FluentDialogs.Models;

/// <summary>
/// Represents the result of a dialog with additional data.
/// </summary>
/// <remarks>
/// This class extends the standard MessageBoxResult to include additional
/// information such as checkbox state, input text, or selected items.
/// </remarks>
public class DialogResult
{
    /// <summary>
    /// Gets the button result (OK, Cancel, Yes, No, etc.).
    /// </summary>
    public MessageBoxResult Result { get; init; } = MessageBoxResult.None;

    /// <summary>
    /// Gets the state of the checkbox if one was displayed.
    /// </summary>
    public bool IsChecked { get; init; }

    /// <summary>
    /// Gets the input text if an input field was displayed.
    /// </summary>
    public string? InputText { get; init; }

    /// <summary>
    /// Gets the selected item if a selection list was displayed.
    /// </summary>
    public object? SelectedItem { get; init; }

    /// <summary>
    /// Gets the index of the selected item if a selection list was displayed.
    /// Returns -1 if no selection was made.
    /// </summary>
    public int SelectedIndex { get; init; } = -1;

    /// <summary>
    /// Gets the selected dropdown item if a dropdown was displayed.
    /// </summary>
    public object? DropdownSelectedItem { get; init; }

    /// <summary>
    /// Gets the index of the selected dropdown item.
    /// Returns -1 if no selection was made.
    /// </summary>
    public int DropdownSelectedIndex { get; init; } = -1;

    /// <summary>
    /// Gets a value indicating whether the dialog was closed due to timeout.
    /// </summary>
    public bool TimedOut { get; init; }

    /// <summary>
    /// Gets a value indicating whether the dialog was closed through
    /// <see cref="MessageBoxOptions.CancellationToken"/> rather than by the user.
    /// It is <c>false</c> when the user pressed Escape, the close button or a Cancel button;
    /// use <see cref="CloseReason"/> to tell those apart.
    /// </summary>
    public bool WasCancelled { get; init; }

    /// <summary>
    /// Gets the definition of the button that produced the result.
    /// </summary>
    /// <remarks>
    /// This is the clicked button, or the dismiss button when the user pressed Escape, clicked the
    /// close (X) button or pressed Alt+F4: the button marked <see cref="MessageBoxButtonDefinition.IsCancel"/>,
    /// or the only button. It is <c>null</c> after a timeout or cancellation, and on dismiss when no
    /// button is the cancel button. Useful with custom buttons that share the same <see cref="MessageBoxResult"/>.
    /// </remarks>
    public MessageBoxButtonDefinition? ClickedButton { get; init; }

    /// <summary>
    /// Gets why the dialog closed (or, inside <see cref="MessageBoxOptions.CanCloseAsync"/>,
    /// why it is about to close).
    /// </summary>
    public FluentDialogs.Enums.CloseReason CloseReason { get; init; }

    /// <summary>
    /// Creates a DialogResult from a simple MessageBoxResult.
    /// </summary>
    /// <param name="result">The message box result.</param>
    /// <returns>A new DialogResult instance.</returns>
    public static DialogResult FromResult(MessageBoxResult result) => new() { Result = result };

    /// <summary>
    /// Implicitly converts a DialogResult to a MessageBoxResult.
    /// </summary>
    /// <param name="dialogResult">The dialog result.</param>
    public static implicit operator MessageBoxResult(DialogResult dialogResult) => dialogResult.Result;
}
