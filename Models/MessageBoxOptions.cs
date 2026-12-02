using System.Windows;
using System.Windows.Media;
using FluentDialogs.Enums;

namespace FluentDialogs.Models;

/// <summary>
/// Specifies options for displaying a message box dialog.
/// </summary>
/// <example>
/// <code>
/// var options = new MessageBoxOptions
/// {
///     Title = "Confirm Action",
///     Message = "Are you sure you want to proceed?",
///     Icon = MessageBoxIcon.Question,
///     Buttons = MessageBoxButtons.YesNo
/// };
/// </code>
/// </example>
public class MessageBoxOptions
{
    /// <summary>
    /// Gets the title text displayed in the dialog title bar.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the main message text displayed in the dialog.
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Gets the icon displayed in the dialog.
    /// </summary>
    public MessageBoxIcon Icon { get; init; } = MessageBoxIcon.None;

    /// <summary>
    /// Gets the standard button configuration for the dialog.
    /// Cannot be used together with <see cref="CustomButtons"/>.
    /// </summary>
    public MessageBoxButtons? Buttons { get; init; }

    /// <summary>
    /// Gets the custom button definitions for the dialog.
    /// Cannot be used together with <see cref="Buttons"/>.
    /// </summary>
    public IReadOnlyList<MessageBoxButtonDefinition>? CustomButtons { get; init; }

    /// <summary>
    /// Gets optional custom content to display below the message.
    /// Can be any WPF content such as a checkbox, hyperlink, or custom control.
    /// </summary>
    public object? Content { get; init; }

    /// <summary>
    /// Gets the owner window for the dialog.
    /// The dialog will be centered on and modal to this window.
    /// </summary>
    public Window? Owner { get; init; }

    /// <summary>
    /// Gets optional custom icon geometry to display instead of the standard icon.
    /// When set, this overrides the <see cref="Icon"/> property.
    /// </summary>
    public Geometry? IconContent { get; init; }

    /// <summary>
    /// Gets the exception to display in the dialog.
    /// Used primarily with error dialogs to show exception details.
    /// </summary>
    public Exception? Exception { get; init; }

    #region Dialog Sizing and Appearance

    /// <summary>
    /// Gets the width of the dialog window in device-independent pixels.
    /// When not specified, the dialog is 496 px wide.
    /// </summary>
    /// <remarks>
    /// This is the outer window size. It includes the transparent shadow margin (24 px on each side),
    /// so the visible card is 48 px narrower, and the body padding takes another 48 px
    /// (84 px with an icon). To size the dialog around custom <see cref="Content"/>, use
    /// <see cref="ContentWidth"/> instead.
    /// </remarks>
    public double? Width { get; init; }

    /// <summary>
    /// Gets the width available to <see cref="Content"/> in device-independent pixels.
    /// The dialog adds its shadow margin, border and body padding to this value to compute its width,
    /// and raises <see cref="MaxWidth"/> if needed. Overrides <see cref="Width"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// Content = new CustomerForm { Width = 520 },
    /// ContentWidth = 520
    /// </code>
    /// </example>
    public double? ContentWidth { get; init; }

    /// <summary>
    /// Gets the preferred height of the dialog in device-independent pixels.
    /// When not specified, the dialog auto-sizes to fit content within reasonable limits.
    /// </summary>
    public double? Height { get; init; }

    /// <summary>
    /// Gets the minimum width of the dialog in device-independent pixels.
    /// Defaults to 320 if not specified.
    /// </summary>
    public double? MinWidth { get; init; }

    /// <summary>
    /// Gets the minimum height of the dialog in device-independent pixels.
    /// Defaults to 150 if not specified.
    /// </summary>
    public double? MinHeight { get; init; }

    /// <summary>
    /// Gets the maximum width of the dialog in device-independent pixels.
    /// Defaults to 800 if not specified to prevent dialogs from becoming too wide.
    /// </summary>
    public double? MaxWidth { get; init; }

    /// <summary>
    /// Gets the maximum height of the dialog in device-independent pixels.
    /// Defaults to 600 if not specified to prevent dialogs from becoming too tall.
    /// </summary>
    public double? MaxHeight { get; init; }

    /// <summary>
    /// Gets the custom title bar background color.
    /// When not specified, uses the theme's default title bar color.
    /// </summary>
    public System.Windows.Media.Color? TitleBarColor { get; init; }

    #endregion

    #region Native Dialog Features

