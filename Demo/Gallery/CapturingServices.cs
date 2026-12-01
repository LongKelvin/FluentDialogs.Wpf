using System.Windows;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;

namespace FluentDialogs.Demo.Gallery;

/// <summary>
/// Records what a sample would show, without showing it. The gallery runs each sample against
/// these fakes to build its preview. The first dialog, progress window or toast wins.
/// </summary>
public sealed class PreviewCapture
{
    /// <summary>The captured <see cref="MessageBoxOptions"/>, <see cref="ProgressOptions"/> or <see cref="ToastOptions"/>.</summary>
    public object? Captured { get; private set; }

    internal void Record(object options) => Captured ??= options;
}

/// <summary>
/// An <see cref="IMessageBoxService"/> that records options instead of showing dialogs.
/// Convenience methods build their options the same way the library's MessageBoxService does.
/// </summary>
public sealed class CapturingMessageBoxService(PreviewCapture capture) : IMessageBoxService
{
    private static DialogStrings S => DialogStrings.Default;

    public Task<MessageBoxResult> ShowAsync(MessageBoxOptions options)
    {
        capture.Record(options);
        return Task.FromResult(MessageBoxResult.None);
    }

    public Task<DialogResult> ShowExtendedAsync(MessageBoxOptions options)
    {
        capture.Record(options);
        return Task.FromResult(new DialogResult());
    }

    public Task<MessageBoxResult> InfoAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions { Title = title ?? S.InformationTitle, Message = message, Icon = MessageBoxIcon.Info, Buttons = MessageBoxButtons.OK });

    public Task<MessageBoxResult> ConfirmAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions { Title = title ?? S.ConfirmTitle, Message = message, Icon = MessageBoxIcon.Question, Buttons = MessageBoxButtons.YesNo });

    public Task<MessageBoxResult> ErrorAsync(string message, Exception? exception = null) =>
        ShowAsync(new MessageBoxOptions { Title = S.ErrorTitle, Message = message, Icon = MessageBoxIcon.Error, Buttons = MessageBoxButtons.OK, Exception = exception });

    public Task<MessageBoxResult> WarningAsync(string message, string? title = null) =>
        ShowAsync(new MessageBoxOptions { Title = title ?? S.WarningTitle, Message = message, Icon = MessageBoxIcon.Warning, Buttons = MessageBoxButtons.OK });

    public Task<DialogResult> ConfirmWithCheckboxAsync(string message, string checkboxText, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions { Title = title ?? S.ConfirmTitle, Message = message, Icon = MessageBoxIcon.Question, Buttons = MessageBoxButtons.YesNo, CheckboxText = checkboxText });

    public Task<DialogResult> InputAsync(string message, string placeholder, string? defaultValue = null, string? title = null, bool isPassword = false) =>
        ShowExtendedAsync(new MessageBoxOptions { Title = title ?? S.InputTitle, Message = message, Buttons = MessageBoxButtons.OKCancel, InputPlaceholder = placeholder, InputDefaultValue = defaultValue, InputIsPassword = isPassword });

    public Task<DialogResult> SelectAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? S.SelectTitle, Message = message, Buttons = MessageBoxButtons.OKCancel,
            SelectionItems = items.Cast<object>().ToList(), SelectionDisplayMemberPath = displayMemberPath, SelectionDefaultIndex = defaultIndex
        });

    public Task<DialogResult> DropdownAsync<T>(string message, IEnumerable<T> items, string? displayMemberPath = null, int defaultIndex = 0, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? S.SelectTitle, Message = message, Buttons = MessageBoxButtons.OKCancel,
            DropdownItems = items.Cast<object>().ToList(), DropdownDisplayMemberPath = displayMemberPath, DropdownDefaultIndex = defaultIndex
        });

    public Task<DialogResult> LicenseAsync(string title, string message, string detailedText, bool requireScrollToBottom = true) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title, Message = message, Buttons = MessageBoxButtons.OKCancel, DetailedText = detailedText,
            RequireScrollToBottom = requireScrollToBottom, IsResizable = true, Width = 608, MinHeight = 400, MaxHeight = 760
        });

    public Task<DialogResult> TimeoutAsync(string message, int timeoutSeconds, MessageBoxResult timeoutResult = MessageBoxResult.Cancel, string? title = null) =>
        ShowExtendedAsync(new MessageBoxOptions
        {
            Title = title ?? S.InformationTitle, Message = message, Icon = MessageBoxIcon.Info, Buttons = MessageBoxButtons.OK,
            TimeoutSeconds = timeoutSeconds, TimeoutResult = timeoutResult
        });

    public Task<IProgressController> ShowProgressAsync(ProgressOptions options)
    {
        capture.Record(options);
        return Task.FromResult<IProgressController>(new CancelledProgressController());
    }

    public Task<T?> RunWithProgressAsync<T>(Func<IProgress<double>, CancellationToken, Task<T>> operation, ProgressOptions options)
    {
        capture.Record(options);
        return Task.FromResult<T?>(default);
    }

    public Task RunWithProgressAsync(Func<IProgress<double>, CancellationToken, Task> operation, ProgressOptions options)
    {
        capture.Record(options);
        return Task.CompletedTask;
    }

    /// <summary>A controller that is already cancelled, so sample loops stop immediately.</summary>
    private sealed class CancelledProgressController : IProgressController
    {
        private static readonly CancellationToken Cancelled = new(true);

        public bool IsCancellationRequested => true;
        public CancellationToken CancellationToken => Cancelled;
        public void SetProgress(double value) { }
        public void SetMessage(string message) { }
        public void SetIndeterminate(bool isIndeterminate) { }
        public void SetDetail(string? detail) { }
        public void Report(double value, string? message = null) { }
        public Task CloseAsync() => Task.CompletedTask;
    }
}

/// <summary>
/// An <see cref="IToastService"/> that records the first toast instead of showing it.
/// </summary>
public sealed class CapturingToastService(PreviewCapture capture) : IToastService
{
    public ToastPosition DefaultPosition { get; set; } = ToastPosition.TopRight;
    public int MaxToasts { get; set; } = 5;

    public void Show(ToastOptions options) => capture.Record(options);
    public void ShowInfo(string message, string? title = null, TimeSpan? duration = null) => Show(Create(ToastType.Info, message, title));
    public void ShowSuccess(string message, string? title = null, TimeSpan? duration = null) => Show(Create(ToastType.Success, message, title));
    public void ShowWarning(string message, string? title = null, TimeSpan? duration = null) => Show(Create(ToastType.Warning, message, title));
    public void ShowError(string message, string? title = null, TimeSpan? duration = null) => Show(Create(ToastType.Error, message, title));
    public void CloseAll() { }

    private ToastOptions Create(ToastType type, string message, string? title) =>
        new() { Type = type, Message = message, Title = title, Position = DefaultPosition };
}
