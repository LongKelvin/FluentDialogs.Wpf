using System.Windows;

using FluentDialogs.Demo.ViewModels;

using Microsoft.Extensions.DependencyInjection;

namespace FluentDialogs.Demo;

/// <summary>
/// Main demo window: navigation between the Dialogs page and the Theming page.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Wire up the ThemingPage DataContext via DI
        ThemingContent.DataContext = App.Services.GetRequiredService<ThemingViewModel>();
    }

    private void NavDialogs_Checked(object sender, RoutedEventArgs e)
    {
        // Checked fires during InitializeComponent, before the pages exist.
        if (DialogsContent is null || ThemingContent is null) return;

        DialogsContent.Visibility = Visibility.Visible;
        ThemingContent.Visibility = Visibility.Collapsed;
    }

    private void NavTheming_Checked(object sender, RoutedEventArgs e)
    {
        if (DialogsContent is null || ThemingContent is null) return;

        DialogsContent.Visibility = Visibility.Collapsed;
        ThemingContent.Visibility = Visibility.Visible;
    }
}