    /// <summary>
    /// Gets the checkbox text to display below the message.
    /// When set, a checkbox will be shown with this label.
    /// </summary>
    /// <example>"Don't show this message again"</example>
    public string? CheckboxText { get; init; }

    /// <summary>
    /// Gets the initial state of the checkbox.
    /// </summary>
    public bool CheckboxChecked { get; init; }

    /// <summary>
    /// Gets the hyperlink text to display below the message.
    /// When set along with <see cref="HyperlinkUrl"/>, a clickable link will be shown.
    /// </summary>
    /// <example>"Learn more about this feature"</example>
    public string? HyperlinkText { get; init; }

    /// <summary>
    /// Gets the URL to open when the hyperlink is clicked.
    /// </summary>
    public string? HyperlinkUrl { get; init; }

    /// <summary>
    /// Gets the placeholder text for the input field.
    /// When set, an input text box will be shown with this placeholder.
    /// </summary>
    public string? InputPlaceholder { get; init; }

    /// <summary>
    /// Gets the initial value for the input field.
    /// </summary>
    public string? InputDefaultValue { get; init; }

    /// <summary>
    /// Gets a value indicating whether the input should be masked (password mode).
    /// </summary>
    public bool InputIsPassword { get; init; }

    /// <summary>
    /// Gets the list of items for selection dialogs.
    /// When set, a selection list will be shown.
    /// </summary>
    public IReadOnlyList<object>? SelectionItems { get; init; }

    /// <summary>
    /// Gets the display member path for selection items.
    /// Used when SelectionItems contains complex objects.
    /// </summary>
    public string? SelectionDisplayMemberPath { get; init; }

    /// <summary>
    /// Gets the initially selected index for selection dialogs.
    /// </summary>
    public int SelectionDefaultIndex { get; init; } = -1;

    /// <summary>
    /// Gets the timeout in seconds after which the dialog auto-closes.
    /// Set to 0 or negative to disable auto-close.
    /// </summary>
    public int TimeoutSeconds { get; init; }

    /// <summary>
    /// Gets the result to return when the dialog times out.
    /// </summary>
    public System.Windows.MessageBoxResult TimeoutResult { get; init; } = System.Windows.MessageBoxResult.Cancel;

    /// <summary>
    /// Gets the long-form content text (e.g., license agreement, disclaimer).
    /// When set, a scrollable text area will be shown.
    /// </summary>
    public string? DetailedText { get; init; }

    /// <summary>
    /// Gets a value indicating whether the user must scroll to the bottom 
    /// of detailed text before accepting (for license agreements).
    /// </summary>
    public bool RequireScrollToBottom { get; init; }

    /// <summary>
    /// Gets the list of items for dropdown dialogs.
    /// When set, a ComboBox-style dropdown will be shown.
    /// </summary>
    public IReadOnlyList<object>? DropdownItems { get; init; }

    /// <summary>
    /// Gets the display member path for dropdown items.
    /// Used when DropdownItems contains complex objects.
    /// </summary>
    public string? DropdownDisplayMemberPath { get; init; }

    /// <summary>
    /// Gets the initially selected index for dropdown dialogs.
    /// </summary>
    public int DropdownDefaultIndex { get; init; } = -1;

    /// <summary>
    /// Gets a value indicating whether the dialog is resizable.
    /// When true, the user can resize the dialog by dragging its edges.
    /// Useful for license agreement or large content dialogs.
    /// </summary>
    public bool IsResizable { get; init; }

    #endregion

    #region Input validation (v2.1)

    /// <summary>
    /// Gets a value indicating whether the input must contain non-whitespace text before
    /// the user can accept the dialog. Has no effect unless <see cref="InputPlaceholder"/> is set.
    /// </summary>
    public bool InputIsRequired { get; init; }

    /// <summary>
    /// Gets a validator for the input text. Return <c>null</c> (or an empty string) when the
    /// value is valid, or a message telling the user how to fix it. The dialog stays open
    /// and shows the message until the input is valid.
    /// </summary>
    /// <example>
    /// <code>
    /// InputValidator = text => text.Contains('@') ? null : "Enter an email address, like name@example.com."
    /// </code>
    /// </example>
    public Func<string, string?>? InputValidator { get; init; }

    /// <summary>
    /// Gets the maximum number of characters the input accepts. 0 means no limit.
    /// </summary>
    public int InputMaxLength { get; init; }

    /// <summary>
    /// Gets a value indicating whether the input accepts multiple lines (Enter inserts a new line).
    /// Ignored for password input.
    /// </summary>
    public bool InputIsMultiline { get; init; }

