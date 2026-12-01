using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Enums;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Samples;

/// <summary>Custom content, links, checkboxes, sizing, header color, icons and cancellation.</summary>
public partial class CustomizationSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="custom-checkbox">
    [RelayCommand]
    private async Task ShowCheckboxAsync()
    {
        var result = await _dialogs.ConfirmWithCheckboxAsync(
            "Close all 6 tabs?",
            checkboxText: "Don't ask me again",
            title: "Close tabs");

        Log($"Result: {result.Result}, don't ask again: {result.IsChecked}");
    }
    // </sample>

    // <sample id="custom-content">
    [RelayCommand]
    private async Task ShowCustomContentAsync()
    {
        // Any WPF element can go under the message. Theme styles apply to
        // TextBlock, CheckBox, TextBox, ComboBox and ProgressBar inside it.
        var high = new RadioButton { Content = "High (larger files)", Margin = new Thickness(0, 0, 0, 8) };
        var balanced = new RadioButton { Content = "Balanced", IsChecked = true, Margin = new Thickness(0, 0, 0, 8) };
        var small = new RadioButton { Content = "Small (faster upload)" };

        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Export video",
            Message = "Choose a quality for Holiday-2026.mp4.",
            Buttons = MessageBoxButtons.OKCancel,
            Content = new StackPanel { Children = { high, balanced, small } }
        });

        var quality = high.IsChecked == true ? "High" : small.IsChecked == true ? "Small" : "Balanced";
        Log(result == MessageBoxResult.OK ? $"Exporting at {quality} quality" : "Export cancelled");
    }
    // </sample>

    // <sample id="custom-hyperlink">
    [RelayCommand]
    private async Task ShowHyperlinkAsync()
    {
        // Only http, https and mailto links are opened.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Welcome to FluentDialogs",
            Message = "Async, themeable Windows 11 dialogs for WPF.",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK,
            HyperlinkText = "Read the documentation",
            HyperlinkUrl = "https://github.com/LongKelvin/FluentDialogs.Wpf#readme"
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="custom-header-color">
    [RelayCommand]
    private async Task ShowHeaderColorAsync()
    {
        // The title text switches between black and white for contrast.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Contoso Support",
            Message = "A support agent will reply within one business day.",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OK,
            TitleBarColor = Color.FromRgb(0x0F, 0x76, 0x6E)
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="custom-icon">
    [RelayCommand]
    private async Task ShowCustomIconAsync()
    {
        // IconContent replaces the built-in icon and is drawn in the accent color.
        var cloud = Geometry.Parse(
            "M6.5,20 A4.5,4.5 0 0 1 6,11.03 A7,7 0 0 1 19.5,9.5 A5.25,5.25 0 0 1 19.25,20 Z");

        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Sync paused",
            Message = "Syncing resumes when you're back on Wi-Fi.",
            IconContent = cloud,
            Buttons = MessageBoxButtons.OK
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="custom-size">
    [RelayCommand]
    private async Task ShowCustomSizeAsync()
    {
        // Width and Height include the window's 24px shadow margin on each side.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Storage almost full",
            Message = "You're using 4.7 GB of your 5 GB. Free up space by emptying the Recycle Bin, " +
                      "or get more storage to keep syncing your files.",
            Icon = MessageBoxIcon.Warning,
            Buttons = MessageBoxButtons.OK,
            Width = 640,
            MinHeight = 260
        });

        Log($"Result: {result}");
    }
    // </sample>

    // <sample id="custom-cancellation">
    [RelayCommand]
    private async Task ShowCancellableAsync()
    {
        // The app can close the dialog itself, e.g. when a background check finishes.
        using var approval = new CancellationTokenSource(TimeSpan.FromSeconds(4));

        var result = await _dialogs.ShowExtendedAsync(new MessageBoxOptions
        {
            Title = "Waiting for approval",
            Message = "This closes on its own when your manager approves (about 4 seconds).",
            Icon = MessageBoxIcon.Info,
            Buttons = MessageBoxButtons.OKCancel,
            CancellationToken = approval.Token
        });

        Log(result.WasCancelled ? "Closed by the app (approved)" : $"Closed by you: {result.Result}");
    }
    // </sample>

    // <sample id="custom-no-close">
    [RelayCommand]
    private async Task ShowWithoutCloseButtonAsync()
    {
        // Without the X, the user has to pick one of the buttons.
        var result = await _dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Choose how to continue",
            Message = "Your trial has ended. Activate a license or keep using the free version.",
            ShowCloseButton = false,
            CustomButtons =
            [
                new() { Text = "Activate", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true },
                new() { Text = "Use free version", Result = MessageBoxResult.No, IsCancel = true }
            ]
        });

        Log($"Result: {result}");
    }
    // </sample>
}
