using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FluentDialogs.Models;
using FluentDialogs.ViewModels;
using FluentDialogs.Views;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Gallery;

/// <summary>
/// Renders dialogs, progress windows and toasts to bitmaps using the library's real windows,
/// shown off-screen. All previews of a page are opened together, so a page costs one
/// animation wait instead of one per example.
/// </summary>
public static class PreviewRenderer
{
    private const double OffScreen = -20000;
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(380);

    /// <summary>
    /// Renders each captured options object. Entries that are null or unsupported produce null.
    /// </summary>
    public static async Task<BitmapSource?[]> RenderAsync(IReadOnlyList<object?> captures, CancellationToken cancellationToken)
    {
        var results = new BitmapSource?[captures.Count];
        var opened = new List<(int Index, Window Window, Action Cleanup)>();

        try
        {
            for (var i = 0; i < captures.Count; i++)
            {
                var item = captures[i] switch
                {
                    MessageBoxOptions o => OpenDialog(o),
                    ProgressOptions o => OpenProgress(o),
                    ToastOptions o => OpenToast(o),
                    _ => default((Window, Action)?)
                };

                if (item is { } open)
                {
                    opened.Add((i, open.Item1, open.Item2));
                }
            }

            if (opened.Count == 0)
            {
                return results;
            }

            // Let open animations finish.
            await Task.Delay(SettleTime, cancellationToken);

            foreach (var (index, window, _) in opened)
            {
                results[index] = Capture(window);
            }

            return results;
        }
        finally
        {
            foreach (var (_, window, cleanup) in opened)
            {
                cleanup();
            }
        }
    }

    private static (Window, Action) OpenDialog(MessageBoxOptions options)
    {
        var vm = new MessageBoxViewModel();
        vm.Initialize(options, DialogStrings.Default);

        var window = new MessageBoxWindow { DataContext = vm };
        Place(window);
        window.Show();

        // Clearing the DataContext lets the window close immediately instead of running its
        // dismiss logic.
        return (window, () =>
        {
            vm.StopTimeoutTimer();
            window.DataContext = null;
            window.Close();
        });
    }

    private static (Window, Action) OpenProgress(ProgressOptions options)
    {
        var window = new ProgressWindow
        {
            DialogTitle = string.IsNullOrEmpty(options.Title) ? DialogStrings.Default.ProgressTitle : options.Title,
            Message = options.Message,
            Detail = options.Detail,
            IsIndeterminate = options.IsIndeterminate,
            IsCancellable = options.IsCancellable,
            ShowPercentage = options.ShowPercentage,
            Progress = options.IsIndeterminate ? 0 : Math.Max(options.InitialProgress, 64),
        };
        Place(window);
        window.Show();

        return (window, () => ((IProgressController)window).CloseAsync());
    }

    private static (Window, Action) OpenToast(ToastOptions options)
    {
        // A long duration keeps the countdown visible but well away from closing the toast.
        var preview = new ToastOptions
        {
            Message = options.Message,
            Title = options.Title,
            Type = options.Type,
            ActionText = options.ActionText,
            OnAction = options.OnAction is null ? null : () => { },
            Duration = options.Duration > TimeSpan.Zero ? TimeSpan.FromMinutes(5) : TimeSpan.Zero,
            ShowCountdown = options.ShowCountdown,
            IsClickToClose = false,
        };

        var host = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight,
            Content = new Border { Padding = new Thickness(8, 12, 8, 4), Child = new ToastControl(preview) },
        };
        Place(host);
        host.Show();

        return (host, host.Close);
    }

    private static void Place(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = OffScreen;
        window.Top = OffScreen;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
    }

    private static BitmapSource? Capture(Window window)
    {
        if (window.Content is not FrameworkElement root || root.ActualWidth < 1 || root.ActualHeight < 1)
        {
            return null;
        }

        var dpi = VisualTreeHelper.GetDpi(window);
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(window.ActualWidth * dpi.DpiScaleX),
            (int)Math.Ceiling(window.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX,
            dpi.PixelsPerInchY,
            PixelFormats.Pbgra32);
        bitmap.Render(window);
        bitmap.Freeze();
        return bitmap;
    }
}
