using System.Windows;
using System.Windows.Media;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs;

/// <summary>
/// Fluent builder for creating and configuring message box dialogs.
/// </summary>
/// <remarks>
/// Provides a chainable API for configuring dialogs with callbacks for button actions.
/// </remarks>
/// <example>
/// <code>
/// await MessageBoxBuilder.Create(_messageBoxService)
///     .WithTitle("Confirm Delete")
///     .WithMessage("Are you sure you want to delete this item?")
///     .WithIcon(MessageBoxIcon.Warning)
///     .WithButtons(MessageBoxButtons.YesNo)
///     .OnYes(() => DeleteItem())
///     .OnNo(() => Console.WriteLine("Cancelled"))
///     .ShowAsync();
/// </code>
/// </example>
public sealed class MessageBoxBuilder
{
    private readonly IMessageBoxService _service;
    private string _title = string.Empty;
    private string _message = string.Empty;
    private MessageBoxIcon _icon = MessageBoxIcon.None;
    private MessageBoxButtons? _buttons;
    private List<MessageBoxButtonDefinition>? _customButtons;
    private Window? _owner;
    private object? _content;
    private string? _checkboxText;
    private bool _checkboxChecked;
    private string? _inputPlaceholder;
    private string? _inputDefaultValue;
    private bool _inputIsPassword;
    private Color? _titleBarColor;
    private double? _width;
    private double? _height;
    private IReadOnlyList<object>? _dropdownItems;
    private string? _dropdownDisplayMemberPath;
    private int _dropdownDefaultIndex = -1;
    private bool _isResizable;
    private Exception? _exception;
    private Geometry? _iconContent;
    private string? _hyperlinkText;
    private string? _hyperlinkUrl;
    private int _timeoutSeconds;
    private MessageBoxResult _timeoutResult = MessageBoxResult.Cancel;
    private string? _detailedText;
    private bool _requireScrollToBottom;
    private IReadOnlyList<object>? _selectionItems;
    private string? _selectionDisplayMemberPath;
    private int _selectionDefaultIndex = -1;
    private bool _inputIsRequired;
    private Func<string, string?>? _inputValidator;
    private int _inputMaxLength;
    private bool _inputIsMultiline;
    private double? _minWidth;
    private double? _minHeight;
    private double? _maxWidth;
    private double? _maxHeight;
    private bool _showCloseButton = true;
    private CancellationToken _cancellationToken;
    private bool? _playSound;
    private bool? _dimOwner;
    private double? _contentWidth;
    private Func<DialogResult, CancellationToken, Task<bool>>? _canCloseAsync;

    private Action? _onYes;
    private Action? _onNo;
    private Action? _onOk;
    private Action? _onCancel;
    private Action<DialogResult>? _onResult;

