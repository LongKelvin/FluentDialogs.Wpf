using System.Windows;
using System.Windows.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using FluentDialogs.ViewModels;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Wpf.Tests;

public class CloseGuardAndCommandTests
{
    private sealed class TestCommand(bool canExecute) : ICommand
    {
        private bool _canExecute = canExecute;

        public int Executed { get; private set; }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute;

        public void Execute(object? parameter) => Executed++;

        public void Set(bool canExecute)
        {
            _canExecute = canExecute;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool HasSubscribers => CanExecuteChanged != null;
    }

    private static MessageBoxViewModel Create(MessageBoxOptions options)
    {
        var vm = new MessageBoxViewModel();
        vm.Initialize(options, new DialogStrings());
        return vm;
    }

    private static MessageBoxOptions SaveDialog(TestCommand command, Func<DialogResult, CancellationToken, Task<bool>>? guard = null) => new()
    {
        CustomButtons =
        [
            new MessageBoxButtonDefinition { Text = "Save", Result = MessageBoxResult.OK, IsDefault = true, Command = command },
            new MessageBoxButtonDefinition { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true },
        ],
        CanCloseAsync = guard
    };

    // ── F3: Command.CanExecute ──

    [Fact]
    public void Button_is_disabled_while_its_command_cannot_execute()
    {
        var command = new TestCommand(canExecute: false);
        var vm = Create(SaveDialog(command));
        var save = vm.Buttons[0];

        Assert.False(save.IsEnabled);

        command.Set(true);
        Assert.True(save.IsEnabled);

        command.Set(false);
        Assert.False(save.IsEnabled);
    }

    [Fact]
    public void Clicking_a_button_whose_command_cannot_execute_does_not_close()
    {
        var command = new TestCommand(canExecute: false);
        var vm = Create(SaveDialog(command));
        var closed = false;
        vm.CloseRequested += (_, _) => closed = true;

        vm.ButtonClickCommand.Execute(vm.Buttons[0]);

        Assert.False(closed);
        Assert.Equal(0, command.Executed);
    }

    [Fact]
    public void Clicking_a_button_whose_command_can_execute_runs_it_and_closes()
    {
        var command = new TestCommand(canExecute: true);
        var vm = Create(SaveDialog(command));
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.ButtonClickCommand.Execute(vm.Buttons[0]);

        Assert.Equal(1, command.Executed);
        Assert.Equal(MessageBoxResult.OK, closed);
        Assert.Equal(CloseReason.Button, vm.CloseReason);
    }

    [Fact]
    public void Detach_unsubscribes_from_the_command()
    {
        var command = new TestCommand(canExecute: true);
        var vm = Create(SaveDialog(command));
        Assert.True(command.HasSubscribers);

        vm.Detach();

        Assert.False(command.HasSubscribers);
    }

    // ── F4: CanCloseAsync ──

