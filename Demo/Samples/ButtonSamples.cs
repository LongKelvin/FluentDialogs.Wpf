using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Samples;

/// <summary>Standard button sets and custom buttons.</summary>
public partial class ButtonSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="buttons-ok-cancel">
    [RelayCommand]
    private async Task ShowOkCancelAsync()
    {
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Install update?",
            Message = "The app restarts after the update is installed.",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OKCancel
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="buttons-yes-no-cancel">
    [RelayCommand]
    private async Task ShowYesNoCancelAsync()
    {
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Save changes?",
            Message = "Do you want to save your changes to Budget.xlsx?",
            Icon = MessageBoxIcon.Question,
            Buttons = MessageBoxButtons.YesNoCancel
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="buttons-retry-cancel">
    [RelayCommand]
    private async Task ShowRetryCancelAsync()
    {
        // MessageBoxResult has no Retry value: Retry returns Yes.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Can't reach the server",
            Message = "Check your network connection, then try again.",
            Icon = MessageBoxIcon.Warning,
            Buttons = MessageBoxButtons.RetryCancel
        });

        Log(result == MessageBoxResult.Yes ? "Retrying…" : "Cancelled");
    }
    // </sample>

    // <sample id="buttons-abort-retry-ignore">
    [RelayCommand]
    private async Task ShowAbortRetryIgnoreAsync()
    {
        // Abort returns Cancel, Retry returns Yes, Ignore returns No.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Couldn't copy photo_0412.jpg",
            Message = "The file is in use by another app. 37 files are left to copy.",
            Icon = MessageBoxIcon.Error,
            Buttons = MessageBoxButtons.AbortRetryIgnore
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="buttons-custom">
    [RelayCommand]
    private async Task ShowCustomButtonsAsync()
    {
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Save changes to Report.docx?",
            Message = "Your changes will be lost if you close without saving.",
            Icon = MessageBoxIcon.Warning,
            CustomButtons =
            [
                new() { Text = "Save", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true },
                new() { Text = "Don't save", Result = MessageBoxResult.No },
                new() { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true }
            ]
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="buttons-danger">
    [RelayCommand]
    private async Task ShowDangerButtonAsync()
    {
        // A destructive action gets the Danger style and is NOT the default button,
        // so pressing Enter can't delete by accident.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Delete 12 items?",
            Message = "These items will be permanently deleted. You can't undo this.",
            Icon = MessageBoxIcon.Warning,
            CustomButtons =
            [
                new() { Text = "Delete", Result = MessageBoxResult.Yes, Style = ButtonStyle.Danger },
                new() { Text = "Cancel", Result = MessageBoxResult.Cancel, IsDefault = true, IsCancel = true }
            ]
        });

        Log(result == MessageBoxResult.Yes ? "Deleted 12 items" : "Nothing deleted");
    }
    // </sample>

    // <sample id="buttons-commands">
    [RelayCommand]
    private async Task ShowButtonsWithCommandsAsync()
    {
        // A button's Command runs before the dialog closes.
        var openSettings = new RelayCommand(() => Log("Opened notification settings"));

        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Turn on notifications?",
            Message = "Get notified when someone mentions you or replies to your comment.",
            Icon = MessageBoxIcon.Info,
            CustomButtons =
            [
                new() { Text = "Open settings", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true, Command = openSettings },
                new() { Text = "Not now", Result = MessageBoxResult.Cancel, IsCancel = true }
            ]
        });

        if (result != MessageBoxResult.Yes)
        {
            Log("Notifications stay off");
        }
    }
    // </sample>

    // <sample id="buttons-clicked">
    [RelayCommand]
    private async Task ShowClickedButtonAsync()
    {
        // Two buttons can share a result; ClickedButton tells them apart.
        var exportPdf = new MessageBoxButtonDefinition { Text = "Export PDF", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true };
        var print = new MessageBoxButtonDefinition { Text = "Print", Result = MessageBoxResult.Yes };

        var result = await _dialogs.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "Share report",
            Message = "How would you like to share the Q3 sales report?",
            CustomButtons = [exportPdf, print, new() { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true }]
        });

        Log(result.ClickedButton == print ? "Printing…"
            : result.ClickedButton == exportPdf ? "Exporting PDF…"
            : "Closed without choosing");
    }
    // </sample>
}
