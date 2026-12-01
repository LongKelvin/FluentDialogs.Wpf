using FluentDialogs.Abstractions;
using FluentDialogs.Models;
using FluentDialogs.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FluentDialogs;

/// <summary>
/// Extension methods for registering FluentDialogs services with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds FluentDialogs services with the v2 theming system.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action for <see cref="FluentDialogOptions"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <remarks>
    /// Registers <see cref="IMessageBoxService"/>, <see cref="IToastService"/>,
    /// <see cref="IFluentDialogThemeService"/> and the legacy <see cref="IMessageBoxThemeService"/>
    /// as singletons. Calling this more than once keeps the first registration.
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddFluentDialogs(options =>
    /// {
    ///     options.DefaultPreset = MessageBoxTheme.System;   // follow Windows light/dark
    ///     options.UseSystemAccentColor = true;            // follow the Windows accent
    ///     options.Strings.Cancel = "Abbrechen";           // localize
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddFluentDialogs(this IServiceCollection services, Action<FluentDialogOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // A second call keeps the first registration, including its options and strings.
        if (services.Any(d => d.ServiceType == typeof(FluentDialogOptions)))
        {
            return services;
        }

        var options = new FluentDialogOptions();
        configure?.Invoke(options);

        // Toasts and code paths without DI read the process-wide strings.
        DialogStrings.Default = options.Strings;

        services.TryAddSingleton(options);
        services.TryAddSingleton<IFluentDialogThemeService, FluentDialogThemeService>();

        // v1 legacy adapter — lets code using IMessageBoxThemeService keep working.
#pragma warning disable CS0618 // Obsolete
        services.TryAddSingleton<IMessageBoxThemeService>(sp =>
            new LegacyThemeServiceAdapter(sp.GetRequiredService<IFluentDialogThemeService>()));
#pragma warning restore CS0618

        services.TryAddSingleton<IMessageBoxService>(sp => new MessageBoxService(
            sp.GetRequiredService<IMessageBoxThemeService>(),
            sp.GetRequiredService<IFluentDialogThemeService>(),
            sp.GetRequiredService<FluentDialogOptions>()));

        services.TryAddSingleton<IToastService>(sp =>
            new ToastService(sp.GetRequiredService<IFluentDialogThemeService>()));

        return services;
    }

    /// <summary>
    /// Adds FluentDialogs services without theme management.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <remarks>
    /// Dialogs still render with the default Light theme (loaded on first use if App.xaml does
    /// not merge it). Use this when you manage the theme dictionaries yourself.
    /// </remarks>
    public static IServiceCollection AddFluentDialogsWithoutTheme(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IMessageBoxService>(_ => new MessageBoxService());
        services.TryAddSingleton<IToastService>(_ => new ToastService());

        return services;
    }
}
