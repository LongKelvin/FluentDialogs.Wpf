using System.Diagnostics;
using FluentDialogs.Abstractions;
using FluentDialogs.Demo.Gallery;

namespace FluentDialogs.Demo.ViewModels;

/// <summary>A category page: a list of example cards.</summary>
public sealed class CategoryViewModel
{
    public CategoryViewModel(GalleryCategory category, IMessageBoxService dialogs, IToastService toasts)
    {
        Category = category;
        Examples = category.Examples.Select(e => new ExampleViewModel(category, e, dialogs, toasts)).ToList();
    }

    public GalleryCategory Category { get; }

    public string Title => Category.Title;

    public string Description => Category.Description;

    public string Glyph => Category.Glyph;

    public string CountText => Examples.Count == 1 ? "1 example" : $"{Examples.Count} examples";

    public IReadOnlyList<ExampleViewModel> Examples { get; }

    /// <summary>
    /// Renders previews for every example on the page in one batch.
    /// Cancelled when the user navigates away or the theme changes again.
    /// </summary>
    public async Task RenderPreviewsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var captures = new List<object?>(Examples.Count);
            foreach (var example in Examples)
            {
                cancellationToken.ThrowIfCancellationRequested();
                captures.Add(await example.CaptureAsync());
            }

            var bitmaps = await PreviewRenderer.RenderAsync(captures, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            for (var i = 0; i < Examples.Count; i++)
            {
                Examples[i].SetPreview(bitmaps[i]);
            }
        }
        catch (OperationCanceledException)
        {
            // A newer render replaced this one.
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Gallery] Preview rendering failed: {ex}");
            foreach (var example in Examples.Where(e => e.IsPreviewLoading))
            {
                example.SetPreview(null);
            }
        }
    }
}
