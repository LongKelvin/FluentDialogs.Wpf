using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FluentDialogs.Demo.ViewModels;

namespace FluentDialogs.Demo;

/// <summary>
/// The gallery shell. Navigation state lives in <see cref="ShellViewModel"/>; this code-behind
/// only handles keyboard shortcuts for the search box.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Ctrl+E or Ctrl+F jumps to search, like WinUI Gallery.
        InputBindings.Add(new KeyBinding(new FocusSearchCommand(this), Key.E, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new FocusSearchCommand(this), Key.F, ModifierKeys.Control));
    }

    private ShellViewModel? Shell => DataContext as ShellViewModel;

    private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Shell is not { IsSearching: true } shell)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter when shell.SearchResults.Count > 0:
                shell.OpenExample(shell.SearchResults[0]);
                e.Handled = true;
                break;

            case Key.Down when shell.SearchResults.Count > 0:
                SearchResultsList.SelectedIndex = -1;
                SearchResultsList.Focus();
                (SearchResultsList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus();
                e.Handled = true;
                break;

            case Key.Escape:
                shell.SearchText = string.Empty;
                e.Handled = true;
                break;
        }
    }

    private void SearchResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Mouse selection opens immediately; keyboard users press Enter.
        if (Mouse.LeftButton == MouseButtonState.Pressed && SearchResultsList.SelectedItem is ExampleViewModel example)
        {
            Shell?.OpenExample(example);
        }
    }

    private void SearchResults_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SearchResultsList.SelectedItem is ExampleViewModel example)
        {
            Shell?.OpenExample(example);
            e.Handled = true;
        }
    }

    private sealed class FocusSearchCommand(MainWindow window) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            window.SearchBox.Focus();
            window.SearchBox.SelectAll();
        }
    }
}
