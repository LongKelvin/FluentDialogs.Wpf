using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FluentDialogs.Enums;

namespace FluentDialogs.Controls;

/// <summary>
/// Displays a Fluent status icon (info, warning, error, success, question) or a custom geometry.
/// </summary>
/// <remarks>
/// The visuals live in <c>Themes/Controls/Icons.xaml</c> and use theme tokens, so icons follow
/// the active preset, custom presets and token overrides. Setting <see cref="Icon"/> to
/// <see cref="MessageBoxIcon.None"/> collapses the control.
/// </remarks>
public class IconPresenter : Control
{
    /// <summary>Identifies the <see cref="Icon"/> dependency property.</summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon),
            typeof(MessageBoxIcon),
            typeof(IconPresenter),
            new PropertyMetadata(MessageBoxIcon.None));

    /// <summary>Identifies the <see cref="IconContent"/> dependency property.</summary>
    public static readonly DependencyProperty IconContentProperty =
        DependencyProperty.Register(
            nameof(IconContent),
            typeof(Geometry),
            typeof(IconPresenter),
            new PropertyMetadata(null, OnIconContentChanged));

    private static readonly DependencyPropertyKey HasCustomContentPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasCustomContent),
            typeof(bool),
            typeof(IconPresenter),
            new PropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasCustomContent"/> dependency property.</summary>
    public static readonly DependencyProperty HasCustomContentProperty = HasCustomContentPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="IconDrawing"/> dependency property.</summary>
    [Obsolete("Icons are now drawn by the control template from theme tokens. This property is no longer used.")]
    public static readonly DependencyProperty IconDrawingProperty =
        DependencyProperty.Register(
            nameof(IconDrawing),
            typeof(Drawing),
            typeof(IconPresenter),
            new PropertyMetadata(null));

    static IconPresenter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(IconPresenter),
            new FrameworkPropertyMetadata(typeof(IconPresenter)));
    }

    /// <summary>
    /// Gets or sets the built-in icon to display.
    /// </summary>
    public MessageBoxIcon Icon
    {
        get => (MessageBoxIcon)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Gets or sets a custom geometry that replaces the built-in icon.
    /// It is filled with <see cref="Control.Foreground"/> (accent color by default).
    /// </summary>
    public Geometry? IconContent
    {
        get => (Geometry?)GetValue(IconContentProperty);
        set => SetValue(IconContentProperty, value);
    }

    /// <summary>
    /// Gets a value indicating whether a custom <see cref="IconContent"/> geometry is shown.
    /// </summary>
    public bool HasCustomContent => (bool)GetValue(HasCustomContentProperty);

    /// <summary>
    /// No longer used. Kept for binary compatibility with v2.0.
    /// </summary>
    [Obsolete("Icons are now drawn by the control template from theme tokens. This property is no longer used.")]
    public Drawing? IconDrawing
    {
        get => (Drawing?)GetValue(IconDrawingProperty);
        set => SetValue(IconDrawingProperty, value);
    }

    private static void OnIconContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.SetValue(HasCustomContentPropertyKey, e.NewValue is Geometry);
    }
}
