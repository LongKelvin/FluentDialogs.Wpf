using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Samples;

/// <summary>Everyday message boxes: the one-line convenience methods.</summary>
public partial class MessageBoxSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="message-info">
    [RelayCommand]
    private async Task ShowInfoAsync()
    {
        var result = await _dialogs.InfoAsync(
            "Your changes were saved to Report.docx.",
            "Saved");

        Log($"InfoAsync returned {result}");
    }
    // </sample>

    // <sample id="message-confirm">
    [RelayCommand]
    private async Task ShowConfirmAsync()
    {
        var result = await _dialogs.ConfirmAsync(
            "Move 3 files to the Recycle Bin? You can restore them later.",
            "Delete files");

        Log(result == MessageBoxResult.Yes ? "Files deleted" : "Kept the files");
    }
    // </sample>

    // <sample id="message-warning">
    [RelayCommand]
    private async Task ShowWarningAsync()
    {
        var result = await _dialogs.WarningAsync(
            "Battery is at 8%. Plug in your PC to keep working.",
            "Battery low");

        Log($"WarningAsync returned {result}");
    }
    // </sample>

    // <sample id="message-error">
    [RelayCommand]
    private async Task ShowErrorAsync()
    {
        var result = await _dialogs.ErrorAsync(
            "Couldn't save Report.docx. Check that the file isn't open in another app, then try again.");

        Log($"ErrorAsync returned {result}");
    }
    // </sample>

    // <sample id="message-exception">
    [RelayCommand]
    private async Task ShowErrorWithExceptionAsync()
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "FluentDialogs", "missing", "settings.json");
            _ = await File.ReadAllTextAsync(path);
        }
        catch (Exception ex)
        {
            // The dialog shows the exception type and message, with the full
            // details and a copy button behind "Show details".
            await _dialogs.ErrorAsync("Couldn't load your settings. Default settings will be used.", ex);
            Log($"Showed {ex.GetType().Name}");
        }
    }
    // </sample>

    // <sample id="message-success">
    [RelayCommand]
    private async Task ShowSuccessAsync()
    {
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Backup complete",
            Message = "1,284 files were backed up to OneDrive.",
            Icon = MessageBoxIcon.Success,
            Buttons = MessageBoxButtons.OK
        });

        Log($"ShowAsync returned {result}");
    }
    // </sample>

    // <sample id="message-no-icon">
    [RelayCommand]
    private async Task ShowWithoutIconAsync()
    {
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Sign out?",
            Message = "You'll need to sign in again to sync your notes.",
            Icon = MessageBoxIcon.None,
            Buttons = MessageBoxButtons.OKCancel
        });

        Log($"ShowAsync returned {result}");
    }
    // </sample>
}
