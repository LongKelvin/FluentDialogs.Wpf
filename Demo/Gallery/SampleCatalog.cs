using FluentDialogs.Demo.Samples;

namespace FluentDialogs.Demo.Gallery;

/// <summary>One example: a sample command plus the text the gallery shows around it.</summary>
/// <param name="Id">Snippet id (matches the <c>// &lt;sample id="..."&gt;</c> marker).</param>
/// <param name="Title">Example title.</param>
/// <param name="Description">One or two sentences on when to use it.</param>
/// <param name="CommandName">Name of the generated command property on the sample view model.</param>
/// <param name="ButtonText">Text of the button that runs the example.</param>
public sealed record GalleryExample(string Id, string Title, string Description, string CommandName, string ButtonText = "Show dialog");

/// <summary>A page of examples that share a sample view model.</summary>
public sealed record GalleryCategory(
    string Id,
    string Title,
    string Description,
    string Glyph,
    Type SampleType,
    Func<SampleServices, SampleBase> CreateSamples,
    IReadOnlyList<GalleryExample> Examples);

/// <summary>Every page and example in the gallery.</summary>
public static class SampleCatalog
{
    public static IReadOnlyList<GalleryCategory> Categories { get; } =
    [
        new("message-boxes", "Message boxes",
            "One-line replacements for MessageBox.Show: information, questions, warnings and errors.",
            "", typeof(MessageBoxSamples), s => new MessageBoxSamples(s),
        [
            new("message-info", "Information", "Tell people something happened. One OK button.", nameof(MessageBoxSamples.ShowInfoCommand)),
            new("message-confirm", "Confirmation", "Ask a yes-or-no question before doing something.", nameof(MessageBoxSamples.ShowConfirmCommand)),
            new("message-warning", "Warning", "Point out a problem that needs attention but doesn't block the user.", nameof(MessageBoxSamples.ShowWarningCommand)),
            new("message-error", "Error", "Explain what went wrong and how to fix it.", nameof(MessageBoxSamples.ShowErrorCommand)),
            new("message-exception", "Error with exception details", "Pass the exception: its message is shown, with the full details and a copy button behind \"Show details\".", nameof(MessageBoxSamples.ShowErrorWithExceptionCommand)),
            new("message-success", "Success", "Confirm that a longer task finished.", nameof(MessageBoxSamples.ShowSuccessCommand)),
            new("message-no-icon", "No icon", "Icon = None removes the icon and lines the text up with the edge.", nameof(MessageBoxSamples.ShowWithoutIconCommand)),
        ]),

        new("buttons", "Buttons",
            "Standard button sets, custom labels, destructive actions and button commands.",
            "", typeof(ButtonSamples), s => new ButtonSamples(s),
        [
            new("buttons-ok-cancel", "OK and Cancel", "MessageBoxButtons.OKCancel. Escape returns Cancel.", nameof(ButtonSamples.ShowOkCancelCommand)),
            new("buttons-yes-no-cancel", "Yes, No and Cancel", "MessageBoxButtons.YesNoCancel for the classic save prompt.", nameof(ButtonSamples.ShowYesNoCancelCommand)),
            new("buttons-retry-cancel", "Retry and Cancel", "Let people try again after a recoverable failure.", nameof(ButtonSamples.ShowRetryCancelCommand)),
            new("buttons-abort-retry-ignore", "Abort, Retry and Ignore", "For batch operations that can skip a failing item.", nameof(ButtonSamples.ShowAbortRetryIgnoreCommand)),
            new("buttons-custom", "Custom buttons", "Label buttons with what they do. Mark one IsDefault (Enter) and one IsCancel (Escape).", nameof(ButtonSamples.ShowCustomButtonsCommand)),
            new("buttons-danger", "Destructive action", "ButtonStyle.Danger for actions that can't be undone, with Cancel as the default.", nameof(ButtonSamples.ShowDangerButtonCommand)),
            new("buttons-commands", "Buttons with commands", "A button's Command runs before the dialog closes.", nameof(ButtonSamples.ShowButtonsWithCommandsCommand)),
            new("buttons-clicked", "Which button was clicked", "DialogResult.ClickedButton tells apart buttons that share a result.", nameof(ButtonSamples.ShowClickedButtonCommand)),
        ]),

        new("input", "Input",
            "Ask for text or a password, check it before the dialog closes, or collect longer feedback.",
            "", typeof(InputSamples), s => new InputSamples(s),
        [
            new("input-text", "Text input", "InputAsync with a placeholder and a default value.", nameof(InputSamples.ShowTextInputCommand)),
            new("input-password", "Password", "isPassword masks the characters.", nameof(InputSamples.ShowPasswordInputCommand)),
            new("input-validation", "Validated input", "The validator's message appears under the field until the input is valid.", nameof(InputSamples.ShowValidatedInputCommand)),
            new("input-multiline", "Multi-line input", "A text area with a character limit; Enter adds a new line.", nameof(InputSamples.ShowMultilineInputCommand)),
        ]),

        new("selection", "Selection",
            "Let people pick one item from a list or a dropdown.",
            "", typeof(SelectionSamples), s => new SelectionSamples(s),
        [
            new("select-list", "List", "SelectAsync shows every option at once. Best for up to about 8 items.", nameof(SelectionSamples.ShowSelectionListCommand)),
            new("select-objects", "List of objects", "DisplayMemberPath chooses the property to show; you get the object back.", nameof(SelectionSamples.ShowObjectSelectionCommand)),
            new("select-dropdown", "Dropdown", "DropdownAsync keeps longer lists compact.", nameof(SelectionSamples.ShowDropdownCommand)),
            new("select-dropdown-builder", "Dropdown with the builder", "The Dropdown builder shortcut with an OnOk callback.", nameof(SelectionSamples.ShowDropdownBuilderCommand)),
        ]),

        new("long-content", "Long content",
            "License terms, release notes and dialogs that close on their own.",
            "", typeof(LongContentSamples), s => new LongContentSamples(s),
        [
            new("long-license", "License terms", "OK stays disabled until the reader scrolls to the end. The dialog is resizable.", nameof(LongContentSamples.ShowLicenseCommand)),
            new("long-details", "Detailed text", "DetailedText puts long content in its own scrolling panel.", nameof(LongContentSamples.ShowDetailedTextCommand)),
            new("long-timeout", "Auto-close", "TimeoutAsync counts down in the footer and closes with the result you choose.", nameof(LongContentSamples.ShowTimeoutCommand)),
        ]),

        new("customization", "Customization",
            "Checkboxes, custom content, links, header color, custom icons, sizing and closing from code.",
            "", typeof(CustomizationSamples), s => new CustomizationSamples(s),
        [
            new("custom-checkbox", "Checkbox", "A \"Don't ask me again\" choice, returned in DialogResult.IsChecked.", nameof(CustomizationSamples.ShowCheckboxCommand)),
            new("custom-content", "Custom content", "Put any WPF element under the message.", nameof(CustomizationSamples.ShowCustomContentCommand)),
            new("custom-hyperlink", "Link", "HyperlinkText and HyperlinkUrl add a link under the message.", nameof(CustomizationSamples.ShowHyperlinkCommand)),
            new("custom-header-color", "Header color", "TitleBarColor tints the header for branded dialogs.", nameof(CustomizationSamples.ShowHeaderColorCommand)),
            new("custom-icon", "Custom icon", "IconContent replaces the built-in icon with your geometry.", nameof(CustomizationSamples.ShowCustomIconCommand)),
            new("custom-size", "Size", "Width, Height and the Min/Max limits control the window size.", nameof(CustomizationSamples.ShowCustomSizeCommand)),
            new("custom-cancellation", "Close from code", "A CancellationToken closes the dialog; WasCancelled tells you it happened.", nameof(CustomizationSamples.ShowCancellableCommand)),
            new("custom-no-close", "No close button", "ShowCloseButton = false makes people choose one of the buttons.", nameof(CustomizationSamples.ShowWithoutCloseButtonCommand)),
        ]),

        new("progress", "Progress",
            "Show progress for longer work, with cancellation.",
            "", typeof(ProgressSamples), s => new ProgressSamples(s),
        [
            new("progress-determinate", "Determinate", "Report progress, a message and a detail line while you work.", nameof(ProgressSamples.ShowDeterminateProgressCommand), "Start upload"),
            new("progress-indeterminate", "Indeterminate", "For work with an unknown length.", nameof(ProgressSamples.ShowIndeterminateProgressCommand), "Sign in"),
            new("progress-auto", "Run with progress", "RunWithProgressAsync opens and closes the window around your operation.", nameof(ProgressSamples.RunWithProgressCommand), "Export report"),
            new("progress-not-cancellable", "Not cancellable", "IsCancellable = false hides the Cancel button.", nameof(ProgressSamples.ShowNonCancellableProgressCommand), "Apply settings"),
        ]),

        new("toasts", "Toasts",
            "Short, non-blocking notifications that close on their own.",
            "", typeof(ToastSamples), s => new ToastSamples(s),
        [
            new("toast-success", "Success", "ShowSuccess confirms an action without interrupting.", nameof(ToastSamples.ShowSuccessToastCommand), "Show toast"),
            new("toast-info", "Information", "ShowInfo for neutral news.", nameof(ToastSamples.ShowInfoToastCommand), "Show toast"),
            new("toast-warning", "Warning", "ShowWarning for something to keep an eye on.", nameof(ToastSamples.ShowWarningToastCommand), "Show toast"),
            new("toast-error", "Error", "ShowError stays a little longer by default.", nameof(ToastSamples.ShowErrorToastCommand), "Show toast"),
            new("toast-action", "Action button", "ActionText and OnAction add a button such as Undo. Hover to pause the countdown.", nameof(ToastSamples.ShowToastWithActionCommand), "Show toast"),
            new("toast-sticky", "Stays until dismissed", "Duration = TimeSpan.Zero keeps the toast open.", nameof(ToastSamples.ShowStickyToastCommand), "Show toast"),
            new("toast-position", "Position", "Each screen position has its own stack.", nameof(ToastSamples.ShowBottomCenterToastCommand), "Show toast"),
            new("toast-stack", "Stack", "Toasts stack; beyond MaxToasts the oldest closes.", nameof(ToastSamples.ShowToastStackCommand), "Show 4 toasts"),
            new("toast-close-all", "Close all", "CloseAll dismisses every open toast.", nameof(ToastSamples.CloseAllToastsCommand), "Close all toasts"),
        ]),

        new("builder", "Fluent builder",
            "Build dialogs with chained calls and react with callbacks.",
            "", typeof(BuilderSamples), s => new BuilderSamples(s),
        [
            new("builder-shortcut", "Shortcut", "Info, Confirm, Warning, Error, Input and Dropdown start a builder.", nameof(BuilderSamples.ShowBuilderShortcutCommand)),
            new("builder-callbacks", "Callbacks", "OnYes, OnNo, OnOk and OnCancel run after the dialog closes.", nameof(BuilderSamples.ShowBuilderCallbacksCommand)),
            new("builder-full", "Everything together", "Custom buttons, a checkbox, a link and a result callback.", nameof(BuilderSamples.ShowBuilderFullCommand)),
            new("builder-alias", "Fluent type names", "FluentMessageBoxOptions avoids the clash with System.Windows.MessageBoxOptions.", nameof(BuilderSamples.ShowFluentAliasCommand)),
        ]),
    ];
}
