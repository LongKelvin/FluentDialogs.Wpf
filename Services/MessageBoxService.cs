using System.Media;
using System.Windows;
using System.Windows.Threading;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.ViewModels;
using FluentDialogs.Views;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;
using DialogResult = FluentDialogs.Models.DialogResult;

namespace FluentDialogs.Services;

/// <summary>
/// Provides methods for displaying message box dialogs with Windows 11 Fluent Design.
/// </summary>
/// <remarks>
/// This service is designed to be used with dependency injection and handles UI thread
/// marshaling automatically. All dialog methods can be called from any thread.
/// </remarks>
public sealed class MessageBoxService : IMessageBoxService
{
    private readonly IMessageBoxThemeService? _legacyThemeService;
    private readonly IFluentDialogThemeService? _themeService;
    private readonly FluentDialogOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxService"/> class.
    /// </summary>
    public MessageBoxService()
        : this(null, null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxService"/> class with v1 theme support.
    /// </summary>
    /// <param name="themeService">The theme service whose <see cref="IMessageBoxThemeService.CurrentTheme"/> is applied to dialogs.</param>
    public MessageBoxService(IMessageBoxThemeService themeService)
        : this(themeService ?? throw new ArgumentNullException(nameof(themeService)), null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxService"/> class with v2 theme support.
    /// </summary>
    /// <param name="themeService">The v1 theme service (legacy adapter).</param>
    /// <param name="v2ThemeService">The v2 theme service for advanced theming.</param>
    public MessageBoxService(IMessageBoxThemeService themeService, IFluentDialogThemeService v2ThemeService)
        : this(
            themeService ?? throw new ArgumentNullException(nameof(themeService)),
            v2ThemeService ?? throw new ArgumentNullException(nameof(v2ThemeService)),
            null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxService"/> class with theming and behavior options.
    /// This is the constructor used by <see cref="ServiceCollectionExtensions.AddFluentDialogs"/>.
    /// </summary>
    /// <param name="themeService">The v1 theme service (legacy adapter).</param>
    /// <param name="v2ThemeService">The v2 theme service.</param>
    /// <param name="options">Library options (strings, sounds, owner dimming).</param>
    public MessageBoxService(IMessageBoxThemeService? themeService, IFluentDialogThemeService? v2ThemeService, FluentDialogOptions? options)
    {
        _legacyThemeService = themeService;
        _themeService = v2ThemeService;
        _options = options ?? new FluentDialogOptions { Strings = DialogStrings.Default };
    }

    private DialogStrings Strings => _options.Strings;

    /// <inheritdoc/>
    public async Task<MessageBoxResult> ShowAsync(MessageBoxOptions options)
    {
        var result = await ShowExtendedAsync(options).ConfigureAwait(false);
        return result.Result;
    }

    /// <inheritdoc/>
    public Task<DialogResult> ShowExtendedAsync(MessageBoxOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.Validate();

        return RunOnUiThreadAsync(() => ShowDialogInternal(options));
    }

    /// <inheritdoc/>
    public Task<MessageBoxResult> InfoAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.InformationTitle,
            Message = message,
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK
        });

    /// <inheritdoc/>
    public Task<MessageBoxResult> ConfirmAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.ConfirmTitle,
            Message = message,
            Icon = MessageBoxIcon.Question,
            Buttons = MessageBoxButtons.YesNo
        });

    /// <inheritdoc/>
    public Task<MessageBoxResult> ErrorAsync(string message, Exception? exception = null) =>
        ShowAsync(new MessageBoxOptions
        {
            Title = Strings.ErrorTitle,
            Message = message,
            Icon = MessageBoxIcon.Error,
            Buttons = MessageBoxButtons.OK,
            Exception = exception
        });

    /// <inheritdoc/>
    public Task<MessageBoxResult> WarningAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.WarningTitle,
            Message = message,
            Icon = MessageBoxIcon.Warning,
            Buttons = MessageBoxButtons.OK
        });

    /// <inheritdoc/>
    public Task<DialogResult> ConfirmWithCheckboxAsync(string message, string checkboxText, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.ConfirmTitle,
            Message = message,
            Icon = MessageBoxIcon.Question,
            Buttons = MessageBoxButtons.YesNo,
            CheckboxText = checkboxText
        });

    /// <inheritdoc/>
    public Task<DialogResult> InputAsync(string message, string placeholder, string? defaultValue = null, string? title = null, bool isPassword = false) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.InputTitle,
            Message = message,
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = placeholder,
            InputDefaultValue = defaultValue,
            InputIsPassword = isPassword
        });

    /// <inheritdoc/>
    public Task<DialogResult> SelectAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        return ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.SelectTitle,
            Message = message,
            Buttons = MessageBoxButtons.OKCancel,
            SelectionItems = items.Cast<object>().ToList().AsReadOnly(),
            SelectionDisplayMemberPath = displayMemberPath,
            SelectionDefaultIndex = defaultIndex
        });
    }

    /// <inheritdoc/>
    public Task<DialogResult> DropdownAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        return ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.SelectTitle,
            Message = message,
            Buttons = MessageBoxButtons.OKCancel,
            DropdownItems = items.Cast<object>().ToList().AsReadOnly(),
            DropdownDisplayMemberPath = displayMemberPath,
            DropdownDefaultIndex = defaultIndex
        });
    }

    /// <inheritdoc/>
    public Task<DialogResult> LicenseAsync(string title, string message, string detailedText, bool requireScrollToBottom = true) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title,
            Message = message,
            Buttons = MessageBoxButtons.OKCancel,
            DetailedText = detailedText,
            RequireScrollToBottom = requireScrollToBottom,
            IsResizable = true,
            Width = 608,
            MinHeight = 400,
            MaxHeight = 760
        });

    /// <inheritdoc/>
    public Task<DialogResult> TimeoutAsync(string message, int timeoutSeconds, MessageBoxResult timeoutResult = MessageBoxResult.Cancel, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? Strings.InformationTitle,
            Message = message,
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK,
            TimeoutSeconds = timeoutSeconds,
            TimeoutResult = timeoutResult
        });

    /// <inheritdoc/>
    public Task<IProgressController> ShowProgressAsync(ProgressOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return RunOnUiThreadAsync<IProgressController>(() => ShowProgressInternal(options));
    }

    /// <inheritdoc/>
    public async Task<T?> RunWithProgressAsync<T>(Func<IProgress<double>, CancellationToken, Task<T>> operation, ProgressOptions options)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(options);

        var controller = await ShowProgressAsync(options);

        try
        {
            return await operation(new ControllerProgress(controller), controller.CancellationToken);
        }
        catch (OperationCanceledException) when (controller.CancellationToken.IsCancellationRequested)
        {
            // The user pressed Cancel. Other cancellations are real errors and propagate.
            return default;
        }
        finally
        {
            await controller.CloseAsync();
        }
    }

    /// <inheritdoc/>
    public async Task RunWithProgressAsync(Func<IProgress<double>, CancellationToken, Task> operation, ProgressOptions options)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(options);

        var controller = await ShowProgressAsync(options);

        try
        {
            await operation(new ControllerProgress(controller), controller.CancellationToken);
        }
        catch (OperationCanceledException) when (controller.CancellationToken.IsCancellationRequested)
        {
            // The user pressed Cancel. Other cancellations are real errors and propagate.
        }
        finally
        {
            await controller.CloseAsync();
        }
    }

    // ═══════════════ Internals ═══════════════

    private static Task<T> RunOnUiThreadAsync<T>(Func<T> func)
    {
        var dispatcher = Application.Current?.Dispatcher
            ?? throw new InvalidOperationException(
                "Cannot show dialog: Application.Current is null. " +
                "Ensure the WPF application is running before displaying dialogs.");

        if (dispatcher.CheckAccess())
        {
            try
            {
                return Task.FromResult(func());
            }
            catch (Exception ex)
            {
                return Task.FromException<T>(ex);
            }
        }

        return dispatcher.InvokeAsync(func, DispatcherPriority.Normal).Task;
    }

    private void EnsureTheme()
    {
        if (_themeService != null)
        {
            _themeService.EnsureThemeLoaded();
            return;
        }

        if (_legacyThemeService != null)
        {
            // v1 path: the v2 windows need the v2 resources, so drive the shared theme service
            // with the legacy service's Light/Dark choice.
            var fallback = ThemeBootstrap.Fallback;
            fallback.EnsureThemeLoaded();
            if (fallback.CurrentPreset != _legacyThemeService.CurrentTheme)
            {
                fallback.ApplyPreset(_legacyThemeService.CurrentTheme);
            }

            return;
        }

        ThemeBootstrap.Ensure(null);
    }

    private DialogResult ShowDialogInternal(MessageBoxOptions options)
    {
        EnsureTheme();

        var viewModel = new MessageBoxViewModel();
        viewModel.Initialize(options, Strings);

        // Already cancelled: report the dismiss result without flashing a window.
        if (options.CancellationToken.IsCancellationRequested)
        {
            viewModel.StopTimeoutTimer();
            return new DialogResult { Result = viewModel.GetDismissResult(), WasCancelled = true };
        }

        var window = new MessageBoxWindow { DataContext = viewModel };
        var owner = ResolveOwner(options.Owner, window);
        ApplyOwner(window, owner);

        var wasCancelled = false;
        using var registration = options.CancellationToken.CanBeCanceled
            ? options.CancellationToken.Register(() => window.Dispatcher.BeginInvoke(() =>
            {
                wasCancelled = true;
                viewModel.RequestCancel();
            }))
            : default;

        using var overlay = OwnerOverlay.Attach(owner, options.DimOwner ?? _options.DimOwnerWindow, block: false);

        if (options.PlaySound ?? _options.PlaySounds)
        {
            PlaySound(options.Icon);
        }

        window.ShowDialog();

        return new DialogResult
        {
            Result = window.Result,
            IsChecked = viewModel.IsCheckboxChecked,
            InputText = viewModel.InputText,
            SelectedItem = viewModel.SelectedItem,
            SelectedIndex = viewModel.SelectedIndex,
            DropdownSelectedItem = viewModel.DropdownSelectedItem,
            DropdownSelectedIndex = viewModel.DropdownSelectedIndex,
            TimedOut = viewModel.TimedOut,
            WasCancelled = wasCancelled,
            ClickedButton = viewModel.ClickedButton?.Definition
        };
    }

    private IProgressController ShowProgressInternal(ProgressOptions options)
    {
        EnsureTheme();

        var window = new ProgressWindow();
        window.Initialize(options, Strings);

        var owner = ResolveOwner(options.Owner, window);
        ApplyOwner(window, owner);
        window.AttachOwnerOverlay(dim: _options.DimOwnerWindow && options.BlockOwner, block: options.BlockOwner);

        // Non-modal so the caller keeps control and can report progress.
        window.Show();

        return window;
    }

    private static void ApplyOwner(Window window, Window? owner)
    {
        if (owner != null)
        {
            window.Owner = owner;
        }
        else
        {
            // Without an owner the dialog must be reachable from the taskbar and start centered.
            window.ShowInTaskbar = true;
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    private static Window? ResolveOwner(Window? requested, Window dialog)
    {
        static bool IsUsable(Window? w, Window dialog) =>
            w != null && w != dialog && w.IsLoaded && w.IsVisible && w is not ToastContainerWindow;

        if (IsUsable(requested, dialog))
        {
            return requested;
        }

        var application = Application.Current;
        if (application == null)
        {
            return null;
        }

        var active = application.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && IsUsable(w, dialog));
        if (active != null)
        {
            return active;
        }

        return IsUsable(application.MainWindow, dialog) ? application.MainWindow : null;
    }

    private static void PlaySound(MessageBoxIcon icon)
    {
        try
        {
            switch (icon)
            {
                case MessageBoxIcon.Error:
                    SystemSounds.Hand.Play();
                    break;
                case MessageBoxIcon.Warning:
                    SystemSounds.Exclamation.Play();
                    break;
                case MessageBoxIcon.Question:
                    SystemSounds.Question.Play();
                    break;
                case MessageBoxIcon.Info:
                case MessageBoxIcon.Success:
                    SystemSounds.Asterisk.Play();
                    break;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException)
        {
            // Sound is a nicety; never fail a dialog because of it.
        }
    }

    /// <summary>
    /// Forwards progress reports straight to the controller (thread-safe), avoiding
    /// <see cref="Progress{T}"/>'s dependency on the caller's synchronization context.
    /// </summary>
    private sealed class ControllerProgress(IProgressController controller) : IProgress<double>
    {
        public void Report(double value) => controller.SetProgress(value);
    }
}
