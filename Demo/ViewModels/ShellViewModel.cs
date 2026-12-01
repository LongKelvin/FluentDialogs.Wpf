using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentDialogs.Abstractions;
using FluentDialogs.Demo.Gallery;
using FluentDialogs.Enums;

namespace FluentDialogs.Demo.ViewModels;

/// <summary>An entry in the navigation pane.</summary>
public sealed record NavItem(string Title, string Glyph, object Page);

/// <summary>
/// The gallery shell: navigation, search and the theme switcher.
/// </summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly IFluentDialogThemeService _theme;
    private CancellationTokenSource? _renderCts;

    public ShellViewModel(
        IMessageBoxService dialogs,
        IToastService toasts,
        IFluentDialogThemeService theme,
        ThemingViewModel theming)
    {
        _theme = theme;

        Categories = SampleCatalog.Categories.Select(c => new CategoryViewModel(c, dialogs, toasts)).ToList();
        Home = new HomeViewModel(Categories, Navigate);

        NavItems =
        [
            new NavItem("Home", "", Home),
            .. Categories.Select(c => new NavItem(c.Title, c.Glyph, c)),
            new NavItem("Theming", "", theming)
        ];

        AllExamples = Categories.SelectMany(c => c.Examples).ToList();
        _selectedNavItem = NavItems[0];

        // Keep code colors, previews and the theme switcher in sync with the active theme,
        // including live Windows light/dark switches while following the system.
        _theme.PresetChanged += (_, _) =>
        {
            SyncThemeState();
            CodeHighlighter.RefreshAll();
            RenderCurrentPage();
        };
        SyncThemeState();
    }

    public HomeViewModel Home { get; }

    public IReadOnlyList<CategoryViewModel> Categories { get; }

    public IReadOnlyList<NavItem> NavItems { get; }

    public IReadOnlyList<ExampleViewModel> AllExamples { get; }

    public object CurrentPage => SelectedNavItem?.Page ?? Home;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentPage))]
    private NavItem? _selectedNavItem;

    partial void OnSelectedNavItemChanged(NavItem? value)
    {
        if (value is null)
        {
            return;
        }

        RenderCurrentPage();
    }

    /// <summary>Opens a category page.</summary>
    public void Navigate(CategoryViewModel category) =>
        SelectedNavItem = NavItems.First(n => ReferenceEquals(n.Page, category));

    /// <summary>Re-renders previews on the visible category page.</summary>
    public void RenderCurrentPage()
    {
        _renderCts?.Cancel();
        if (CurrentPage is not CategoryViewModel category)
        {
            return;
        }

        _renderCts = new CancellationTokenSource();
        _ = category.RenderPreviewsAsync(_renderCts.Token);
    }

    // ─────────────── Search ───────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSearching))]
    private string _searchText = string.Empty;

    public bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    public ObservableCollection<ExampleViewModel> SearchResults { get; } = [];

    partial void OnSearchTextChanged(string value)
    {
        SearchResults.Clear();
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var terms = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var example in AllExamples.Where(e => terms.All(t =>
                     e.Title.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                     e.Description.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                     e.CategoryTitle.Contains(t, StringComparison.OrdinalIgnoreCase))))
        {
            SearchResults.Add(example);
        }
    }

    /// <summary>Opens the page that holds <paramref name="example"/> and scrolls to it.</summary>
    public void OpenExample(ExampleViewModel example)
    {
        var category = Categories.First(c => c.Examples.Contains(example));
        Navigate(category);
        SearchText = string.Empty;

        // Wait for the page to be laid out before scrolling.
        Application.Current.Dispatcher.BeginInvoke(example.RequestBringIntoView, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    // ─────────────── Theme switcher ───────────────

    [ObservableProperty]
    private string _currentTheme = "Light";

    public bool IsLightSelected
    {
        get => !_theme.IsFollowingSystemTheme && _theme.CurrentCustomPresetName is null && _theme.CurrentPreset == MessageBoxTheme.Light;
        set { if (value) ApplyTheme(MessageBoxTheme.Light); }
    }

    public bool IsDarkSelected
    {
        get => !_theme.IsFollowingSystemTheme && _theme.CurrentCustomPresetName is null && _theme.CurrentPreset == MessageBoxTheme.Dark;
        set { if (value) ApplyTheme(MessageBoxTheme.Dark); }
    }

    public bool IsSystemSelected
    {
        get => _theme.IsFollowingSystemTheme;
        set { if (value) ApplyTheme(MessageBoxTheme.System); }
    }

    private void ApplyTheme(MessageBoxTheme preset)
    {
        // System follows the Windows light/dark setting and updates live.
        _theme.ApplyPreset(preset);
        SyncThemeState();
    }

    private void SyncThemeState()
    {
        CurrentTheme = _theme switch
        {
            { CurrentCustomPresetName: { } name } => $"Custom preset: {System.IO.Path.GetFileNameWithoutExtension(name)}",
            { IsFollowingSystemTheme: true } => $"Following Windows (now {_theme.CurrentPreset.ToString().ToLowerInvariant()})",
            _ => $"{_theme.CurrentPreset} theme"
        };

        OnPropertyChanged(nameof(IsLightSelected));
        OnPropertyChanged(nameof(IsDarkSelected));
        OnPropertyChanged(nameof(IsSystemSelected));
    }
}
