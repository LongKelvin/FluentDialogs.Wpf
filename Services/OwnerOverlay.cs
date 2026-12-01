using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FluentDialogs.Services;

/// <summary>
/// Dims an owner window (Fluent "smoke" layer) and optionally disables it while a dialog is open.
/// Dispose to restore the owner.
/// </summary>
internal sealed class OwnerOverlay : IDisposable
{
    private readonly Window _owner;
    private readonly SmokeAdorner? _adorner;
    private readonly AdornerLayer? _layer;
    private readonly bool _disabledOwner;
    private bool _disposed;

    private OwnerOverlay(Window owner, bool dim, bool block)
    {
        _owner = owner;

        if (dim && owner.Content is UIElement content)
        {
            _layer = AdornerLayer.GetAdornerLayer(content);
            if (_layer != null)
            {
                _adorner = new SmokeAdorner(content);
                _layer.Add(_adorner);
                _adorner.FadeIn();
            }
        }

        if (block && owner.IsEnabled)
        {
            owner.IsEnabled = false;
            _disabledOwner = true;
        }
    }

    /// <summary>
    /// Applies the overlay to <paramref name="owner"/>. Returns null when there is nothing to do.
    /// </summary>
    public static OwnerOverlay? Attach(Window? owner, bool dim, bool block)
    {
        if (owner is null || (!dim && !block) || !owner.IsVisible || owner.WindowState == WindowState.Minimized)
        {
            return null;
        }

        return new OwnerOverlay(owner, dim, block);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_adorner != null && _layer != null)
        {
            _layer.Remove(_adorner);
        }

        if (_disabledOwner)
        {
            _owner.IsEnabled = true;
        }
    }

    private sealed class SmokeAdorner : Adorner
    {
        public SmokeAdorner(UIElement adornedElement) : base(adornedElement)
        {
            IsHitTestVisible = true;
            Opacity = 0;
        }

        public void FadeIn()
        {
            if (!SystemParameters.ClientAreaAnimation)
            {
                Opacity = 1;
                return;
            }

            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(167)));
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var brush = TryFindResource(ThemeTokenKeys.Brushes.SurfaceOverlay) as Brush
                        ?? new SolidColorBrush(Color.FromArgb(0x4D, 0, 0, 0));
            drawingContext.DrawRectangle(brush, null, new Rect(AdornedElement.RenderSize));
        }
    }
}
