using System.Windows;
using FluentDialogs.Abstractions;
using FluentDialogs.Models;

namespace FluentDialogs.Services;

/// <summary>
/// Makes sure the FluentDialogs theme is in the application resources before any window is created.
/// </summary>
/// <remarks>
/// The dialog windows resolve styles with <c>StaticResource</c> during <c>InitializeComponent</c>,
/// so the theme must be loaded first. This covers apps that never merged
/// <c>FluentDialogs.Theme.xaml</c> in App.xaml and services constructed without a theme service.
/// </remarks>
internal static class ThemeBootstrap
{
    private static FluentDialogThemeService? _fallback;

    public static void Ensure(IFluentDialogThemeService? themeService)
    {
        if (themeService != null)
        {
            themeService.EnsureThemeLoaded();
            return;
        }

        if (Application.Current?.TryFindResource(ThemeTokenKeys.Brushes.SurfacePrimary) != null)
        {
            return;
        }

        _fallback ??= new FluentDialogThemeService(new FluentDialogOptions());
        _fallback.EnsureThemeLoaded();
    }

    /// <summary>
    /// Shared theme service used when no theme service was injected.
    /// </summary>
    public static FluentDialogThemeService Fallback =>
        _fallback ??= new FluentDialogThemeService(new FluentDialogOptions());
}
