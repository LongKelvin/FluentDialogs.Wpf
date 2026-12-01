using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Samples;

/// <summary>Text, password, validated and multi-line input.</summary>
public partial class InputSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="input-text">
    [RelayCommand]
    private async Task ShowTextInputAsync()
    {
        var result = await _dialogs.InputAsync(
            message: "Name the new folder.",
            placeholder: "Folder name",
            defaultValue: "New folder",
            title: "Create folder");

        Log(result.Result == MessageBoxResult.OK
            ? $"Created \"{result.InputText}\""
            : "Cancelled");
    }
    // </sample>

    // <sample id="input-password">
    [RelayCommand]
    private async Task ShowPasswordInputAsync()
    {
        var result = await _dialogs.InputAsync(
            message: "Enter the password for the Wi-Fi network \"Contoso-Guest\".",
            placeholder: "Password",
            title: "Connect to network",
            isPassword: true);

        Log(result.Result == MessageBoxResult.OK
            ? $"Got a password ({result.InputText?.Length ?? 0} characters)"
            : "Cancelled");
    }
    // </sample>

    // <sample id="input-validation">
    [RelayCommand]
    private async Task ShowValidatedInputAsync()
    {
        // The dialog stays open, and shows the message under the field,
        // until the validator returns null. Cancel always works.
        var result = await MessageBoxBuilder.Create(_dialogs)
            .WithTitle("Invite a teammate")
            .WithMessage("We'll email them a link to join this workspace.")
            .WithInput("name@example.com")
            .WithInputValidation(
                text => text.Contains('@') && text.Contains('.')
                    ? null
                    : "Enter a full email address, like name@example.com.",
                isRequired: true)
            .WithCustomButtons(
                new MessageBoxButtonDefinition { Text = "Send invite", Result = MessageBoxResult.OK, Style = ButtonStyle.Primary, IsDefault = true },
                new MessageBoxButtonDefinition { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true })
            .ShowAsync();

        Log(result.Result == MessageBoxResult.OK ? $"Invite sent to {result.InputText}" : "Invite cancelled");
    }
    // </sample>

    // <sample id="input-multiline">
    [RelayCommand]
    private async Task ShowMultilineInputAsync()
    {
        var result = await _dialogs.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "Send feedback",
            Message = "Tell us what worked and what didn't.",
            InputPlaceholder = "Your feedback (280 characters max)",
            InputIsMultiline = true,
            InputMaxLength = 280,
            InputIsRequired = true,
            CustomButtons =
            [
                new() { Text = "Send", Result = MessageBoxResult.OK, Style = ButtonStyle.Primary, IsDefault = true },
                new() { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true }
            ]
        });

        Log(result.Result == MessageBoxResult.OK
            ? $"Sent {result.InputText?.Length} characters of feedback"
            : "Feedback cancelled");
    }
    // </sample>
}
