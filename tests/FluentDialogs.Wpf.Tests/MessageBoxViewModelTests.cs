using System.Windows;
using System.Windows.Media;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.ViewModels;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Wpf.Tests;

public class MessageBoxViewModelTests
{
    private static MessageBoxViewModel Create(MessageBoxOptions options, DialogStrings? strings = null)
    {
        var vm = new MessageBoxViewModel();
        vm.Initialize(options, strings ?? new DialogStrings());
        return vm;
    }

    private static MessageBoxResult? Click(MessageBoxViewModel vm, string text)
    {
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;
        vm.ButtonClickCommand.Execute(vm.Buttons.Single(b => b.Text == text));
        return closed;
    }

    [Theory]
    [InlineData(MessageBoxButtons.OK, new[] { "OK" })]
    [InlineData(MessageBoxButtons.OKCancel, new[] { "OK", "Cancel" })]
    [InlineData(MessageBoxButtons.YesNo, new[] { "Yes", "No" })]
    [InlineData(MessageBoxButtons.YesNoCancel, new[] { "Yes", "No", "Cancel" })]
    [InlineData(MessageBoxButtons.RetryCancel, new[] { "Retry", "Cancel" })]
    [InlineData(MessageBoxButtons.AbortRetryIgnore, new[] { "Abort", "Retry", "Ignore" })]
    public void Standard_buttons_are_generated_in_order(MessageBoxButtons buttons, string[] expected)
    {
        var vm = Create(new MessageBoxOptions { Buttons = buttons });

        Assert.Equal(expected, vm.Buttons.Select(b => b.Text));
        Assert.Single(vm.Buttons, b => b.IsDefault);
    }