    private MessageBoxBuilder(IMessageBoxService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    /// <summary>
    /// Creates a new message box builder instance.
    /// </summary>
    /// <param name="service">The message box service to use for displaying the dialog.</param>
    /// <returns>A new builder instance.</returns>
    public static MessageBoxBuilder Create(IMessageBoxService service) => new(service);

    /// <summary>
    /// Sets the dialog title.
    /// </summary>
    /// <param name="title">The title text.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    /// <summary>
    /// Sets the dialog message.
    /// </summary>
    /// <param name="message">The message text.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithMessage(string message)
    {
        _message = message;
        return this;
    }

    /// <summary>
    /// Sets the dialog icon.
    /// </summary>
    /// <param name="icon">The icon to display.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithIcon(MessageBoxIcon icon)
    {
        _icon = icon;
        return this;
    }

    /// <summary>
    /// Sets the standard buttons to display.
    /// </summary>
    /// <param name="buttons">The button configuration.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithButtons(MessageBoxButtons buttons)
    {
        _buttons = buttons;
        _customButtons = null;
        return this;
    }

    /// <summary>
    /// Sets custom button definitions.
    /// </summary>
    /// <param name="buttons">The custom button definitions.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithCustomButtons(params MessageBoxButtonDefinition[] buttons)
    {
        _customButtons = [.. buttons];
        _buttons = null;
        return this;
    }

    /// <summary>
    /// Sets the owner window for modal behavior.
    /// </summary>
    /// <param name="owner">The owner window.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithOwner(Window owner)
    {
        _owner = owner;
        return this;
    }

    /// <summary>
    /// Sets custom content to display in the dialog.
    /// </summary>
    /// <param name="content">The content to display.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithContent(object content)
    {
        _content = content;
        return this;
    }

    /// <summary>
    /// Adds a checkbox to the dialog.
    /// </summary>
    /// <param name="text">The checkbox label text.</param>
    /// <param name="isChecked">The initial checked state.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithCheckbox(string text, bool isChecked = false)
    {
        _checkboxText = text;
        _checkboxChecked = isChecked;
        return this;
    }

    /// <summary>
    /// Adds an input field to the dialog.
    /// </summary>
    /// <param name="placeholder">The placeholder text.</param>
    /// <param name="defaultValue">The initial value.</param>
    /// <param name="isPassword">Whether to mask input as a password.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithInput(string placeholder, string? defaultValue = null, bool isPassword = false)
    {
        _inputPlaceholder = placeholder;
        _inputDefaultValue = defaultValue;
        _inputIsPassword = isPassword;
        return this;
    }

    /// <summary>
    /// Sets a custom title bar color.
    /// </summary>
    /// <param name="color">The title bar color.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithTitleBarColor(Color color)
    {
        _titleBarColor = color;
        return this;
    }

    /// <summary>
    /// Sets the dialog dimensions.
    /// </summary>
    /// <param name="width">The dialog width.</param>
    /// <param name="height">The dialog height.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithSize(double? width = null, double? height = null)
    {
        _width = width;
        _height = height;
        return this;
    }

    /// <summary>
    /// Adds a dropdown (ComboBox) to the dialog.
    /// </summary>
    /// <typeparam name="T">The type of items in the dropdown.</typeparam>
    /// <param name="items">The items to display in the dropdown.</param>
    /// <param name="displayMemberPath">The property path to display for each item.</param>
    /// <param name="defaultIndex">The initially selected index.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithDropdown<T>(IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0)
    {
        _dropdownItems = items.Cast<object>().ToList().AsReadOnly();
        _dropdownDisplayMemberPath = displayMemberPath;
        _dropdownDefaultIndex = defaultIndex;
        return this;
    }

    /// <summary>
    /// Makes the dialog resizable.
    /// </summary>
    /// <param name="resizable">Whether the dialog should be resizable.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithResizable(bool resizable = true)
    {
        _isResizable = resizable;
        return this;
    }

    /// <summary>
    /// Shows an exception with expandable details and a copy button.
    /// </summary>
    /// <param name="exception">The exception to display.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithException(Exception exception)
    {
        _exception = exception;
        return this;
    }

    /// <summary>
    /// Replaces the built-in icon with a custom geometry, drawn in the accent color.
    /// </summary>
    /// <param name="geometry">The icon geometry.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithIconContent(Geometry geometry)
    {
        _iconContent = geometry;
        return this;
    }

    /// <summary>
    /// Adds a link under the message. Only http, https and mailto links are opened.
    /// </summary>
    /// <param name="text">The link text.</param>
    /// <param name="url">The link target.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithHyperlink(string text, string url)
    {
        _hyperlinkText = text;
        _hyperlinkUrl = url;
        return this;
    }

    /// <summary>
    /// Closes the dialog automatically after <paramref name="seconds"/>, showing a countdown.
    /// </summary>
    /// <param name="seconds">Seconds before the dialog closes.</param>
    /// <param name="timeoutResult">The result returned when the time runs out.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithTimeout(int seconds, MessageBoxResult timeoutResult = MessageBoxResult.Cancel)
    {
        _timeoutSeconds = seconds;
        _timeoutResult = timeoutResult;
        return this;
    }

    /// <summary>
    /// Shows long text (license, disclaimer, release notes) in a scrollable panel.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="requireScrollToBottom">Keeps OK/Yes disabled until the reader reaches the end.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithDetailedText(string text, bool requireScrollToBottom = false)
    {
        _detailedText = text;
        _requireScrollToBottom = requireScrollToBottom;
        return this;
    }

    /// <summary>
    /// Shows a list the user picks one item from.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="displayMemberPath">The property to display for complex objects.</param>
    /// <param name="defaultIndex">The initially selected index.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithSelection<T>(IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(items);
        _selectionItems = items.Cast<object>().ToList().AsReadOnly();
        _selectionDisplayMemberPath = displayMemberPath;
        _selectionDefaultIndex = defaultIndex;
        return this;
    }

