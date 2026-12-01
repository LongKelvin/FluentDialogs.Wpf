using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.ViewModels;

/// <summary>
/// Demos for features added in v2.1.
/// </summary>
public partial class MainViewModel
{
    [RelayCommand]
    private async Task ShowValidatedInputAsync()
    {
        var result = await MessageBoxBuilder.Create(_messageBoxService)
            .WithTitle("Invite a teammate")
            .WithMessage("We'll email them a link to join this workspace.")
            .WithInput("name@example.com")
            .WithInputValidation(
                text => text.Contains('@') && text.Contains('.') ? null : "Enter a full email address, like name@example.com.",
                isRequired: true)
            .WithCustomButtons(
                new MessageBoxButtonDefinition { Text = "Send invite", Result = MessageBoxResult.OK, Style = ButtonStyle.Primary, IsDefault = true },
                new MessageBoxButtonDefinition { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true })
            .ShowAsync();

        LastResult = result.Result == MessageBoxResult.OK
            ? $"Invite sent to {result.InputText}"
            : "Invite cancelled";
    }

    [RelayCommand]
    private async Task ShowMultilineInputAsync()
    {
        var result = await _messageBoxService.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "Send feedback",
            Message = "Tell us what worked and what didn't. 280 characters max.",
            InputPlaceholder = "Your feedback",
            InputIsMultiline = true,
            InputMaxLength = 280,
            InputIsRequired = true,
            CustomButtons =
            [
                new MessageBoxButtonDefinition { Text = "Send", Result = MessageBoxResult.OK, Style = ButtonStyle.Primary, IsDefault = true },
                new MessageBoxButtonDefinition { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true },
            ]
        });

        LastResult = result.Result == MessageBoxResult.OK
            ? $"Feedback ({result.InputText?.Length} chars) sent"
            : "Feedback cancelled";
    }

    [RelayCommand]
    private async Task ShowCancellableAsync()
    {
        // Simulates a dialog that the app closes itself, e.g. when a background check finishes.
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));

        var result = await _messageBoxService.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "Waiting for approval",
            Message = "This dialog closes on its own when the approval arrives (in about 4 seconds).",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OKCancel,
            CancellationToken = cts.Token,
        });

        LastResult = result.WasCancelled
            ? "Closed by the app (CancellationToken)"
            : $"Closed by the user: {result.Result}";
    }

    [RelayCommand]
    private void ShowToastWithUndo()
    {
        _toastService.Show(new ToastOptions
        {
            Type = ToastType.Success,
            Title = "Moved to Archive",
            Message = "3 conversations moved. Hover to pause the timer.",
            ActionText = "Undo",
            OnAction = () => LastResult = "Archive undone",
            Duration = TimeSpan.FromSeconds(6),
            Position = _toastService.DefaultPosition,
        });
    }

    [RelayCommand]
    private void ShowStickyToast()
    {
        _toastService.Show(new ToastOptions
        {
            Type = ToastType.Warning,
            Title = "You're offline",
            Message = "Changes are saved on this device and sync when you reconnect.",
            Duration = TimeSpan.Zero,
            IsClickToClose = false,
            Position = _toastService.DefaultPosition,
        });
    }

    [RelayCommand]
    private void UseWindowsAccent()
    {
        _fluentTheme.UseSystemAccentColor();
        _toastService.ShowInfo("Dialogs now use your Windows accent color.", "System accent");
    }
}
