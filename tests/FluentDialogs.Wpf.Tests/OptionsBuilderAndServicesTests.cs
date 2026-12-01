using System.Windows;
using System.Windows.Media;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.Services;
using Microsoft.Extensions.DependencyInjection;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Wpf.Tests;

public class OptionsValidationTests
{
    [Fact]
    public void Buttons_and_custom_buttons_cannot_both_be_set()
    {
        var options = new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OK,
            CustomButtons = [new MessageBoxButtonDefinition { Text = "X" }]
        };

        Assert.Throws<ArgumentException>(options.Validate);
    }

    [Fact]
    public void At_least_one_button_is_required()
    {
        Assert.Throws<ArgumentException>(new MessageBoxOptions().Validate);
    }

    [Fact]
    public void Only_one_default_button_is_allowed()
    {
        var options = new MessageBoxOptions
        {
            CustomButtons =
            [
                new MessageBoxButtonDefinition { Text = "A", IsDefault = true },
                new MessageBoxButtonDefinition { Text = "B", IsDefault = true },
            ]
        };

        Assert.Throws<ArgumentException>(options.Validate);
    }
}

public class MessageBoxBuilderTests
{
    private sealed class NullService : IMessageBoxService
    {
        public Task<MessageBoxResult> ShowAsync(MessageBoxOptions options) => throw new NotSupportedException();
        public Task<DialogResult> ShowExtendedAsync(MessageBoxOptions options) => Task.FromResult(new DialogResult { Result = MessageBoxResult.Yes });
        public Task<MessageBoxResult> InfoAsync(string message, string? title = null) => throw new NotSupportedException();
        public Task<MessageBoxResult> ConfirmAsync(string message, string? title = null) => throw new NotSupportedException();
        public Task<MessageBoxResult> ErrorAsync(string message, Exception? exception = null) => throw new NotSupportedException();
        public Task<MessageBoxResult> WarningAsync(string message, string? title = null) => throw new NotSupportedException();
        public Task<DialogResult> ConfirmWithCheckboxAsync(string message, string checkboxText, string? title = null) => throw new NotSupportedException();
        public Task<DialogResult> InputAsync(string message, string placeholder, string? defaultValue = null, string? title = null, bool isPassword = false) => throw new NotSupportedException();
        public Task<DialogResult> SelectAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null) => throw new NotSupportedException();
        public Task<DialogResult> DropdownAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null) => throw new NotSupportedException();
        public Task<DialogResult> LicenseAsync(string title, string message, string detailedText, bool requireScrollToBottom = true) => throw new NotSupportedException();
        public Task<DialogResult> TimeoutAsync(string message, int timeoutSeconds, MessageBoxResult timeoutResult = MessageBoxResult.Cancel, string? title = null) => throw new NotSupportedException();
        public Task<IProgressController> ShowProgressAsync(ProgressOptions options) => throw new NotSupportedException();
        public Task<T?> RunWithProgressAsync<T>(Func<IProgress<double>, CancellationToken, Task<T>> operation, ProgressOptions options) => throw new NotSupportedException();
        public Task RunWithProgressAsync(Func<IProgress<double>, CancellationToken, Task> operation, ProgressOptions options) => throw new NotSupportedException();
    }

    [Fact]
    public void BuildOptions_defaults_to_ok_without_mutating_builder()
    {
        var builder = MessageBoxBuilder.Create(new NullService()).WithMessage("Hi");

        var first = builder.BuildOptions();
        builder.WithCustomButtons(new MessageBoxButtonDefinition { Text = "Go" });
        var second = builder.BuildOptions();

        Assert.Equal(MessageBoxButtons.OK, first.Buttons);
        Assert.Null(second.Buttons);
        Assert.Single(second.CustomButtons!);
    }

    [Fact]
    public void Builder_carries_v21_options()
    {
        using var cts = new CancellationTokenSource();
        Func<string, string?> validator = _ => null;
        var ex = new InvalidOperationException();

        var options = MessageBoxBuilder.Create(new NullService())
            .WithInput("Name")
            .WithInputValidation(validator, isRequired: true)
            .WithInputOptions(multiline: true, maxLength: 40)
            .WithException(ex)
            .WithHyperlink("Docs", "https://example.com")
            .WithTimeout(5, MessageBoxResult.No)
            .WithDetailedText("terms", requireScrollToBottom: true)
            .WithSelection(new[] { 1, 2, 3 }, defaultIndex: 2)
            .WithSizeLimits(minWidth: 300, maxHeight: 600)
            .WithCloseButton(false)
            .WithCancellation(cts.Token)
            .WithSound(false)
            .WithOwnerDimming(false)
            .BuildOptions();

        Assert.Same(validator, options.InputValidator);
        Assert.True(options.InputIsRequired);
        Assert.True(options.InputIsMultiline);
        Assert.Equal(40, options.InputMaxLength);
        Assert.Same(ex, options.Exception);
        Assert.Equal("https://example.com", options.HyperlinkUrl);
        Assert.Equal(5, options.TimeoutSeconds);
        Assert.Equal(MessageBoxResult.No, options.TimeoutResult);
        Assert.True(options.RequireScrollToBottom);
        Assert.Equal(3, options.SelectionItems!.Count);
        Assert.Equal(2, options.SelectionDefaultIndex);
        Assert.Equal(300, options.MinWidth);
        Assert.Equal(600, options.MaxHeight);
        Assert.False(options.ShowCloseButton);
        Assert.Equal(cts.Token, options.CancellationToken);
        Assert.False(options.PlaySound);
        Assert.False(options.DimOwner);
    }

    [Fact]
    public async Task ShowAsync_invokes_matching_callback()
    {
        var yes = false;
        DialogResult? seen = null;

        await MessageBoxBuilder.Create(new NullService())
            .WithButtons(MessageBoxButtons.YesNo)
            .OnYes(() => yes = true)
            .OnResult(r => seen = r)
            .ShowAsync();

        Assert.True(yes);
        Assert.Equal(MessageBoxResult.Yes, seen?.Result);
    }
}