    [Fact]
    public void Standard_buttons_use_localized_strings()
    {
        var strings = new DialogStrings { Yes = "Ja", No = "Nein" };
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.YesNo }, strings);

        Assert.Equal(new[] { "Ja", "Nein" }, vm.Buttons.Select(b => b.Text));
    }

    [Theory]
    [InlineData(MessageBoxButtons.OK, MessageBoxResult.OK)]
    [InlineData(MessageBoxButtons.OKCancel, MessageBoxResult.Cancel)]
    [InlineData(MessageBoxButtons.YesNo, MessageBoxResult.No)]
    [InlineData(MessageBoxButtons.YesNoCancel, MessageBoxResult.Cancel)]
    public void Dismiss_uses_cancel_button_like_win32(MessageBoxButtons buttons, MessageBoxResult expected)
    {
        var vm = Create(new MessageBoxOptions { Buttons = buttons });

        Assert.Equal(expected, vm.GetDismissResult());
    }

    [Fact]
    public void Dismiss_without_cancel_button_returns_cancel()
    {
        var vm = Create(new MessageBoxOptions
        {
            CustomButtons =
            [
                new MessageBoxButtonDefinition { Text = "A", Result = MessageBoxResult.Yes },
                new MessageBoxButtonDefinition { Text = "B", Result = MessageBoxResult.No },
            ]
        });

        Assert.Equal(MessageBoxResult.Cancel, vm.GetDismissResult());
    }

    [Fact]
    public void RequestCancel_raises_close_with_dismiss_result_and_the_cancel_button()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.YesNo });
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.RequestCancel();

        Assert.Equal(MessageBoxResult.No, closed);
        Assert.Equal("No", vm.ClickedButton?.Text);
        Assert.Equal(CloseReason.Escape, vm.CloseReason);
    }

    [Fact]
    public void Clicking_a_button_records_it()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.YesNo });

        var result = Click(vm, "Yes");

        Assert.Equal(MessageBoxResult.Yes, result);
        Assert.Equal("Yes", vm.ClickedButton?.Text);
    }

    [Fact]
    public void Required_input_blocks_accept_and_shows_message()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = "Name",
            InputIsRequired = true,
        }, new DialogStrings { RequiredField = "Required." });

        var result = Click(vm, "OK");

        Assert.Null(result);
        Assert.Equal("Required.", vm.InputError);
        Assert.True(vm.HasInputError);
        Assert.Equal("Error", vm.InputErrorTag);
    }

    [Fact]
    public void Validation_error_clears_while_typing_after_first_attempt()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = "Email",
            InputValidator = t => t.Contains('@') ? null : "Enter an email address.",
        });

        Assert.Null(Click(vm, "OK"));
        Assert.Equal("Enter an email address.", vm.InputError);

        vm.InputText = "me@example.com";

        Assert.Null(vm.InputError);
        Assert.Equal(MessageBoxResult.OK, Click(vm, "OK"));
    }

    [Fact]
    public void Validation_does_not_run_before_first_accept()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = "Email",
            InputValidator = _ => "always invalid",
        });

        vm.InputText = "typing";

        Assert.Null(vm.InputError);
    }

    [Fact]
    public void Cancel_ignores_invalid_input()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = "Name",
            InputIsRequired = true,
        });

        Assert.Equal(MessageBoxResult.Cancel, Click(vm, "Cancel"));
    }

    [Fact]
    public void Validator_exception_message_is_shown()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OK,
            InputPlaceholder = "Port",
            InputValidator = t => int.Parse(t) > 0 ? null : "Must be positive",
            InputDefaultValue = "abc",
        });

        Assert.False(vm.Validate());
        Assert.False(string.IsNullOrEmpty(vm.InputError));
    }

    [Fact]
    public void License_gate_disables_accept_until_scrolled()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            DetailedText = "Terms…",
            RequireScrollToBottom = true,
        });

        var ok = vm.Buttons.Single(b => b.Text == "OK");
        var cancel = vm.Buttons.Single(b => b.Text == "Cancel");

        Assert.False(ok.IsEnabled);
        Assert.True(cancel.IsEnabled);
        Assert.True(vm.ShowScrollHint);
        Assert.Null(Click(vm, "OK"));

        vm.HasScrolledToBottom = true;

        Assert.True(ok.IsEnabled);
        Assert.False(vm.ShowScrollHint);
        Assert.Equal(MessageBoxResult.OK, Click(vm, "OK"));
    }

    [Fact]
    public void License_gate_is_ignored_without_detailed_text()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            RequireScrollToBottom = true,
        });

        Assert.True(vm.CanAccept);
        Assert.All(vm.Buttons, b => Assert.True(b.IsEnabled));
    }

    [Fact]
    public void Icon_none_hides_icon_unless_custom_geometry_is_set()
    {
        var none = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OK });
        var custom = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OK, IconContent = Geometry.Parse("M0,0 L1,1") });

        Assert.False(none.HasIcon);
        Assert.True(custom.HasIcon);
    }

    [Fact]
    public void Timeout_text_uses_localized_format()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OK, TimeoutSeconds = 7 },
            new DialogStrings { ClosesIn = "Schließt in {0} s" });

        Assert.Equal("Schließt in 7 s", vm.TimeoutDisplayText);
        Assert.True(vm.HasTimeout);
        vm.StopTimeoutTimer();
    }

    [Fact]
    public void Stack_trace_toggle_uses_strings()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OK,
            Exception = new InvalidOperationException("boom"),
        }, new DialogStrings { ShowDetails = "More", HideDetails = "Less" });

        Assert.Equal("More", vm.StackTraceToggleText);
        vm.ToggleStackTraceCommand.Execute(null);
        Assert.Equal("Less", vm.StackTraceToggleText);
        Assert.Equal(nameof(InvalidOperationException), vm.ExceptionTypeName);
    }

    [Fact]
    public void Multiline_is_disabled_for_password_input()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OK,
            InputPlaceholder = "Password",
            InputIsPassword = true,
            InputIsMultiline = true,
        });

        Assert.False(vm.InputIsMultiline);
    }
}