    #endregion

    #region Behavior (v2.1)

    /// <summary>
    /// Gets a value indicating whether the close (X) button is shown in the dialog header.
    /// Defaults to <c>true</c>.
    /// </summary>
    public bool ShowCloseButton { get; init; } = true;

    /// <summary>
    /// Gets a token that closes the dialog when cancelled. The dialog then returns its
    /// dismiss result (the cancel button's result, or <see cref="MessageBoxResult.Cancel"/>)
    /// and <see cref="DialogResult.WasCancelled"/> is <c>true</c>.
    /// </summary>
    public CancellationToken CancellationToken { get; init; }

    /// <summary>
    /// Gets a value indicating whether the matching Windows system sound plays when the dialog opens.
    /// <c>null</c> uses <see cref="FluentDialogOptions.PlaySounds"/>.
    /// </summary>
    public bool? PlaySound { get; init; }

    /// <summary>
    /// Gets a value indicating whether the owner window is dimmed while the dialog is open.
    /// <c>null</c> uses <see cref="FluentDialogOptions.DimOwnerWindow"/>.
    /// </summary>
    public bool? DimOwner { get; init; }

    #endregion

    #region Close guard (v2.1.1)

    /// <summary>
    /// Gets an async check that runs before the dialog closes. Return <c>true</c> to close,
    /// or <c>false</c> to keep the dialog open with the user's input intact.
    /// <c>null</c> (the default) closes immediately.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The guard runs on the UI thread for every user close action: any button (including the cancel
    /// button), Enter, Escape, the close (X) button, Alt+F4 and <c>Window.Close()</c>.
    /// <see cref="DialogResult.CloseReason"/> says which, and the result also carries the clicked
    /// button, input text, selection and checkbox state. A button's <see cref="MessageBoxButtonDefinition.Command"/>
    /// runs before the guard.
    /// </para>
    /// <para>
    /// It does not run for <see cref="CancellationToken"/> or <see cref="TimeoutSeconds"/>; those close
    /// immediately and cancel a guard that is running.
    /// </para>
    /// <para>
    /// While the guard runs, the footer buttons are disabled, a progress line shows above the footer and
    /// further clicks are ignored. Escape or the close button cancels the token passed to the guard; a
    /// guard that then throws <see cref="OperationCanceledException"/> keeps the dialog open.
    /// The guard can update <see cref="Content"/>'s view model to show errors.
    /// </para>
    /// <para>
    /// Any other exception closes the dialog and faults the task returned by <c>ShowAsync</c>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// CanCloseAsync = async (r, ct) =>
    /// {
    ///     if (r.Result != MessageBoxResult.OK) return true;   // Cancel, Escape, X
    ///     var saved = await form.SaveAsync(ct);
    ///     return saved;                                        // false keeps the dialog open
    /// }
    /// </code>
    /// </example>
    public Func<DialogResult, CancellationToken, Task<bool>>? CanCloseAsync { get; init; }

    #endregion

    /// <summary>
    /// Validates the options and throws an exception if the configuration is invalid.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Thrown when both <see cref="Buttons"/> and <see cref="CustomButtons"/> are set,
    /// when no buttons are specified, when multiple default buttons exist,
    /// or when multiple cancel buttons exist.
    /// </exception>
    internal void Validate()
    {
        if (Buttons.HasValue && CustomButtons is { Count: > 0 })
        {
            throw new ArgumentException("CustomButtons and Buttons cannot both be set.");
        }

        if (!Buttons.HasValue && (CustomButtons is null || CustomButtons.Count == 0))
        {
            throw new ArgumentException("At least one button must be specified. Set either Buttons or CustomButtons.");
        }

        if (CustomButtons is { Count: > 0 })
        {
            ValidateCustomButtons(CustomButtons);
        }
    }

    private static void ValidateCustomButtons(IReadOnlyList<MessageBoxButtonDefinition> buttons)
    {
        var defaultCount = 0;
        var cancelCount = 0;

        foreach (var button in buttons)
        {
            if (button.IsDefault)
            {
                defaultCount++;
            }

            if (button.IsCancel)
            {
                cancelCount++;
            }
        }

        if (defaultCount > 1)
        {
            throw new ArgumentException("Only one button can be marked as IsDefault.");
        }

        if (cancelCount > 1)
        {
            throw new ArgumentException("Only one button can be marked as IsCancel.");
        }
    }
}