public class ColorMathTests
{
    [Fact]
    public void Contrast_of_black_and_white_is_21()
    {
        Assert.Equal(21, ColorMath.ContrastRatio(Colors.Black, Colors.White), precision: 1);
    }

    [Theory]
    [InlineData(0xFF, 0xC1, 0x07, false)] // amber → black text
    [InlineData(0x00, 0x5F, 0xB8, true)]  // Fluent blue → white text
    [InlineData(0x60, 0xCD, 0xFF, false)] // dark-theme accent → black text
    public void ReadableOn_picks_higher_contrast(byte r, byte g, byte b, bool expectWhite)
    {
        var text = ColorMath.ReadableOn(Color.FromRgb(r, g, b));

        Assert.Equal(expectWhite ? Colors.White : Colors.Black, text);
    }

    [Fact]
    public void Blend_interpolates_channels()
    {
        var mid = ColorMath.Blend(Colors.White, Colors.Black, 0.5);

        Assert.InRange(mid.R, 127, 128);
        Assert.Equal(255, mid.A);
    }

    [Fact]
    public void EnsureContrast_reaches_target_on_dark_background()
    {
        var bg = Color.FromRgb(0x2B, 0x2B, 0x2B);
        var link = ColorMath.EnsureContrast(Color.FromRgb(0x3A, 0x1F, 0x8F), bg, 4.5);

        Assert.True(ColorMath.ContrastRatio(link, bg) >= 4.5);
    }
}

public class ServiceRegistrationTests
{
    [Fact]
    public void AddFluentDialogs_registers_all_services_once()
    {
        var original = DialogStrings.Default;
        try
        {
            var services = new ServiceCollection();
            services.AddFluentDialogs(o => o.Strings.Ok = "Okay");
            services.AddFluentDialogs(); // second call must not duplicate

            using var provider = services.BuildServiceProvider();

            Assert.IsType<MessageBoxService>(provider.GetRequiredService<IMessageBoxService>());
            Assert.IsType<ToastService>(provider.GetRequiredService<IToastService>());
            Assert.IsType<FluentDialogThemeService>(provider.GetRequiredService<IFluentDialogThemeService>());
            Assert.NotNull(provider.GetRequiredService<IMessageBoxThemeService>());
            Assert.Single(services, d => d.ServiceType == typeof(IMessageBoxService));
            Assert.Equal("Okay", DialogStrings.Default.Ok);
        }
        finally
        {
            DialogStrings.Default = original;
        }
    }

    [Fact]
    public void ToastService_clamps_max_toasts()
    {
        var service = new ToastService { MaxToasts = 0 };

        Assert.Equal(1, service.MaxToasts);
    }

    [Fact]
    public void Theme_service_reports_explicit_preset()
    {
        using var service = new FluentDialogThemeService(new FluentDialogOptions { DefaultPreset = MessageBoxTheme.Dark });

        Assert.Equal(MessageBoxTheme.Dark, service.CurrentPreset);
        Assert.False(service.IsFollowingSystemTheme);
    }

    [Fact]
    public void Theme_service_resolves_system_preset_to_light_or_dark()
    {
        using var service = new FluentDialogThemeService(new FluentDialogOptions { DefaultPreset = MessageBoxTheme.System });

        Assert.NotEqual(MessageBoxTheme.System, service.CurrentPreset);
        Assert.True(service.IsFollowingSystemTheme);
    }
}