    [Fact]
    public void Guard_returning_false_keeps_the_dialog_open_with_input()
    {
        var gate = new TaskCompletionSource<bool>();
        DialogResult? seen = null;
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            InputPlaceholder = "Name",
            InputDefaultValue = "Bob",
            CanCloseAsync = (r, _) => { seen = r; return gate.Task; }
        });
        var closed = false;
        vm.CloseRequested += (_, _) => closed = true;

        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "OK"));

        Assert.True(vm.IsBusy);
        Assert.All(vm.Buttons, b => Assert.False(b.IsEnabled));
        Assert.Equal(MessageBoxResult.OK, seen?.Result);
        Assert.Equal("Bob", seen?.InputText);
        Assert.Equal(CloseReason.Button, seen?.CloseReason);
        Assert.Equal("OK", seen?.ClickedButton?.Text);

        gate.SetResult(false);

        Assert.False(closed);
        Assert.False(vm.IsBusy);
        Assert.All(vm.Buttons, b => Assert.True(b.IsEnabled));
        Assert.Equal("Bob", vm.InputText);
    }

    [Fact]
    public void Guard_returning_true_closes_with_the_clicked_result()
    {
        var gate = new TaskCompletionSource<bool>();
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.YesNo, CanCloseAsync = (_, _) => gate.Task });
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "Yes"));
        Assert.Null(closed);

        gate.SetResult(true);

        Assert.Equal(MessageBoxResult.Yes, closed);
        Assert.Equal("Yes", vm.ClickedButton?.Text);
    }

    [Fact]
    public void Clicks_while_the_guard_runs_are_ignored()
    {
        var calls = 0;
        var gate = new TaskCompletionSource<bool>();
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OKCancel, CanCloseAsync = (_, _) => { calls++; return gate.Task; } });

        var ok = vm.Buttons.First(b => b.Text == "OK");
        vm.ButtonClickCommand.Execute(ok);
        vm.ButtonClickCommand.Execute(ok);
        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "Cancel"));

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Escape_while_the_guard_runs_cancels_its_token_and_keeps_the_dialog_open()
    {
        CancellationToken token = default;
        var gate = new TaskCompletionSource<bool>();
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            CanCloseAsync = async (_, ct) =>
            {
                token = ct;
                await gate.Task.WaitAsync(ct);
                return true;
            }
        });
        var closed = false;
        vm.CloseRequested += (_, _) => closed = true;

        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "OK"));
        vm.RequestCancel(CloseReason.Escape);

        Assert.True(token.IsCancellationRequested);
        Assert.False(closed);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void Escape_runs_the_guard_and_false_keeps_the_dialog_open()
    {
        DialogResult? seen = null;
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            CanCloseAsync = (r, _) => { seen = r; return Task.FromResult(false); }
        });
        var closed = false;
        vm.CloseRequested += (_, _) => closed = true;

        vm.RequestCancel(CloseReason.Escape);

        Assert.False(closed);
        Assert.Equal(CloseReason.Escape, seen?.CloseReason);
        Assert.Equal(MessageBoxResult.Cancel, seen?.Result);
        Assert.Equal("Cancel", seen?.ClickedButton?.Text);
    }

    [Fact]
    public void Cancellation_and_timeout_skip_the_guard()
    {
        var calls = 0;
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            CanCloseAsync = (_, _) => { calls++; return Task.FromResult(false); }
        });
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.RequestCancel(CloseReason.Cancellation);

        Assert.Equal(0, calls);
        Assert.Equal(MessageBoxResult.Cancel, closed);
        Assert.True(vm.CreateResult().WasCancelled);
        Assert.Null(vm.ClickedButton);
    }

    [Fact]
    public void Guard_exception_closes_and_is_reported()
    {
        var vm = Create(new MessageBoxOptions
        {
            Buttons = MessageBoxButtons.OKCancel,
            CanCloseAsync = (_, _) => Task.FromException<bool>(new InvalidOperationException("boom"))
        });
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "OK"));

        Assert.Equal(MessageBoxResult.Cancel, closed);
        Assert.IsType<InvalidOperationException>(vm.CloseGuardException);
    }

    [Fact]
    public void Without_a_guard_buttons_close_immediately()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OKCancel });
        MessageBoxResult? closed = null;
        vm.CloseRequested += (_, r) => closed = r;

        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.Text == "OK"));

        Assert.Equal(MessageBoxResult.OK, closed);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void Enter_marks_the_default_button_click()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OKCancel });

        vm.NotifyDefaultKeyPressed();
        vm.ButtonClickCommand.Execute(vm.Buttons.First(b => b.IsDefault));

        Assert.Equal(CloseReason.DefaultKey, vm.CloseReason);
    }

    [Fact]
    public void Closing_twice_raises_close_once()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OKCancel });
        var count = 0;
        vm.CloseRequested += (_, _) => count++;

        vm.RequestCancel(CloseReason.CloseButton);
        vm.RequestCancel(CloseReason.Escape);

        Assert.Equal(1, count);
        Assert.Equal(CloseReason.CloseButton, vm.CloseReason);
    }

    // ── F8: ContentWidth ──

    [Theory]
    [InlineData(MessageBoxIcon.None, 520, 520 + 50 + 48)]
    [InlineData(MessageBoxIcon.Info, 520, 520 + 50 + 84)]
    public void ContentWidth_adds_the_dialog_chrome(MessageBoxIcon icon, double contentWidth, double expected)
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OK, Icon = icon, ContentWidth = contentWidth });

        Assert.Equal(expected, vm.DialogWidth);
    }

    [Fact]
    public void ContentWidth_raises_the_max_width()
    {
        var vm = Create(new MessageBoxOptions { Buttons = MessageBoxButtons.OK, ContentWidth = 900 });

        Assert.Equal(vm.DialogWidth, vm.DialogMaxWidth);
    }

    // ── F7 ──

    [Fact]
    public void Unlocalized_strings_are_reported()
    {
        var strings = new DialogStrings { Ok = "Đồng ý", Cancel = "Hủy" };

        var names = strings.GetUnlocalizedNames();

        Assert.DoesNotContain("Ok", names);
        Assert.DoesNotContain("Cancel", names);
        Assert.Contains("RequiredField", names);
    }
}
