using System.Windows;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.Services;

namespace FluentDialogs.Views;

/// <summary>
/// Transparent, topmost window that stacks toast notifications at one screen position.
/// </summary>
/// <remarks>
/// Top positions show the newest toast first; bottom positions show it last (closest to the edge),
/// matching how Windows stacks notifications.
/// </remarks>
public partial class ToastContainerWindow : Window
{
    private const double EdgeMargin = 4;

    private readonly List<ToastControl> _toasts = [];
    private ToastPosition _position = ToastPosition.TopRight;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToastContainerWindow"/> class.
    /// </summary>
    public ToastContainerWindow()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdatePosition();
    }

    /// <summary>
    /// Gets the number of toasts currently displayed (including ones animating out).
    /// </summary>
    public int ToastCount => _toasts.Count;

    /// <summary>
    /// Gets or sets the screen position of this container.
    /// </summary>
    public ToastPosition Position
    {
        get => _position;
        set
        {
            _position = value;
            UpdatePosition();
        }
    }

    private bool IsTopAnchored => _position is ToastPosition.TopLeft or ToastPosition.TopRight or ToastPosition.TopCenter;

    /// <summary>
    /// Adds a toast notification to the container.
    /// </summary>
    /// <param name="options">The toast options.</param>
    /// <param name="maxToasts">The maximum number of toasts kept on screen.</param>
    public void AddToast(ToastOptions options, int maxToasts)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Close the oldest toasts that are still open. Closing is animated, so only count toasts
        // that are not already on their way out (looping on Items.Count here would never end).
        var open = _toasts.Where(t => !t.IsClosing).ToList();
        var excess = open.Count - Math.Max(1, maxToasts) + 1;
        for (var i = 0; i < excess; i++)
        {
            open[i].Close();
        }

        var toast = new ToastControl(options, slideFromTop: IsTopAnchored);
        toast.Closing += OnToastClosed;
        _toasts.Add(toast);

        if (IsTopAnchored)
        {
            ToastContainer.Children.Insert(0, toast);
        }
        else
        {
            ToastContainer.Children.Add(toast);
        }

        if (!IsVisible)
        {
            Show();
        }

        UpdatePosition();
    }

    /// <summary>
    /// Closes all displayed toasts.
    /// </summary>
    public void CloseAllToasts()
    {
        foreach (var toast in _toasts.ToList())
        {
            toast.Close();
        }
    }

    private void OnToastClosed(object? sender, EventArgs e)
    {
        if (sender is not ToastControl toast)
        {
            return;
        }

        toast.Closing -= OnToastClosed;
        _toasts.Remove(toast);
        ToastContainer.Children.Remove(toast);

        if (_toasts.Count == 0)
        {
            Hide();
        }
    }

    private void UpdatePosition()
    {
        var reference = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != this)
                        ?? Application.Current?.MainWindow;
        var area = NativeMethods.GetWorkArea(reference is { IsLoaded: true } ? reference : null);

        var width = ActualWidth;
        var height = ActualHeight;

        Left = _position switch
        {
            ToastPosition.TopLeft or ToastPosition.BottomLeft => area.Left + EdgeMargin,
            ToastPosition.TopCenter or ToastPosition.BottomCenter => area.Left + ((area.Width - width) / 2),
            _ => area.Right - width - EdgeMargin
        };

        Top = IsTopAnchored
            ? area.Top + EdgeMargin
            : area.Bottom - height - EdgeMargin;
    }
}
