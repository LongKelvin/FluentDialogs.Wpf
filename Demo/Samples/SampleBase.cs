using CommunityToolkit.Mvvm.ComponentModel;
using FluentDialogs.Abstractions;

namespace FluentDialogs.Demo.Samples;

/// <summary>
/// Services a sample view model needs. The gallery passes the real services when you press
/// "Show", and capturing fakes when it renders the preview, so both run the same code.
/// </summary>
/// <param name="Dialogs">The dialog service.</param>
/// <param name="Toasts">The toast service.</param>
/// <param name="Log">Receives the text shown in the example's Output line.</param>
public sealed record SampleServices(IMessageBoxService Dialogs, IToastService Toasts, Action<string> Log);

/// <summary>
/// Base class for the gallery's sample view models. In your app this is simply your
/// view model with <see cref="IMessageBoxService"/> and <see cref="IToastService"/> injected.
/// </summary>
public abstract class SampleBase : ObservableObject
{
    protected readonly IMessageBoxService _dialogs;
    protected readonly IToastService _toasts;
    private readonly Action<string> _log;

    protected SampleBase(SampleServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _dialogs = services.Dialogs;
        _toasts = services.Toasts;
        _log = services.Log;
    }

    /// <summary>Writes to the example's Output line in the gallery.</summary>
    protected void Log(string text) => _log(text);
}
