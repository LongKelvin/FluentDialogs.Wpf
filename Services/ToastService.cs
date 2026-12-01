using System.Windows;
using System.Windows.Threading;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.Views;

namespace FluentDialogs.Services;

/// <summary>
/// Provides methods for displaying non-modal toast notifications.
/// </summary>
/// <remarks>
/// Toasts are stacked in one transparent, topmost window per screen position, on the monitor that
/// shows the active application window. They never take keyboard focus. Every method can be called
/// from any thread.
/// </remarks>
public sealed class ToastService : IToastService
{
    private readonly Dictionary<ToastPosition, ToastContainerWindow> _containers = new();
    private readonly IFluentDialogThemeService? _themeService;
    private int _maxToasts = 5;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToastService"/> class.
    /// </summary>
    public ToastService()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ToastService"/> class with theme support.
    /// </summary>
    /// <param name="themeService">The theme service that loads the FluentDialogs theme.</param>
    public ToastService(IFluentDialogThemeService themeService)
    {
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
    }

    /// <inheritdoc/>
    public ToastPosition DefaultPosition { get; set; } = ToastPosition.TopRight;

    /// <inheritdoc/>
    public int MaxToasts
    {
        get => _maxToasts;
        set => _maxToasts = Math.Max(1, value);
    }

    /// <inheritdoc/>
    public void Show(ToastOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        RunOnUiThread(() => ShowInternal(options));
    }

    /// <inheritdoc/>
    public void ShowInfo(string message, string? title = null, TimeSpan? duration = null) =>
        Show(Create(ToastType.Info, message, title, duration ?? TimeSpan.FromSeconds(4)));

    /// <inheritdoc/>
    public void ShowSuccess(string message, string? title = null, TimeSpan? duration = null) =>
        Show(Create(ToastType.Success, message, title, duration ?? TimeSpan.FromSeconds(4)));

    /// <inheritdoc/>
    public void ShowWarning(string message, string? title = null, TimeSpan? duration = null) =>
        Show(Create(ToastType.Warning, message, title, duration ?? TimeSpan.FromSeconds(5)));

    /// <inheritdoc/>
    public void ShowError(string message, string? title = null, TimeSpan? duration = null) =>
        Show(Create(ToastType.Error, message, title, duration ?? TimeSpan.FromSeconds(6)));

    /// <inheritdoc/>
    public void CloseAll()
    {
        RunOnUiThread(() =>
        {
            foreach (var container in _containers.Values.ToList())
            {
                container.CloseAllToasts();
            }
        });
    }

    private ToastOptions Create(ToastType type, string message, string? title, TimeSpan duration) => new()
    {
        Message = message,
        Title = title,
        Type = type,
        Duration = duration,
        Position = DefaultPosition
    };

    private void ShowInternal(ToastOptions options)
    {
        ThemeBootstrap.Ensure(_themeService);

        if (!_containers.TryGetValue(options.Position, out var container))
        {
            container = new ToastContainerWindow { Position = options.Position };
            var position = options.Position;
            container.Closed += (_, _) => _containers.Remove(position);
            _containers[position] = container;

            // A hidden container still counts as an open window, which would keep the app alive
            // after the main window closes (ShutdownMode.OnLastWindowClose). Close it with the main window.
            if (Application.Current?.MainWindow is { } mainWindow && mainWindow != container)
            {
                var target = container;
                mainWindow.Closed += (_, _) => target.Close();
            }
        }

        container.AddToast(options, MaxToasts);
    }

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher
            ?? throw new InvalidOperationException(
                "Cannot show toast: Application.Current is null. " +
                "Ensure the WPF application is running before displaying toasts.");

        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(DispatcherPriority.Normal, action);
        }
    }
}