    /// <summary>
    /// Validates the input before the dialog can be accepted. Return <c>null</c> when the value is
    /// valid, or a message telling the user how to fix it.
    /// </summary>
    /// <param name="validator">The validator.</param>
    /// <param name="isRequired">Also rejects empty input.</param>
    /// <returns>The builder for chaining.</returns>
    /// <example>
    /// <code>
    /// .WithInput("name@example.com")
    /// .WithInputValidation(text => text.Contains('@') ? null : "Enter an email address, like name@example.com.")
    /// </code>
    /// </example>
    public MessageBoxBuilder WithInputValidation(Func<string, string?>? validator, bool isRequired = false)
    {
        _inputValidator = validator;
        _inputIsRequired = isRequired;
        return this;
    }

    /// <summary>
    /// Requires the input to contain text before the dialog can be accepted.
    /// </summary>
    /// <param name="isRequired">Whether input is required.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithRequiredInput(bool isRequired = true)
    {
        _inputIsRequired = isRequired;
        return this;
    }

    /// <summary>
    /// Configures the input as a multi-line text area and/or limits its length.
    /// </summary>
    /// <param name="multiline">Whether Enter inserts a new line.</param>
    /// <param name="maxLength">Maximum number of characters (0 = no limit).</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithInputOptions(bool multiline = false, int maxLength = 0)
    {
        _inputIsMultiline = multiline;
        _inputMaxLength = maxLength;
        return this;
    }

    /// <summary>
    /// Sets size limits for the dialog window.
    /// </summary>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithSizeLimits(double? minWidth = null, double? minHeight = null, double? maxWidth = null, double? maxHeight = null)
    {
        _minWidth = minWidth;
        _minHeight = minHeight;
        _maxWidth = maxWidth;
        _maxHeight = maxHeight;
        return this;
    }

    /// <summary>
    /// Shows or hides the close (X) button in the header.
    /// </summary>
    /// <param name="show">Whether to show the close button.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithCloseButton(bool show = true)
    {
        _showCloseButton = show;
        return this;
    }

