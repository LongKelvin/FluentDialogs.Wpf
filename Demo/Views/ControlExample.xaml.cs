using System.Windows;
using System.Windows.Controls;
using FluentDialogs.Demo.ViewModels;

namespace FluentDialogs.Demo.Views;

/// <summary>
/// An example card: live preview, run button, output and source code.
/// </summary>
public partial class ControlExample : UserControl
{
    public ControlExample()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ExampleViewModel oldVm)
        {
            oldVm.BringIntoViewRequested -= OnBringIntoViewRequested;
        }

        if (e.NewValue is ExampleViewModel newVm)
        {
            newVm.BringIntoViewRequested += OnBringIntoViewRequested;
        }
    }

    private void OnBringIntoViewRequested(object? sender, EventArgs e)
    {
        // Align the card with the top of the page rather than just making it visible.
        BringIntoView(new Rect(0, 0, ActualWidth, Math.Max(ActualHeight, 600)));
    }
}
