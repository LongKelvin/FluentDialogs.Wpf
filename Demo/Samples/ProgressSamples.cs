using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Models;

namespace FluentDialogs.Demo.Samples;

/// <summary>Progress dialogs: manual control, automatic, indeterminate.</summary>
public partial class ProgressSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="progress-determinate">
    [RelayCommand]
    private async Task ShowDeterminateProgressAsync()
    {
        string[] files = ["Contract.pdf", "Photo_0412.jpg", "Budget.xlsx", "Notes.docx", "Archive.zip"];

        var progress = await _dialogs.ShowProgressAsync(new ProgressOptions
        {
            Title = "Uploading files",
            Message = "Preparing upload…",
            IsIndeterminate = false
        });

        try
        {
            for (var i = 0; i < files.Length; i++)
            {
                // Report and SetDetail are thread-safe and never block.
                progress.Report(i * 100.0 / files.Length, $"Uploading {i + 1} of {files.Length}");
                progress.SetDetail(files[i]);
                await Task.Delay(700, progress.CancellationToken);
            }

            progress.Report(100, "Upload complete");
            Log($"Uploaded {files.Length} files");
        }
        catch (OperationCanceledException)
        {
            Log("Upload cancelled");
        }
        finally
        {
            await progress.CloseAsync();
        }
    }
    // </sample>

    // <sample id="progress-indeterminate">
    [RelayCommand]
    private async Task ShowIndeterminateProgressAsync()
    {
        var progress = await _dialogs.ShowProgressAsync(new ProgressOptions
        {
            Title = "Signing in",
            Message = "Connecting to your account…",
            IsIndeterminate = true
        });

        try
        {
            await Task.Delay(3000, progress.CancellationToken);
            Log("Signed in");
        }
        catch (OperationCanceledException)
        {
            Log("Sign-in cancelled");
        }
        finally
        {
            await progress.CloseAsync();
        }
    }
    // </sample>

    // <sample id="progress-auto">
    [RelayCommand]
    private async Task RunWithProgressAsync()
    {
        // RunWithProgressAsync opens and closes the window for you. It returns
        // default when the user cancels; other exceptions propagate.
        var rows = await _dialogs.RunWithProgressAsync(async (progress, cancellationToken) =>
        {
            var count = 0;
            for (var i = 0; i <= 100; i += 10)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress.Report(i);
                count += 128;
                await Task.Delay(250, cancellationToken);
            }

            return count;
        },
        new ProgressOptions { Title = "Exporting report", Message = "Writing rows to Sales-2026.csv", IsIndeterminate = false });

        Log(rows > 0 ? $"Exported {rows:N0} rows" : "Export cancelled");
    }
    // </sample>

    // <sample id="progress-not-cancellable">
    [RelayCommand]
    private async Task ShowNonCancellableProgressAsync()
    {
        // Without a Cancel button; the owner window stays disabled (BlockOwner) until it closes.
        var progress = await _dialogs.ShowProgressAsync(new ProgressOptions
        {
            Title = "Applying settings",
            Message = "This takes a few seconds.",
            IsIndeterminate = true,
            IsCancellable = false
        });

        await Task.Delay(2000);
        await progress.CloseAsync();
        Log("Settings applied");
    }
    // </sample>
}
