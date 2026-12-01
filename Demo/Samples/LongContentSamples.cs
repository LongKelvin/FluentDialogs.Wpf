using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Samples;

/// <summary>License text, long details and auto-closing dialogs.</summary>
public partial class LongContentSamples(SampleServices services) : SampleBase(services)
{
    private const string LicenseText = """
        SOFTWARE LICENSE TERMS

        1. Installation and use. You may install and use any number of copies of the software on your devices.

        2. Scope of license. The software is licensed, not sold. You may not reverse engineer, decompile or disassemble the software, except as permitted by law.

        3. Data. The software may collect information about you and your use of the software and send it to the publisher, to improve its products and services.

        4. Updates. The software may check for and install updates. By accepting these terms you agree to receive these updates.

        5. Disclaimer of warranty. The software is provided "as is", without warranty of any kind.

        6. Limitation of liability. You can recover from the publisher only direct damages up to the amount you paid for the software.

        By selecting OK, you accept these terms.
        """;

    // <sample id="long-license">
    [RelayCommand]
    private async Task ShowLicenseAsync()
    {
        // OK stays disabled until the reader scrolls to the end of the text.
        var result = await _dialogs.LicenseAsync(
            title: "License terms",
            message: "Read the license terms before installing Contoso Notes.",
            detailedText: LicenseText,
            requireScrollToBottom: true);

        Log(result.Result == MessageBoxResult.OK ? "Terms accepted" : "Installation cancelled");
    }
    // </sample>

    // <sample id="long-details">
    [RelayCommand]
    private async Task ShowDetailedTextAsync()
    {
        var result = await _dialogs.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "What's new in version 2.1",
            Message = "Here's what changed since you last opened the app.",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK,
            DetailedText = """
                • Dialogs follow your Windows light or dark mode.
                • Forms check your input before you submit.
                • Notifications have an Undo button.
                • Progress windows show which file is being processed.
                • Fixed: the app no longer freezes when many notifications appear at once.
                """,
            IsResizable = true,
            Width = 560
        });

        Log($"Result: {result.Result}");
    }
    // </sample>

    // <sample id="long-timeout">
    [RelayCommand]
    private async Task ShowTimeoutAsync()
    {
        // The footer counts down and a thin line drains along its top edge.
        var result = await _dialogs.TimeoutAsync(
            "Restart now to finish installing the update. The app restarts automatically in 10 seconds.",
            timeoutSeconds: 10,
            timeoutResult: MessageBoxResult.OK,
            title: "Update ready");

        Log(result.TimedOut ? "Timed out: restarting" : $"User chose {result.Result}");
    }
    // </sample>
}
