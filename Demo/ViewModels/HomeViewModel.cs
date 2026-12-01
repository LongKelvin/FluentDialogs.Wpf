using CommunityToolkit.Mvvm.Input;
using FluentDialogs.Demo.Gallery;

namespace FluentDialogs.Demo.ViewModels;

/// <summary>The Home page: setup code and a card for each category.</summary>
public sealed partial class HomeViewModel(IReadOnlyList<CategoryViewModel> categories, Action<CategoryViewModel> navigate)
{
    public IReadOnlyList<CategoryViewModel> Categories { get; } = categories;

    public int ExampleCount => Categories.Sum(c => c.Examples.Count);

    /// <summary>The registration code from App.xaml.cs, extracted like the samples.</summary>
    public string SetupCode { get; } = SnippetProvider.Get("setup").Code;

    [RelayCommand]
    private void OpenCategory(CategoryViewModel? category)
    {
        if (category is not null)
        {
            navigate(category);
        }
    }
}
