using System.Windows;
using CommunityToolkit.Mvvm.Input;

namespace FluentDialogs.Demo.Samples;

/// <summary>A printer, shown by name in the selection list.</summary>
public sealed record Printer(string Name, string Location);

/// <summary>Lists and dropdowns.</summary>
public partial class SelectionSamples(SampleServices services) : SampleBase(services)
{
    // <sample id="select-list">
    [RelayCommand]
    private async Task ShowSelectionListAsync()
    {
        string[] formats = ["PDF document", "Word document", "Excel workbook", "CSV (comma separated)"];

        var result = await _dialogs.SelectAsync(
            "Pick the file type for the exported report.",
            formats,
            defaultIndex: 0,
            title: "Export as");

        Log(result.Result == MessageBoxResult.OK
            ? $"Exporting as {result.SelectedItem} (index {result.SelectedIndex})"
            : "Export cancelled");
    }
    // </sample>

    // <sample id="select-objects">
    [RelayCommand]
    private async Task ShowObjectSelectionAsync()
    {
        Printer[] printers =
        [
            new("HP LaserJet 400", "2nd floor, east"),
            new("Canon imageRUNNER", "Reception"),
            new("Microsoft Print to PDF", "This PC")
        ];

        // DisplayMemberPath picks the property shown for each item;
        // SelectedItem is the original object.
        var result = await _dialogs.SelectAsync(
            "Choose a printer.",
            printers,
            displayMemberPath: nameof(Printer.Name),
            defaultIndex: 2,
            title: "Print");

        Log(result.SelectedItem is Printer printer
            ? $"Printing to {printer.Name} ({printer.Location})"
            : "Print cancelled");
    }
    // </sample>

    // <sample id="select-dropdown">
    [RelayCommand]
    private async Task ShowDropdownAsync()
    {
        string[] languages = ["English", "Français", "Deutsch", "Español", "日本語", "Tiếng Việt"];

        var result = await _dialogs.DropdownAsync(
            "Choose the language for menus and messages.",
            languages,
            defaultIndex: 0,
            title: "Display language");

        Log(result.Result == MessageBoxResult.OK
            ? $"Language set to {result.DropdownSelectedItem}"
            : "Language unchanged");
    }
    // </sample>

    // <sample id="select-dropdown-builder">
    [RelayCommand]
    private async Task ShowDropdownBuilderAsync()
    {
        string[] regions = ["West Europe", "East US", "Southeast Asia", "Australia East"];

        var result = await _dialogs
            .Dropdown("Data is stored in the region you choose.", regions, defaultIndex: 0, title: "Change region")
            .OnOk(() => _toasts.ShowSuccess("Region updated."))
            .ShowAsync();

        Log($"Result: {result.Result}, region: {result.DropdownSelectedItem ?? "(none)"}");
    }
    // </sample>
}
