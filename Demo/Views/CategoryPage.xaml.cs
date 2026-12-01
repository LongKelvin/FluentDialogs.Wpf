using System.Windows;
using System.Windows.Controls;

namespace FluentDialogs.Demo.Views;

/// <summary>A category page: the list of example cards.</summary>
public partial class CategoryPage : UserControl
{
    public CategoryPage()
    {
        InitializeComponent();

        // The page is reused across categories; start each one at the top.
        DataContextChanged += (_, _) => PageScroller.ScrollToTop();
    }
}
