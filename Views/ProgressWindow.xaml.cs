using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FluentDialogs.Models;
using FluentDialogs.Services;

namespace FluentDialogs.Views;

/// <summary>
/// Progress dialog window that displays operation progress with optional cancellation.
/// </summary>
/// <remarks>
/// All <see cref="IProgressController"/> members are thread-safe and never block the caller:
/// updates from background threads are coalesced into at most one pending UI-thread update.
/// </remarks>
public partial class ProgressWindow : Window, IProgressController, INotifyPropertyChanged
{
    // The token source is intentionally never disposed: callers may keep the token after the
    // window closes, and a CancellationTokenSource without timers holds no unmanaged resources.
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly TaskCompletionSource _closedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private DialogStrings _strings = DialogStrings.Default;
    private OwnerOverlay? _ownerOverlay;
    private string _dialogTitle = string.Empty;
    private string _message = string.Empty;
    private string? _detail;
    private string _cancelText = "Cancel";
    private double _progress;
    private bool _isIndeterminate = true;
    private bool _showPercentage = true;
    private bool _isCancellable = true;
    private bool _closeAllowed;

    // Pending values from background threads (see Queue/Flush).
    private readonly object _pendingLock = new();
    private readonly Action _flushAction;
    private double? _pendingProgress;
    private string? _pendingMessage;
    private bool _hasPendingMessage;
    private bool? _pendingIndeterminate;
    private string? _pendingDetail;
    private bool _hasPendingDetail;
    private bool _flushScheduled;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProgressWindow"/> class.
    /// </summary>
    public ProgressWindow()
    {
        _flushAction = Flush;
        InitializeComponent();
        DataContext = this;
        Loaded += OnLoaded;
    }

    /// <summary>Occurs when a property value changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the dialog title.</summary>
    public string DialogTitle
    {
        get => _dialogTitle;
        set
        {
            if (SetField(ref _dialogTitle, value ?? string.Empty))
            {
                Title = _dialogTitle;
            }
        }
    }

    /// <summary>Gets or sets the message displayed in the dialog.</summary>
    public string Message
    {
        get => _message;
        set => SetField(ref _message, value ?? string.Empty);
    }

    /// <summary>Gets or sets the secondary line under the progress bar.</summary>
    public string? Detail
    {
        get => _detail;
        set
        {
            if (SetField(ref _detail, value))
            {
                OnPropertyChanged(nameof(DetailVisibility));
            }
        }
    }

