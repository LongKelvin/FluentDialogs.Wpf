using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.ViewModels;

/// <summary>
/// ViewModel for the message box dialog window.
/// </summary>
public sealed class MessageBoxViewModel : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string _message = string.Empty;
    private MessageBoxIcon _icon = MessageBoxIcon.None;
    private Geometry? _iconContent;
    private object? _content;
    private Exception? _exception;
    private bool _isStackTraceVisible;
    private MessageBoxResult _result = MessageBoxResult.None;
    private DialogStrings _strings = DialogStrings.Default;

    private double? _dialogWidth;
    private double? _dialogHeight;
    private double? _dialogMinWidth;
    private double? _dialogMinHeight;
    private double? _dialogMaxWidth;
    private double? _dialogMaxHeight;
    private Color? _titleBarColor;
    private bool _showCloseButton = true;

    private string? _checkboxText;
    private bool _isCheckboxChecked;
    private string? _hyperlinkText;
    private string? _hyperlinkUrl;
    private string? _inputText;
    private string? _inputPlaceholder;
    private bool _inputIsPassword;
    private bool _inputIsMultiline;
    private bool _inputIsRequired;
    private int _inputMaxLength;
    private Func<string, string?>? _inputValidator;
    private string? _inputError;
    private bool _validationActive;
    private ObservableCollection<object>? _selectionItems;
    private object? _selectedItem;
    private int _selectedIndex = -1;
    private string? _selectionDisplayMemberPath;
    private ObservableCollection<object>? _dropdownItems;
    private object? _dropdownSelectedItem;
    private int _dropdownSelectedIndex = -1;
    private string? _dropdownDisplayMemberPath;
    private bool _isResizable;
    private int _timeoutSeconds;
    private int _remainingSeconds;
    private string? _detailedText;
    private bool _requireScrollToBottom;
    private bool _hasScrolledToBottom;
    private bool _isCopied;
    private DispatcherTimer? _timeoutTimer;
    private DispatcherTimer? _copiedTimer;
    private MessageBoxResult _timeoutResult = MessageBoxResult.Cancel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxViewModel"/> class.
    /// </summary>
    public MessageBoxViewModel()
    {
        Buttons = new ObservableCollection<MessageBoxButtonViewModel>();
        ButtonClickCommand = new RelayCommand<MessageBoxButtonViewModel>(OnButtonClick);
        ToggleStackTraceCommand = new RelayCommand(() => IsStackTraceVisible = !IsStackTraceVisible);
        CopyExceptionCommand = new RelayCommand(() => CopyToClipboard(FullExceptionText));
        CopyMessageCommand = new RelayCommand(() => CopyToClipboard(BuildCopyText()));
        OpenHyperlinkCommand = new RelayCommand(OnOpenHyperlink);
        DetailedTextScrolledCommand = new RelayCommand(() => HasScrolledToBottom = true);
        CancelCommand = new RelayCommand(RequestCancel);
    }

    /// <summary>Occurs when a property value changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Occurs when the dialog should be closed.</summary>
    public event EventHandler<MessageBoxResult>? CloseRequested;

    #region Core content

    /// <summary>Gets or sets the title text displayed in the dialog.</summary>
    public string Title
    {
        get => _title;
        set { if (SetField(ref _title, value ?? string.Empty)) OnPropertyChanged(nameof(HasTitle)); }
    }

    /// <summary>Gets a value indicating whether the dialog has a title.</summary>
    public bool HasTitle => !string.IsNullOrWhiteSpace(_title);

    /// <summary>Gets or sets the main message text displayed in the dialog.</summary>
    public string Message
    {
        get => _message;
        set { if (SetField(ref _message, value ?? string.Empty)) OnPropertyChanged(nameof(HasMessage)); }
    }

    /// <summary>Gets a value indicating whether the dialog has a message.</summary>
    public bool HasMessage => !string.IsNullOrEmpty(_message);

    /// <summary>Gets or sets the icon displayed in the dialog.</summary>
    public MessageBoxIcon Icon
    {
        get => _icon;
        set
        {
            if (SetField(ref _icon, value))
            {
                OnPropertyChanged(nameof(HasIcon));
                OnPropertyChanged(nameof(IsErrorDialog));
                OnPropertyChanged(nameof(IsWarningDialog));
            }
        }
    }

    /// <summary>Gets or sets a custom icon geometry that replaces the built-in icon.</summary>
    public Geometry? IconContent
    {
        get => _iconContent;
        set { if (SetField(ref _iconContent, value)) OnPropertyChanged(nameof(HasIcon)); }
    }

    /// <summary>Gets a value indicating whether an icon is shown.</summary>
    public bool HasIcon => _icon != MessageBoxIcon.None || _iconContent != null;

    /// <summary>Gets a value indicating whether this is an error dialog.</summary>
    public bool IsErrorDialog => _icon == MessageBoxIcon.Error;

    /// <summary>Gets a value indicating whether this is a warning dialog.</summary>
    public bool IsWarningDialog => _icon == MessageBoxIcon.Warning;

    /// <summary>Gets or sets optional custom content to display below the message.</summary>
    public object? Content
    {
        get => _content;
        set { if (SetField(ref _content, value)) OnPropertyChanged(nameof(HasContent)); }
    }

    /// <summary>Gets a value indicating whether custom content is present.</summary>
    public bool HasContent => _content != null;

    /// <summary>Gets the text resources used by this dialog.</summary>
    public DialogStrings Strings
    {
        get => _strings;
        private set
        {
            if (SetField(ref _strings, value))
            {
                OnPropertyChanged(nameof(StackTraceToggleText));
                OnPropertyChanged(nameof(TimeoutDisplayText));
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the header close button is shown.</summary>
    public bool ShowCloseButton
    {
        get => _showCloseButton;
        set => SetField(ref _showCloseButton, value);
    }

    #endregion

    #region Exception

    /// <summary>Gets or sets the exception to display.</summary>
    public Exception? Exception
    {
        get => _exception;
        set
        {
            if (SetField(ref _exception, value))
            {
                OnPropertyChanged(nameof(HasException));
                OnPropertyChanged(nameof(ExceptionMessage));
                OnPropertyChanged(nameof(ExceptionTypeName));
                OnPropertyChanged(nameof(ExceptionStackTrace));
            }
        }
    }

    /// <summary>Gets a value indicating whether an exception is present.</summary>
    public bool HasException => _exception != null;

    /// <summary>Gets the exception message.</summary>
    public string ExceptionMessage => _exception?.Message ?? string.Empty;

    /// <summary>Gets the short type name of the exception (for example, <c>IOException</c>).</summary>
    public string ExceptionTypeName => _exception?.GetType().Name ?? string.Empty;

    /// <summary>Gets the full exception text including inner exceptions, shown in the details panel.</summary>
    public string ExceptionStackTrace => _exception?.ToString() ?? string.Empty;

    /// <summary>Gets or sets a value indicating whether the stack trace is visible.</summary>
    public bool IsStackTraceVisible
    {
        get => _isStackTraceVisible;
        set { if (SetField(ref _isStackTraceVisible, value)) OnPropertyChanged(nameof(StackTraceToggleText)); }
    }

    /// <summary>Gets the text for the stack trace toggle button.</summary>
    public string StackTraceToggleText => _isStackTraceVisible ? _strings.HideDetails : _strings.ShowDetails;

    /// <summary>Gets a value indicating whether text was just copied to the clipboard.</summary>
    public bool IsCopied
    {
        get => _isCopied;
        private set => SetField(ref _isCopied, value);
    }

    /// <summary>Gets the full exception text for copying.</summary>
    public string FullExceptionText
    {
        get
        {
            if (_exception == null)
            {
                return string.Empty;
            }

            return $"Exception: {_exception.GetType().FullName}{Environment.NewLine}" +
                   $"Message: {_exception.Message}{Environment.NewLine}" +
                   $"{Environment.NewLine}{_exception}";
        }
    }

    #endregion

    #region Buttons and commands

    /// <summary>Gets the collection of button view models.</summary>
    public ObservableCollection<MessageBoxButtonViewModel> Buttons { get; }

    /// <summary>Gets the result of the dialog.</summary>
    public MessageBoxResult Result
    {
        get => _result;
        private set => SetField(ref _result, value);
    }

    /// <summary>Gets the button the user clicked, or <c>null</c> if the dialog closed another way.</summary>
    public MessageBoxButtonViewModel? ClickedButton { get; private set; }

    /// <summary>Gets the command executed when a button is clicked.</summary>
    public ICommand ButtonClickCommand { get; }

    /// <summary>Gets the command to toggle stack trace visibility.</summary>
    public ICommand ToggleStackTraceCommand { get; }

    /// <summary>Gets the command to copy exception details to clipboard.</summary>
    public ICommand CopyExceptionCommand { get; }

    /// <summary>Gets the command to copy the dialog text to the clipboard (bound to Ctrl+C).</summary>
    public ICommand CopyMessageCommand { get; }

    /// <summary>Gets the command to open the hyperlink in the default browser.</summary>
    public ICommand OpenHyperlinkCommand { get; }

    /// <summary>Gets the command executed when detailed text is scrolled to bottom.</summary>
    public ICommand DetailedTextScrolledCommand { get; }

    /// <summary>Gets the command that dismisses the dialog (close button, Escape).</summary>
    public ICommand CancelCommand { get; }

    #endregion

    #region Checkbox and hyperlink

    /// <summary>Gets or sets the checkbox text.</summary>
    public string? CheckboxText
    {
        get => _checkboxText;
        set { if (SetField(ref _checkboxText, value)) OnPropertyChanged(nameof(HasCheckbox)); }
    }

    /// <summary>Gets a value indicating whether a checkbox should be shown.</summary>
    public bool HasCheckbox => !string.IsNullOrEmpty(_checkboxText);

    /// <summary>Gets or sets whether the checkbox is checked.</summary>
    public bool IsCheckboxChecked
    {
        get => _isCheckboxChecked;
        set => SetField(ref _isCheckboxChecked, value);
    }

    /// <summary>Gets or sets the hyperlink text.</summary>
    public string? HyperlinkText
    {
        get => _hyperlinkText;
        set { if (SetField(ref _hyperlinkText, value)) OnPropertyChanged(nameof(HasHyperlink)); }
    }

    /// <summary>Gets or sets the hyperlink URL.</summary>
    public string? HyperlinkUrl
    {
        get => _hyperlinkUrl;
        set { if (SetField(ref _hyperlinkUrl, value)) OnPropertyChanged(nameof(HasHyperlink)); }
    }

    /// <summary>Gets a value indicating whether a hyperlink should be shown.</summary>
    public bool HasHyperlink => !string.IsNullOrEmpty(_hyperlinkText) && !string.IsNullOrEmpty(_hyperlinkUrl);

    #endregion

    #region Input

    /// <summary>Gets or sets the input text.</summary>
    public string? InputText
    {
        get => _inputText;
        set
        {
            if (SetField(ref _inputText, value))
            {
                OnPropertyChanged(nameof(IsInputEmpty));
                if (_validationActive)
                {
                    Validate();
                }
            }
        }
    }

    /// <summary>Gets a value indicating whether the input is empty (drives the placeholder).</summary>
    public bool IsInputEmpty => string.IsNullOrEmpty(_inputText);

    /// <summary>Gets or sets the input placeholder text.</summary>
    public string? InputPlaceholder
    {
        get => _inputPlaceholder;
        set { if (SetField(ref _inputPlaceholder, value)) OnPropertyChanged(nameof(HasInput)); }
    }

    /// <summary>Gets a value indicating whether an input field should be shown.</summary>
    public bool HasInput => _inputPlaceholder != null;

    /// <summary>Gets or sets whether the input is password mode.</summary>
    public bool InputIsPassword
    {
        get => _inputIsPassword;
        set => SetField(ref _inputIsPassword, value);
    }

    /// <summary>Gets or sets whether the input accepts multiple lines.</summary>
    public bool InputIsMultiline
    {
        get => _inputIsMultiline;
        set => SetField(ref _inputIsMultiline, value);
    }

    /// <summary>Gets or sets whether the input must not be empty.</summary>
    public bool InputIsRequired
    {
        get => _inputIsRequired;
        set => SetField(ref _inputIsRequired, value);
    }

    /// <summary>Gets or sets the maximum input length (0 = unlimited).</summary>
    public int InputMaxLength
    {
        get => _inputMaxLength;
        set => SetField(ref _inputMaxLength, Math.Max(0, value));
    }

    /// <summary>Gets the current validation message, or <c>null</c> when the input is valid.</summary>
    public string? InputError
    {
        get => _inputError;
        private set
        {
            if (SetField(ref _inputError, value))
            {
                OnPropertyChanged(nameof(HasInputError));
                OnPropertyChanged(nameof(InputErrorTag));
            }
        }
    }

    /// <summary>Gets a value indicating whether the input currently fails validation.</summary>
    public bool HasInputError => !string.IsNullOrEmpty(_inputError);

    /// <summary>Gets "Error" when the input is invalid; used as a styling hook by the input templates.</summary>
    public string? InputErrorTag => HasInputError ? "Error" : null;

    #endregion

    #region Selection and dropdown

    /// <summary>Gets or sets the selection items.</summary>
    public ObservableCollection<object>? SelectionItems
    {
        get => _selectionItems;
        set { if (SetField(ref _selectionItems, value)) OnPropertyChanged(nameof(HasSelection)); }
    }

    /// <summary>Gets a value indicating whether a selection list should be shown.</summary>
    public bool HasSelection => _selectionItems is { Count: > 0 };

    /// <summary>Gets or sets the selected item.</summary>
    public object? SelectedItem
    {
        get => _selectedItem;
        set => SetField(ref _selectedItem, value);
    }

    /// <summary>Gets or sets the selected index.</summary>
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetField(ref _selectedIndex, value);
    }

    /// <summary>Gets or sets the display member path for selection items.</summary>
    public string? SelectionDisplayMemberPath
    {
        get => _selectionDisplayMemberPath;
        set => SetField(ref _selectionDisplayMemberPath, value);
    }

    /// <summary>Gets or sets the dropdown items.</summary>
    public ObservableCollection<object>? DropdownItems
    {
        get => _dropdownItems;
        set { if (SetField(ref _dropdownItems, value)) OnPropertyChanged(nameof(HasDropdown)); }
    }

    /// <summary>Gets a value indicating whether a dropdown should be shown.</summary>
    public bool HasDropdown => _dropdownItems is { Count: > 0 };

    /// <summary>Gets or sets the dropdown selected item.</summary>
    public object? DropdownSelectedItem
    {
        get => _dropdownSelectedItem;
        set => SetField(ref _dropdownSelectedItem, value);
    }

    /// <summary>Gets or sets the dropdown selected index.</summary>
    public int DropdownSelectedIndex
    {
        get => _dropdownSelectedIndex;
        set => SetField(ref _dropdownSelectedIndex, value);
    }

    /// <summary>Gets or sets the display member path for dropdown items.</summary>
    public string? DropdownDisplayMemberPath
    {
        get => _dropdownDisplayMemberPath;
        set => SetField(ref _dropdownDisplayMemberPath, value);
    }

    #endregion

    #region Timeout, detailed text, sizing

    /// <summary>Gets or sets a value indicating whether the dialog is resizable.</summary>
    public bool IsResizable
    {
        get => _isResizable;
        set => SetField(ref _isResizable, value);
    }

    /// <summary>Gets or sets the timeout in seconds.</summary>
    public int TimeoutSeconds
    {
        get => _timeoutSeconds;
        set { if (SetField(ref _timeoutSeconds, value)) OnPropertyChanged(nameof(HasTimeout)); }
    }

    /// <summary>Gets a value indicating whether the dialog has a timeout.</summary>
    public bool HasTimeout => _timeoutSeconds > 0;

    /// <summary>Gets the timeout as a <see cref="Duration"/>, used by the countdown animation.</summary>
    public Duration TimeoutDuration => new(TimeSpan.FromSeconds(Math.Max(0, _timeoutSeconds)));

    /// <summary>Gets or sets the remaining seconds before timeout.</summary>
    public int RemainingSeconds
    {
        get => _remainingSeconds;
        set { if (SetField(ref _remainingSeconds, value)) OnPropertyChanged(nameof(TimeoutDisplayText)); }
    }

    /// <summary>Gets the timeout display text.</summary>
    public string TimeoutDisplayText =>
        HasTimeout ? string.Format(_strings.ClosesIn, Math.Max(0, _remainingSeconds)) : string.Empty;

    /// <summary>Gets or sets the detailed text content.</summary>
    public string? DetailedText
    {
        get => _detailedText;
        set { if (SetField(ref _detailedText, value)) OnPropertyChanged(nameof(HasDetailedText)); }
    }

    /// <summary>Gets a value indicating whether detailed text should be shown.</summary>
    public bool HasDetailedText => !string.IsNullOrEmpty(_detailedText);

    /// <summary>Gets or sets whether scroll to bottom is required.</summary>
    public bool RequireScrollToBottom
    {
        get => _requireScrollToBottom;
        set
        {
            if (SetField(ref _requireScrollToBottom, value))
            {
                OnAcceptStateChanged();
            }
        }
    }

    /// <summary>Gets or sets whether the user has scrolled to the bottom of the detailed text.</summary>
    public bool HasScrolledToBottom
    {
        get => _hasScrolledToBottom;
        set
        {
            if (SetField(ref _hasScrolledToBottom, value))
            {
                OnAcceptStateChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether the accept buttons are enabled.</summary>
    public bool CanAccept => !_requireScrollToBottom || _hasScrolledToBottom;

    /// <summary>Gets a value indicating whether the "scroll to the end" hint is shown.</summary>
    public bool ShowScrollHint => _requireScrollToBottom && !_hasScrolledToBottom;

    /// <summary>Gets a value indicating whether the dialog timed out.</summary>
    public bool TimedOut { get; private set; }

    /// <summary>Gets the preferred width of the dialog.</summary>
    public double? DialogWidth
    {
        get => _dialogWidth;
        set => SetField(ref _dialogWidth, value);
    }

    /// <summary>Gets the preferred height of the dialog.</summary>
    public double? DialogHeight
    {
        get => _dialogHeight;
        set => SetField(ref _dialogHeight, value);
    }

    /// <summary>Gets the minimum width of the dialog.</summary>
    public double DialogMinWidth
    {
        get => _dialogMinWidth ?? 320;
        set => SetField(ref _dialogMinWidth, value);
    }

    /// <summary>Gets the minimum height of the dialog.</summary>
    public double DialogMinHeight
    {
        get => _dialogMinHeight ?? 150;
        set => SetField(ref _dialogMinHeight, value);
    }

    /// <summary>Gets the maximum width of the dialog.</summary>
    public double DialogMaxWidth
    {
        get => _dialogMaxWidth ?? 800;
        set => SetField(ref _dialogMaxWidth, value);
    }

    /// <summary>Gets the maximum height of the dialog.</summary>
    public double DialogMaxHeight
    {
        get => _dialogMaxHeight ?? 720;
        set => SetField(ref _dialogMaxHeight, value);
    }

    /// <summary>Gets the custom header color.</summary>
    public Color? TitleBarColor
    {
        get => _titleBarColor;
        set { if (SetField(ref _titleBarColor, value)) OnPropertyChanged(nameof(HasCustomTitleBarColor)); }
    }

    /// <summary>Gets a value indicating whether a custom header color is set.</summary>
    public bool HasCustomTitleBarColor => _titleBarColor.HasValue;

    #endregion

    /// <summary>
    /// Initializes the view model with the specified options.
    /// </summary>
    /// <param name="options">The message box options.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    public void Initialize(MessageBoxOptions options) => Initialize(options, null);

    /// <summary>
    /// Initializes the view model with the specified options and text resources.
    /// </summary>
    /// <param name="options">The message box options.</param>
    /// <param name="strings">The text resources; <see cref="DialogStrings.Default"/> when null.</param>
    public void Initialize(MessageBoxOptions options, DialogStrings? strings)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Validate();

        Strings = strings ?? DialogStrings.Default;

        Title = options.Title;
        Message = options.Message;
        Icon = options.Icon;
        IconContent = options.IconContent;
        Content = options.Content;
        Exception = options.Exception;
        ShowCloseButton = options.ShowCloseButton;

        CheckboxText = options.CheckboxText;
        IsCheckboxChecked = options.CheckboxChecked;
        HyperlinkText = options.HyperlinkText;
        HyperlinkUrl = options.HyperlinkUrl;
        InputPlaceholder = options.InputPlaceholder;
        InputText = options.InputDefaultValue ?? string.Empty;
        InputIsPassword = options.InputIsPassword;
        InputIsMultiline = options.InputIsMultiline && !options.InputIsPassword;
        InputIsRequired = options.InputIsRequired;
        InputMaxLength = options.InputMaxLength;
        _inputValidator = options.InputValidator;
        SelectionDisplayMemberPath = options.SelectionDisplayMemberPath;
        DropdownDisplayMemberPath = options.DropdownDisplayMemberPath;
        IsResizable = options.IsResizable;
        DetailedText = options.DetailedText;
        RequireScrollToBottom = options.RequireScrollToBottom && !string.IsNullOrEmpty(options.DetailedText);
        HasScrolledToBottom = !RequireScrollToBottom;
        TimeoutSeconds = options.TimeoutSeconds;
        RemainingSeconds = options.TimeoutSeconds;
        _timeoutResult = options.TimeoutResult;

        DialogWidth = options.Width;
        DialogHeight = options.Height;
        if (options.MinWidth.HasValue) DialogMinWidth = options.MinWidth.Value;
        if (options.MinHeight.HasValue) DialogMinHeight = options.MinHeight.Value;
        if (options.MaxWidth.HasValue) DialogMaxWidth = options.MaxWidth.Value;
        if (options.MaxHeight.HasValue) DialogMaxHeight = options.MaxHeight.Value;
        TitleBarColor = options.TitleBarColor;

        if (options.SelectionItems is { Count: > 0 })
        {
            SelectionItems = new ObservableCollection<object>(options.SelectionItems);
            if (options.SelectionDefaultIndex >= 0 && options.SelectionDefaultIndex < options.SelectionItems.Count)
            {
                SelectedIndex = options.SelectionDefaultIndex;
                SelectedItem = options.SelectionItems[options.SelectionDefaultIndex];
            }
        }

        if (options.DropdownItems is { Count: > 0 })
        {
            DropdownItems = new ObservableCollection<object>(options.DropdownItems);
            if (options.DropdownDefaultIndex >= 0 && options.DropdownDefaultIndex < options.DropdownItems.Count)
            {
                DropdownSelectedIndex = options.DropdownDefaultIndex;
                DropdownSelectedItem = options.DropdownItems[options.DropdownDefaultIndex];
            }
        }

        Buttons.Clear();

        if (options.CustomButtons is { Count: > 0 })
        {
            foreach (var buttonDef in options.CustomButtons)
            {
                Buttons.Add(new MessageBoxButtonViewModel(buttonDef, ButtonClickCommand));
            }
        }
        else if (options.Buttons.HasValue)
        {
            GenerateStandardButtons(options.Buttons.Value);
        }

        OnAcceptStateChanged();

        if (TimeoutSeconds > 0)
        {
            StartTimeoutTimer();
        }
    }

    /// <summary>
    /// Stops the timeout timer and cleans up.
    /// </summary>
    public void StopTimeoutTimer()
    {
        if (_timeoutTimer != null)
        {
            _timeoutTimer.Stop();
            _timeoutTimer.Tick -= OnTimeoutTick;
            _timeoutTimer = null;
        }

        _copiedTimer?.Stop();
    }

    /// <summary>
    /// Dismisses the dialog the way the close button and Escape do.
    /// </summary>
    /// <remarks>
    /// Uses the button marked <see cref="MessageBoxButtonDefinition.IsCancel"/> when there is one,
    /// the only button when there is exactly one, and <see cref="MessageBoxResult.Cancel"/> otherwise.
    /// </remarks>
    public void RequestCancel()
    {
        Close(GetDismissResult(), clicked: null);
    }

    /// <summary>
    /// Gets the result reported when the dialog is dismissed without clicking a button.
    /// </summary>
    public MessageBoxResult GetDismissResult()
    {
        var cancelButton = Buttons.FirstOrDefault(b => b.IsCancel);
        if (cancelButton != null)
        {
            return cancelButton.Result;
        }

        return Buttons.Count == 1 ? Buttons[0].Result : MessageBoxResult.Cancel;
    }

    /// <summary>
    /// Runs input validation and shows the result. Returns <c>true</c> when the input is valid
    /// (or the dialog has no input).
    /// </summary>
    public bool Validate()
    {
        if (!HasInput)
        {
            InputError = null;
            return true;
        }

        var text = _inputText ?? string.Empty;
        string? error = null;

        if (_inputIsRequired && string.IsNullOrWhiteSpace(text))
        {
            error = _strings.RequiredField;
        }
        else if (_inputValidator != null)
        {
            try
            {
                error = _inputValidator(text);
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        }

        InputError = string.IsNullOrEmpty(error) ? null : error;
        return InputError == null;
    }

    private void StartTimeoutTimer()
    {
        _timeoutTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timeoutTimer.Tick += OnTimeoutTick;
        _timeoutTimer.Start();
    }

    private void OnTimeoutTick(object? sender, EventArgs e)
    {
        RemainingSeconds--;
        if (RemainingSeconds <= 0)
        {
            StopTimeoutTimer();
            TimedOut = true;
            Close(_timeoutResult, clicked: null);
        }
    }

    private void GenerateStandardButtons(MessageBoxButtons buttons)
    {
        var s = _strings;
        switch (buttons)
        {
            case MessageBoxButtons.OK:
                AddButton(s.Ok, MessageBoxResult.OK, ButtonStyle.Primary, isDefault: true, isCancel: true);
                break;

            case MessageBoxButtons.OKCancel:
                AddButton(s.Ok, MessageBoxResult.OK, ButtonStyle.Primary, isDefault: true);
                AddButton(s.Cancel, MessageBoxResult.Cancel, ButtonStyle.Default, isCancel: true);
                break;

            case MessageBoxButtons.YesNo:
                AddButton(s.Yes, MessageBoxResult.Yes, ButtonStyle.Primary, isDefault: true);
                AddButton(s.No, MessageBoxResult.No, ButtonStyle.Default, isCancel: true);
                break;

            case MessageBoxButtons.YesNoCancel:
                AddButton(s.Yes, MessageBoxResult.Yes, ButtonStyle.Primary, isDefault: true);
                AddButton(s.No, MessageBoxResult.No, ButtonStyle.Default);
                AddButton(s.Cancel, MessageBoxResult.Cancel, ButtonStyle.Default, isCancel: true);
                break;

            case MessageBoxButtons.RetryCancel:
                AddButton(s.Retry, MessageBoxResult.Yes, ButtonStyle.Primary, isDefault: true);
                AddButton(s.Cancel, MessageBoxResult.Cancel, ButtonStyle.Default, isCancel: true);
                break;

            case MessageBoxButtons.AbortRetryIgnore:
                AddButton(s.Abort, MessageBoxResult.Cancel, ButtonStyle.Danger);
                AddButton(s.Retry, MessageBoxResult.Yes, ButtonStyle.Primary, isDefault: true);
                AddButton(s.Ignore, MessageBoxResult.No, ButtonStyle.Default);
                break;
        }
    }

    private void AddButton(string text, MessageBoxResult result, ButtonStyle style, bool isDefault = false, bool isCancel = false)
    {
        var definition = new MessageBoxButtonDefinition
        {
            Text = text,
            Result = result,
            Style = style,
            IsDefault = isDefault,
            IsCancel = isCancel
        };

        Buttons.Add(new MessageBoxButtonViewModel(definition, ButtonClickCommand));
    }

    private static bool IsAcceptResult(MessageBoxResult result) =>
        result is MessageBoxResult.OK or MessageBoxResult.Yes;

    private void OnAcceptStateChanged()
    {
        OnPropertyChanged(nameof(CanAccept));
        OnPropertyChanged(nameof(ShowScrollHint));

        foreach (var button in Buttons)
        {
            button.IsEnabled = button.IsCancel || !IsAcceptResult(button.Result) || CanAccept;
        }
    }

    private void OnButtonClick(MessageBoxButtonViewModel? buttonViewModel)
    {
        if (buttonViewModel == null || !buttonViewModel.IsEnabled)
        {
            return;
        }

        var accepting = IsAcceptResult(buttonViewModel.Result) && !buttonViewModel.IsCancel;

        if (accepting && !CanAccept)
        {
            return;
        }

        if (accepting)
        {
            _validationActive = true;
            if (!Validate())
            {
                return;
            }
        }

        if (buttonViewModel.CustomCommand?.CanExecute(buttonViewModel.CustomCommandParameter) == true)
        {
            buttonViewModel.CustomCommand.Execute(buttonViewModel.CustomCommandParameter);
        }

        Close(buttonViewModel.Result, buttonViewModel);
    }

    private void Close(MessageBoxResult result, MessageBoxButtonViewModel? clicked)
    {
        StopTimeoutTimer();
        ClickedButton = clicked;
        Result = result;
        CloseRequested?.Invoke(this, result);
    }

    private string BuildCopyText()
    {
        // Mirrors the classic Win32 message box Ctrl+C format.
        var divider = new string('-', 27);
        var text = $"{divider}{Environment.NewLine}{Title}{Environment.NewLine}{divider}{Environment.NewLine}{Message}";

        if (Buttons.Count > 0)
        {
            text += $"{Environment.NewLine}{divider}{Environment.NewLine}{string.Join("   ", Buttons.Select(b => b.Text))}";
        }

        if (HasException)
        {
            text += $"{Environment.NewLine}{divider}{Environment.NewLine}{FullExceptionText}";
        }

        return text + Environment.NewLine + divider;
    }

    private void CopyToClipboard(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            // The clipboard can be locked by another process; copying is best-effort.
            return;
        }

        IsCopied = true;
        _copiedTimer ??= CreateCopiedTimer();
        _copiedTimer.Stop();
        _copiedTimer.Start();
    }

    private DispatcherTimer CreateCopiedTimer()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            IsCopied = false;
        };
        return timer;
    }

    private void OnOpenHyperlink()
    {
        if (string.IsNullOrEmpty(_hyperlinkUrl))
        {
            return;
        }

        // Only hand web and mail links to the shell. Anything else (file paths, executables)
        // could launch arbitrary programs if the URL came from untrusted data.
        if (!Uri.TryCreate(_hyperlinkUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeMailto))
        {
            Debug.WriteLine($"[FluentDialogs] Ignored hyperlink with unsupported scheme: {_hyperlinkUrl}");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri.AbsoluteUri,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FluentDialogs] Failed to open hyperlink: {ex.Message}");
        }
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;

        public RelayCommand(Action execute)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute();
    }

    private sealed class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;

        public RelayCommand(Action<T?> execute)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute(parameter is T typedParameter ? typedParameter : default);
    }
}