    /// <summary>
    /// Closes the dialog when <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithCancellation(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        return this;
    }

    /// <summary>
    /// Turns the system sound on or off for this dialog.
    /// </summary>
    /// <param name="playSound">Whether to play the sound.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithSound(bool playSound)
    {
        _playSound = playSound;
        return this;
    }

    /// <summary>
    /// Turns owner-window dimming on or off for this dialog.
    /// </summary>
    /// <param name="dim">Whether to dim the owner window.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithOwnerDimming(bool dim)
    {
        _dimOwner = dim;
        return this;
    }

    /// <summary>
    /// Sizes the dialog so that its custom content gets the given width.
    /// See <see cref="MessageBoxOptions.ContentWidth"/>.
    /// </summary>
    /// <param name="contentWidth">The width available to the content, in device-independent pixels.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithContentWidth(double contentWidth)
    {
        _contentWidth = contentWidth;
        return this;
    }

    /// <summary>
    /// Runs an async check before the dialog closes. Return <c>true</c> to close, or <c>false</c> to keep
    /// it open. See <see cref="MessageBoxOptions.CanCloseAsync"/>.
    /// </summary>
    /// <param name="guard">The check. Receives the pending result and a token cancelled by Escape or the close button.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder WithCloseGuard(Func<DialogResult, CancellationToken, Task<bool>> guard)
    {
        _canCloseAsync = guard ?? throw new ArgumentNullException(nameof(guard));
        return this;
    }

    /// <summary>
    /// Registers a callback for when the user clicks Yes.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder OnYes(Action action)
    {
        _onYes = action;
        return this;
    }

    /// <summary>
    /// Registers a callback for when the user clicks No.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder OnNo(Action action)
    {
        _onNo = action;
        return this;
    }

    /// <summary>
    /// Registers a callback for when the user clicks OK.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder OnOk(Action action)
    {
        _onOk = action;
        return this;
    }

    /// <summary>
    /// Registers a callback for when the user clicks Cancel or closes the dialog.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder OnCancel(Action action)
    {
        _onCancel = action;
        return this;
    }

    /// <summary>
    /// Registers a callback that receives the full dialog result.
    /// </summary>
    /// <param name="action">The action to execute with the result.</param>
    /// <returns>The builder for chaining.</returns>
    public MessageBoxBuilder OnResult(Action<DialogResult> action)
    {
        _onResult = action;
        return this;
    }

    /// <summary>
    /// Displays the dialog and executes the appropriate callback based on the result.
    /// </summary>
    /// <returns>A task representing the asynchronous operation. The task result contains the dialog result.</returns>
    public async Task<DialogResult> ShowAsync()
    {
        var options = BuildOptions();
        var result = await _service.ShowExtendedAsync(options);

        // Execute callbacks based on result
        _onResult?.Invoke(result);

        switch (result.Result)
        {
            case MessageBoxResult.Yes:
                _onYes?.Invoke();
                break;
            case MessageBoxResult.No:
                _onNo?.Invoke();
                break;
            case MessageBoxResult.OK:
                _onOk?.Invoke();
                break;
            case MessageBoxResult.Cancel:
            case MessageBoxResult.None:
                _onCancel?.Invoke();
                break;
        }

        return result;
    }

    /// <summary>
    /// Builds the MessageBoxOptions from the current builder configuration.
    /// </summary>
    /// <returns>The configured options.</returns>
    public MessageBoxOptions BuildOptions()
    {
        // Default to an OK button when none is specified (without mutating the builder).
        var buttons = _buttons;
        if (!buttons.HasValue && (_customButtons == null || _customButtons.Count == 0))
        {
            buttons = MessageBoxButtons.OK;
        }

        return new MessageBoxOptions
        {
            Title = _title,
            Message = _message,
            Icon = _icon,
            Buttons = buttons,
            CustomButtons = _customButtons?.ToList().AsReadOnly(),
            Owner = _owner,
            Content = _content,
            CheckboxText = _checkboxText,
            CheckboxChecked = _checkboxChecked,
            InputPlaceholder = _inputPlaceholder,
            InputDefaultValue = _inputDefaultValue,
            InputIsPassword = _inputIsPassword,
            TitleBarColor = _titleBarColor,
            Width = _width,
            Height = _height,
            DropdownItems = _dropdownItems,
            DropdownDisplayMemberPath = _dropdownDisplayMemberPath,
            DropdownDefaultIndex = _dropdownDefaultIndex,
            IsResizable = _isResizable,
            Exception = _exception,
            IconContent = _iconContent,
            HyperlinkText = _hyperlinkText,
            HyperlinkUrl = _hyperlinkUrl,
            TimeoutSeconds = _timeoutSeconds,
            TimeoutResult = _timeoutResult,
            DetailedText = _detailedText,
            RequireScrollToBottom = _requireScrollToBottom,
            SelectionItems = _selectionItems,
            SelectionDisplayMemberPath = _selectionDisplayMemberPath,
            SelectionDefaultIndex = _selectionDefaultIndex,
            InputIsRequired = _inputIsRequired,
            InputValidator = _inputValidator,
            InputMaxLength = _inputMaxLength,
            InputIsMultiline = _inputIsMultiline,
            MinWidth = _minWidth,
            MinHeight = _minHeight,
            MaxWidth = _maxWidth,
            MaxHeight = _maxHeight,
            ShowCloseButton = _showCloseButton,
            CancellationToken = _cancellationToken,
            PlaySound = _playSound,
            DimOwner = _dimOwner,
            ContentWidth = _contentWidth,
            CanCloseAsync = _canCloseAsync
        };
    }
}

