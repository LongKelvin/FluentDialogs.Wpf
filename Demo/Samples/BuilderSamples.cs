using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;

namespace FluentDialogs.Demo.Samples;

/// <summary>The fluent builder API.</summary>
public partial class BuilderSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="builder-shortcut">
    [RelayCommand]
    private async Task ShowBuilderShortcutAsync()
    {
        // Info, Confirm, Warning, Error, Input and Dropdown start a builder.
        var result = await _dialogs
            .Info("Your profile photo was updated.", "Profile updated")
            .ShowAsync();

        Log($"Result: {result.Result}");
    }
    // </sample>

    // <sample id="builder-callbacks">
    [RelayCommand]
    private async Task ShowBuilderCallbacksAsync()
    {
        await MessageBoxBuilder.Create(_dialogs)
            .WithTitle("Save changes?")
            .WithMessage("Do you want to save your changes to Plan.docx before closing?")
            .WithIcon(MessageBoxIcon.Question)
            .WithButtons(MessageBoxButtons.YesNoCancel)
            .OnYes(() => Log("Saved and closed"))
            .OnNo(() => Log("Closed without saving"))
            .OnCancel(() => Log("Kept the document open"))
            .ShowAsync();
    }
    // </sample>

    // <sample id="builder-full">
    [RelayCommand]
    private async Task ShowBuilderFullAsync()
    {
        var result = await MessageBoxBuilder.Create(_dialogs)
            .WithTitle("Turn on automatic backup?")
            .WithMessage("We'll back up your Documents and Pictures folders every night.")
            .WithIcon(MessageBoxIcon.Question)
            .WithCustomButtons(
                new MessageBoxButtonDefinition { Text = "Turn on", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true },
                new MessageBoxButtonDefinition { Text = "Not now", Result = MessageBoxResult.No, IsCancel = true })
            .WithCheckbox("Also back up my Desktop", isChecked: true)
            .WithHyperlink("How backup works", "https://github.com/LongKelvin/FluentDialogs.Wpf")
            .WithOwnerDimming(true)
            .OnResult(r => Log($"Result: {r.Result}, include Desktop: {r.IsChecked}"))
            .ShowAsync();

        if (result.Result == MessageBoxResult.Yes)
        {
            _toasts.ShowSuccess("Automatic backup is on.");
        }
    }
    // </sample>

    // <sample id="builder-alias">
    [RelayCommand]
    private async Task ShowFluentAliasAsync()
    {
        // FluentMessageBoxOptions avoids the clash with System.Windows.MessageBoxOptions
        // without a using alias.
        var options = new FluentMessageBoxOptions
        {
            Title = "Naming tip",
            Message = "FluentMessageBoxOptions is the same type as MessageBoxOptions, with a name that doesn't clash.",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK
        };

        var result = await _dialogs.ShowExtendedAsync(options);
        Log($"Result: {result.Result}");
    }
    // </sample>
}
