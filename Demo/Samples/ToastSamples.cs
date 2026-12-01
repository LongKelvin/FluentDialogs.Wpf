using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;

namespace FluentDialogs.Demo.Samples;

/// <summary>Toast notifications.</summary>
public partial class ToastSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="toast-success">
    [RelayCommand]
    private void ShowSuccessToast()
    {
        _toasts.ShowSuccess("Report.docx was saved to OneDrive.", "Saved");
        Log("Shown");
    }
    // </sample>

    // <sample id="toast-info">
    [RelayCommand]
    private void ShowInfoToast()
    {
        _toasts.ShowInfo("A new version is available. It installs the next time you restart.");
        Log("Shown");
    }
    // </sample>

    // <sample id="toast-warning">
    [RelayCommand]
    private void ShowWarningToast()
    {
        _toasts.ShowWarning("You've used 95% of your 5 GB.", "Storage almost full");
        Log("Shown");
    }
    // </sample>

    // <sample id="toast-error">
    [RelayCommand]
    private void ShowErrorToast()
    {
        _toasts.ShowError("Budget.xlsx couldn't be uploaded. Check your connection and try again.", "Upload failed");
        Log("Shown");
    }
    // </sample>

    // <sample id="toast-action">
    [RelayCommand]
    private void ShowToastWithAction()
    {
        // The action button closes the toast after running OnAction.
        // Hovering pauses the countdown line.
        _toasts.Show(new ToastOptions
        {
            Type = ToastType.Success,
            Title = "Moved to Archive",
            Message = "3 conversations were moved.",
            ActionText = "Undo",
            OnAction = () => Log("Undo: conversations moved back"),
            OnClose = () => Log("Toast closed"),
            Duration = TimeSpan.FromSeconds(6),
            Position = _toasts.DefaultPosition
        });
        Log("Shown: select Undo within 6 seconds");
    }
    // </sample>

    // <sample id="toast-sticky">
    [RelayCommand]
    private void ShowStickyToast()
    {
        // Duration = Zero keeps the toast until the user dismisses it.
        _toasts.Show(new ToastOptions
        {
            Type = ToastType.Warning,
            Title = "You're offline",
            Message = "Changes are saved on this device and sync when you reconnect.",
            Duration = TimeSpan.Zero,
            IsClickToClose = false,
            Position = _toasts.DefaultPosition
        });
        Log("Shown until dismissed");
    }
    // </sample>

    // <sample id="toast-position">
    [RelayCommand]
    private void ShowBottomCenterToast()
    {
        // Each position has its own stack on the monitor that shows the active window.
        _toasts.Show(new ToastOptions
        {
            Type = ToastType.Info,
            Message = "Copied link to clipboard.",
            Duration = TimeSpan.FromSeconds(3),
            Position = ToastPosition.BottomCenter
        });
        Log("Shown at the bottom center");
    }
    // </sample>

    // <sample id="toast-stack">
    [RelayCommand]
    private void ShowToastStack()
    {
        // Beyond MaxToasts (5 by default), the oldest toast closes first.
        _toasts.ShowInfo("Syncing 24 files…");
        _toasts.ShowSuccess("Photos backed up.");
        _toasts.ShowWarning("Large file skipped: Video.mp4 (6 GB).");
        _toasts.ShowError("Couldn't sync Budget.xlsx.");
        Log("Shown 4 toasts");
    }
    // </sample>

    // <sample id="toast-close-all">
    [RelayCommand]
    private void CloseAllToasts()
    {
        _toasts.CloseAll();
        Log("Closed all toasts");
    }
    // </sample>
}