/// <summary>
/// Extension methods for creating fluent message box builders.
/// </summary>
public static class MessageBoxBuilderExtensions
{
    /// <summary>
    /// Creates a confirmation dialog builder.
    /// </summary>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The confirmation message.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for confirmation.</returns>
    /// <example>
    /// <code>
    /// await _messageBoxService.Confirm("Delete this item?")
    ///     .OnYes(() => DeleteItem())
    ///     .ShowAsync();
    /// </code>
    /// </example>
    public static MessageBoxBuilder Confirm(this IMessageBoxService service, string message, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Confirm")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Question)
            .WithButtons(MessageBoxButtons.YesNo);
    }

    /// <summary>
    /// Creates an information dialog builder.
    /// </summary>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The information message.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for information.</returns>
    public static MessageBoxBuilder Info(this IMessageBoxService service, string message, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Information")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Info)
            .WithButtons(MessageBoxButtons.OK);
    }

    /// <summary>
    /// Creates a warning dialog builder.
    /// </summary>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The warning message.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for warning.</returns>
    public static MessageBoxBuilder Warning(this IMessageBoxService service, string message, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Warning")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Warning)
            .WithButtons(MessageBoxButtons.OK);
    }

    /// <summary>
    /// Creates an error dialog builder.
    /// </summary>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The error message.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for error.</returns>
    public static MessageBoxBuilder Error(this IMessageBoxService service, string message, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Error")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Error)
            .WithButtons(MessageBoxButtons.OK);
    }

    /// <summary>
    /// Creates an input dialog builder.
    /// </summary>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The prompt message.</param>
    /// <param name="placeholder">The input placeholder text.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for input.</returns>
    /// <example>
    /// <code>
    /// var result = await _messageBoxService.Input("Enter your name:", "Name")
    ///     .OnOk(() => Console.WriteLine("Submitted"))
    ///     .ShowAsync();
    /// string name = result.InputText;
    /// </code>
    /// </example>
    public static MessageBoxBuilder Input(this IMessageBoxService service, string message, string placeholder, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Input")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Question)
            .WithButtons(MessageBoxButtons.OKCancel)
            .WithInput(placeholder);
    }

    /// <summary>
    /// Creates a dropdown selection dialog builder.
    /// </summary>
    /// <typeparam name="T">The type of items in the dropdown.</typeparam>
    /// <param name="service">The message box service.</param>
    /// <param name="message">The prompt message.</param>
    /// <param name="items">The items to display in the dropdown.</param>
    /// <param name="displayMemberPath">The property path to display for each item.</param>
    /// <param name="defaultIndex">The initially selected index.</param>
    /// <param name="title">The optional title.</param>
    /// <returns>A builder configured for dropdown selection.</returns>
    /// <example>
    /// <code>
    /// var result = await _messageBoxService.Dropdown("Select a color:", colors)
    ///     .OnOk(() => Console.WriteLine("Selected"))
    ///     .ShowAsync();
    /// var selected = result.DropdownSelectedItem;
    /// </code>
    /// </example>
    public static MessageBoxBuilder Dropdown<T>(this IMessageBoxService service, string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null)
    {
        return MessageBoxBuilder.Create(service)
            .WithTitle(title ?? "Select")
            .WithMessage(message)
            .WithIcon(MessageBoxIcon.Question)
            .WithButtons(MessageBoxButtons.OKCancel)
            .WithDropdown(items, displayMemberPath, defaultIndex);
    }
}