    /// <summary>Gets the visibility of the detail line.</summary>
    public Visibility DetailVisibility => string.IsNullOrEmpty(_detail) ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Gets or sets the current progress value (0-100).</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            var clamped = double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 100);
            if (Math.Abs(_progress - clamped) > 0.01)
            {
                _progress = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PercentageText));
            }
        }
    }

    /// <summary>Gets the formatted percentage.</summary>
    public string PercentageText => string.Create(CultureInfo.CurrentCulture, $"{_progress:F0}%");

    /// <summary>Gets or sets a value indicating whether the progress is indeterminate.</summary>
    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set
        {
            if (SetField(ref _isIndeterminate, value))
            {
                OnPropertyChanged(nameof(PercentageVisibility));
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether to show the percentage text.</summary>
    public bool ShowPercentage
    {
        get => _showPercentage;
        set
        {
            if (SetField(ref _showPercentage, value))
            {
                OnPropertyChanged(nameof(PercentageVisibility));
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the operation can be cancelled.</summary>
    public bool IsCancellable
    {
        get => _isCancellable;
        set
        {
            if (SetField(ref _isCancellable, value))
            {
                OnPropertyChanged(nameof(CancelButtonVisibility));
            }
        }
    }

    /// <summary>Gets the cancel button text.</summary>
    public string CancelText
    {
        get => _cancelText;
        private set => SetField(ref _cancelText, value);
    }

    /// <summary>Gets the visibility of the percentage text.</summary>
    public Visibility PercentageVisibility =>
        !IsIndeterminate && ShowPercentage ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Gets the visibility of the cancel button.</summary>
    public Visibility CancelButtonVisibility =>
        IsCancellable ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc/>
    public bool IsCancellationRequested => _cancellationTokenSource.IsCancellationRequested;

    /// <inheritdoc/>
    public CancellationToken CancellationToken => _cancellationTokenSource.Token;

    /// <summary>Gets a task that completes when the window has closed.</summary>
    internal Task ClosedTask => _closedTcs.Task;

    /// <inheritdoc/>
    void IProgressController.SetProgress(double value) => Queue(progress: value);

    /// <inheritdoc/>
    void IProgressController.SetMessage(string message) => Queue(message: message, hasMessage: true);

    /// <inheritdoc/>
    void IProgressController.SetIndeterminate(bool isIndeterminate) => Queue(indeterminate: isIndeterminate);

    /// <inheritdoc/>
    void IProgressController.SetDetail(string? detail) => Queue(detail: detail, hasDetail: true);

    /// <inheritdoc/>
    void IProgressController.Report(double value, string? message) =>
        Queue(progress: value, message: message, hasMessage: message != null);

    // ── Coalesced updates ─────────────────────────────────────────────
    // Background threads often report thousands of times per second. Posting one dispatcher
    // operation per report floods the UI queue and allocates heavily, so reports only record
    // the latest values and at most one flush is queued at a time. The UI shows the newest state.

    private void Queue(double? progress = null, string? message = null, bool hasMessage = false,
                       bool? indeterminate = null, string? detail = null, bool hasDetail = false)
    {
        lock (_pendingLock)
        {
            if (progress.HasValue) _pendingProgress = progress;
            if (hasMessage) { _pendingMessage = message; _hasPendingMessage = true; }
            if (indeterminate.HasValue) _pendingIndeterminate = indeterminate;
            if (hasDetail) { _pendingDetail = detail; _hasPendingDetail = true; }

            if (Dispatcher.CheckAccess())
            {
                // On the UI thread: apply now (this also applies anything queued from other threads first).
                _flushScheduled = false;
            }
            else
            {
                if (_flushScheduled || Dispatcher.HasShutdownStarted)
                {
                    return;
                }

                _flushScheduled = true;
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, _flushAction);
                return;
            }
        }

        Flush();
    }

    private void Flush()
    {
        double? progress;
        string? message, detail;
        bool hasMessage, hasDetail;
        bool? indeterminate;

        lock (_pendingLock)
        {
            progress = _pendingProgress;
            message = _pendingMessage;
            hasMessage = _hasPendingMessage;
            indeterminate = _pendingIndeterminate;
            detail = _pendingDetail;
            hasDetail = _hasPendingDetail;

            _pendingProgress = null;
            _pendingMessage = null;
            _hasPendingMessage = false;
            _pendingIndeterminate = null;
            _pendingDetail = null;
            _hasPendingDetail = false;
            _flushScheduled = false;
        }

        if (indeterminate.HasValue) IsIndeterminate = indeterminate.Value;
        if (progress.HasValue) Progress = progress.Value;
        if (hasMessage) Message = message ?? string.Empty;
        if (hasDetail) Detail = detail;
    }

    /// <inheritdoc/>
    Task IProgressController.CloseAsync()
    {
        if (_closedTcs.Task.IsCompleted || Dispatcher.HasShutdownStarted)
        {
            return Task.CompletedTask;
        }

        if (Dispatcher.CheckAccess())
        {
            CloseInternal();
        }
        else
        {
            Dispatcher.BeginInvoke(CloseInternal);
        }

        return _closedTcs.Task;
    }

    /// <summary>
    /// Initializes the window with the specified options.
    /// </summary>
    /// <param name="options">The progress options.</param>
    /// <param name="strings">Text resources; <see cref="DialogStrings.Default"/> when null.</param>
    internal void Initialize(ProgressOptions options, DialogStrings? strings = null)
    {
        _strings = strings ?? DialogStrings.Default;
        CancelText = _strings.Cancel;

        DialogTitle = string.IsNullOrEmpty(options.Title) ? _strings.ProgressTitle : options.Title;
        Message = options.Message;
        Detail = options.Detail;
        IsIndeterminate = options.IsIndeterminate;
        IsCancellable = options.IsCancellable;
        ShowPercentage = options.ShowPercentage;
        Progress = options.InitialProgress;

        if (options.Width.HasValue)
        {
            // Width is the visible card width; add the transparent shadow margin.
            Width = options.Width.Value + Root.Margin.Left + Root.Margin.Right;
        }
    }

    /// <summary>
    /// Dims and/or disables the owner window until this window closes.
    /// </summary>
    internal void AttachOwnerOverlay(bool dim, bool block)
    {
        _ownerOverlay = OwnerOverlay.Attach(Owner, dim, block);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (MessageBoxWindow.AnimationsEnabled)
        {
            Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(167)));
        }

        if (IsCancellable)
        {
            CancelButton.Focus();
        }
    }

    private void CloseInternal()
    {
        if (_closedTcs.Task.IsCompleted)
        {
            return;
        }

        _closeAllowed = true;

        if (IsLoaded || IsVisible)
        {
            Close();
        }
        else
        {
            _ownerOverlay?.Dispose();
            _closedTcs.TrySetResult();
        }
    }

    private void RequestCancel()
    {
        if (!IsCancellable || _cancellationTokenSource.IsCancellationRequested)
        {
            return;
        }

        _cancellationTokenSource.Cancel();
        CancelButton.IsEnabled = false;
        CancelText = _strings.Cancelling;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => RequestCancel();

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // Mouse released before DragMove started.
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnClosing(CancelEventArgs e)
    {
        // The operation owns the window's lifetime. Alt+F4 asks to cancel instead of closing.
        if (!_closeAllowed && !Dispatcher.HasShutdownStarted)
        {
            e.Cancel = true;
            RequestCancel();
            return;
        }

        base.OnClosing(e);
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _ownerOverlay?.Dispose();
        _ownerOverlay = null;

        // Re-activate the owner so focus doesn't jump to another application.
        Owner?.Activate();

        Loaded -= OnLoaded;
        base.OnClosed(e);
        _closedTcs.TrySetResult();
    }

    /// <summary>
    /// Raises the <see cref="PropertyChanged"/> event.
    /// </summary>
    /// <param name="propertyName">The name of the property that changed.</param>
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
}
