using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Abstractions;
using FluentDialogs.Demo.Gallery;
using FluentDialogs.Demo.Samples;

namespace FluentDialogs.Demo.ViewModels;

/// <summary>
/// One example card: preview, run button, output, and the C# / XAML source.
/// </summary>
public partial class ExampleViewModel : ObservableObject
{
    private const string OutputPlaceholder = "Run the example to see what it returns.";

    private readonly GalleryCategory _category;
    private readonly IMessageBoxService _dialogs;
    private readonly IToastService _toasts;

    public ExampleViewModel(GalleryCategory category, GalleryExample example, IMessageBoxService dialogs, IToastService toasts)
    {
        _category = category;
        Example = example;
        _dialogs = dialogs;
        _toasts = toasts;

        var snippet = SnippetProvider.Get(example.Id);
        CSharpCode = $"// {snippet.FileName}  ({_category.SampleType.Name} view model)\n{snippet.Code}";
        XamlCode =
            $"<!-- DataContext is a {_category.SampleType.Name} -->\n" +
            $"<Button Content=\"{example.ButtonText}\"\n" +
            $"        Command=\"{{Binding {example.CommandName}}}\" />";
    }

    /// <summary>Raised when search asks the view to scroll this example into view.</summary>
    public event EventHandler? BringIntoViewRequested;

    public GalleryExample Example { get; }

    public string Title => Example.Title;

    public string Description => Example.Description;

    public string ButtonText => Example.ButtonText;

    public string CategoryTitle => _category.Title;

    public string CSharpCode { get; }

    public string XamlCode { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsXamlSelected))]
    private bool _isCSharpSelected = true;

    public bool IsXamlSelected
    {
        get => !IsCSharpSelected;
        set => IsCSharpSelected = !value;
    }

    [ObservableProperty]
    private string _output = OutputPlaceholder;

    [ObservableProperty]
    private bool _hasOutput;

    [ObservableProperty]
    private ImageSource? _preview;

    [ObservableProperty]
    private double _previewWidth;

    [ObservableProperty]
    private double _previewHeight;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPreview))]
    private bool _isPreviewLoading = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPreview))]
    private bool _hasPreview;

    /// <summary>True when the example doesn't open a window (for example, "Close all toasts").</summary>
    public bool HasNoPreview => !IsPreviewLoading && !HasPreview;

    [ObservableProperty]
    private bool _isCopied;

    public string PreviewDescription => $"Preview of the \"{Title}\" example";

    /// <summary>Runs the example for real.</summary>
    [RelayCommand]
    private async Task RunAsync()
    {
        var samples = _category.CreateSamples(new SampleServices(_dialogs, _toasts, text =>
        {
            Output = text;
            HasOutput = true;
        }));

        try
        {
            switch (GetCommand(samples))
            {
                case IAsyncRelayCommand asyncCommand:
                    await asyncCommand.ExecuteAsync(null);
                    break;
                case ICommand command:
                    command.Execute(null);
                    break;
            }
        }
        catch (Exception ex)
        {
            Output = $"{ex.GetType().Name}: {ex.Message}";
            HasOutput = true;
        }
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        try
        {
            Clipboard.SetText(IsCSharpSelected ? CSharpCode : XamlCode);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            // The clipboard can be locked by another process.
            return;
        }

        IsCopied = true;
        await Task.Delay(1500);
        IsCopied = false;
    }

    /// <summary>Asks the view to bring this example into view.</summary>
    public void RequestBringIntoView() => BringIntoViewRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Runs the example against capturing fakes and returns the options of the window it would open.
    /// </summary>
    internal async Task<object?> CaptureAsync()
    {
        var capture = new PreviewCapture();
        var samples = _category.CreateSamples(new SampleServices(
            new CapturingMessageBoxService(capture),
            new CapturingToastService(capture),
            _ => { }));

        Task task;
        try
        {
            task = GetCommand(samples) switch
            {
                IAsyncRelayCommand asyncCommand => asyncCommand.ExecuteAsync(null),
                ICommand command => RunSync(command),
                _ => Task.CompletedTask
            };
        }
        catch
        {
            return capture.Captured;
        }

        // Most samples hit the service synchronously; a few await something first.
        for (var i = 0; i < 20 && capture.Captured is null && !task.IsCompleted; i++)
        {
            await Task.Delay(25);
        }

        // Observe failures of the fake run so they don't surface as unobserved exceptions.
        _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
        return capture.Captured;
    }

    /// <summary>Sets the rendered preview (null when the example opens no window).</summary>
    internal void SetPreview(BitmapSource? bitmap)
    {
        Preview = bitmap;
        if (bitmap is not null)
        {
            PreviewWidth = bitmap.PixelWidth * 96.0 / bitmap.DpiX;
            PreviewHeight = bitmap.PixelHeight * 96.0 / bitmap.DpiY;
        }

        HasPreview = bitmap is not null;
        IsPreviewLoading = false;
    }

    private static Task RunSync(ICommand command)
    {
        command.Execute(null);
        return Task.CompletedTask;
    }

    private object? GetCommand(SampleBase samples) =>
        samples.GetType().GetProperty(Example.CommandName, BindingFlags.Instance | BindingFlags.Public)?.GetValue(samples);
}
