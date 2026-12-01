using System.IO;
using System.Threading;
using System.Windows;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Demo.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FluentDialogs.Demo;

/// <summary>
/// Application entry point. Shows the recommended way to set up FluentDialogs with dependency injection.
/// </summary>
public partial class App : Application
{
    private static Mutex? _mutex;
    private const string MutexName = "{8F6F0AC4-B9A1-4cfe-A545-E45A88F3C111}";

    /// <summary>Gets the application's service provider.</summary>
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Allow one instance only. Check before base.OnStartup.
        try
        {
            _mutex = new Mutex(true, MutexName, out var createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "FluentDialogs Gallery is already running.",
                    "FluentDialogs Gallery",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
                return;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException)
        {
            // If the mutex can't be created, run anyway.
        }

        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        // Optional: load the theme now so the gallery's own UI is themed before the first dialog.
        Services.GetRequiredService<IFluentDialogThemeService>().EnsureThemeLoaded();

        var mainWindow = new MainWindow { DataContext = Services.GetRequiredService<ShellViewModel>() };
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_mutex is not null)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Not owned (another instance was running).
            }

            _mutex.Dispose();
        }

        base.OnExit(e);
    }

    // <sample id="setup">
    private static void ConfigureServices(IServiceCollection services)
    {
        // Registers IMessageBoxService, IToastService and IFluentDialogThemeService.
        services.AddFluentDialogs(options =>
        {
            options.DefaultPreset = MessageBoxTheme.Light;  // Light, Dark or System
            // options.UseSystemAccentColor = true;        // follow the Windows accent
            // options.Strings.Cancel = "Abbrechen";       // localize built-in text
        });

        // Your view models take the services through their constructors:
        //   public MyViewModel(IMessageBoxService dialogs, IToastService toasts) { ... }
        services.AddSingleton<ThemingViewModel>();
        services.AddSingleton<ShellViewModel>();
    }
    // </sample>
}
