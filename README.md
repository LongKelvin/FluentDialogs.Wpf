# FluentDialogs.Wpf

Windows 11 Fluent dialogs for WPF. A drop-in, async, MVVM-friendly replacement for `System.Windows.MessageBox`, plus input, selection, license, progress and toast notifications. Every color comes from a theme token, so dialogs follow light, dark, the Windows setting, or your brand.

[![NuGet](https://img.shields.io/nuget/v/FluentDialogs.Wpf)](https://www.nuget.org/packages/FluentDialogs.Wpf)
[![CI](https://github.com/LongKelvin/FluentDialogs.Wpf/actions/workflows/ci.yml/badge.svg)](https://github.com/LongKelvin/FluentDialogs.Wpf/actions/workflows/ci.yml)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

<p>
  <img src="https://raw.githubusercontent.com/LongKelvin/FluentDialogs.Wpf/main/docs/screenshots/dialog-confirm.png" width="420" alt="Confirmation dialog with Save, Don't save and Cancel buttons, light theme">
  <img src="https://raw.githubusercontent.com/LongKelvin/FluentDialogs.Wpf/main/docs/screenshots/dialog-error-dark.png" width="420" alt="Error dialog with expandable exception details, dark theme">
</p>

## Why use it

- **Looks native on Windows 11.** Built on the Fluent 2 ContentDialog layout: icon and title header, body, and a footer band with equal-width buttons. Keyboard focus rings, Segoe UI Variable, and motion that respects the Windows "Animation effects" setting.
- **Async and injectable.** `await` every dialog from any thread. Register with one line of DI and mock `IMessageBoxService` in tests.
- **Behaves like `MessageBox`.** Escape and the close button use the Cancel button's result. Ctrl+C copies the dialog text. System sounds match the icon. The owner window is dimmed while a dialog is open.
- **More than OK/Cancel.** Input with validation, password, multi-line, list and dropdown selection, license text that must be read before accepting, auto-close with a visible countdown, exception details, custom buttons and content.
- **Progress and toasts.** A cancellable progress dialog with detail text, and toasts with action buttons ("Undo"), a countdown that pauses on hover, per-corner stacks and multi-monitor placement.
- **Themeable.** Light, Dark, or `System` (follows Windows live). Use the Windows accent or your own color, load custom presets, or override single tokens at runtime.
- **Localizable.** Every built-in string lives in `DialogStrings`.

## Install

```bash
dotnet add package FluentDialogs.Wpf
```

Targets .NET 8 and .NET 10 (`net8.0-windows`, `net10.0-windows`).

## Set up

```csharp
// App.xaml.cs
services.AddFluentDialogs(options =>
{
    options.DefaultPreset = MessageBoxTheme.System; // Light, Dark or System
    options.UseSystemAccentColor = true;            // or options.AccentColor = Colors.Purple
});
```

That's all. The theme loads itself on first use. Merging it in `App.xaml` is optional, and lets your own windows use the `FDBrush*` resources:

```xml
<ResourceDictionary Source="pack://application:,,,/FluentDialogs.Wpf;component/Themes/FluentDialogs.Theme.xaml"/>
```

## Use

```csharp
public class DocumentViewModel(IMessageBoxService dialogs, IToastService toasts)
{
    public async Task CloseAsync()
    {
        var result = await dialogs.ShowAsync(new MessageBoxOptions
        {
            Title = "Save changes to Report.docx?",
            Message = "Your changes will be lost if you close without saving.",
            Icon = MessageBoxIcon.Warning,
            CustomButtons =
            [
                new() { Text = "Save", Result = MessageBoxResult.Yes, Style = ButtonStyle.Primary, IsDefault = true },
                new() { Text = "Don't save", Result = MessageBoxResult.No },
                new() { Text = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true },
            ]
        });

        if (result == MessageBoxResult.Yes)
        {
            await SaveAsync();
            toasts.ShowSuccess("Report.docx was saved.", "Saved");
        }
    }
}
```

### Shortcuts

```csharp
await dialogs.InfoAsync("Export complete.");
await dialogs.ConfirmAsync("Delete this item?");
await dialogs.ErrorAsync("Couldn't save the file.", exception);
var name  = await dialogs.InputAsync("Name the new folder", "Folder name");
var pick  = await dialogs.SelectAsync("Choose a format", formats);
var terms = await dialogs.LicenseAsync("License agreement", "Read the terms", licenseText);
var auto  = await dialogs.TimeoutAsync("Restarting in 10 seconds", 10, MessageBoxResult.OK);
```

### Input with validation

```csharp
var result = await dialogs.Confirm("We'll email them a link to join.", "Invite a teammate")
    .WithButtons(MessageBoxButtons.OKCancel)
    .WithInput("name@example.com")
    .WithInputValidation(text => text.Contains('@') ? null : "Enter an email address, like name@example.com.",
                         isRequired: true)
    .ShowAsync();
```

The dialog stays open and shows the message under the field until the input is valid. Cancel always works.

### Close a dialog from code

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var result = await dialogs.ShowExtendedAsync(new MessageBoxOptions
{
    Message = "Waiting for approval…",
    Buttons = MessageBoxButtons.OKCancel,
    CancellationToken = cts.Token,
});
// result.WasCancelled is true when the token closed it
```

### Keep a dialog open while you save

`CanCloseAsync` runs before the dialog closes, for every button, Enter, Escape, the X button and Alt+F4. Return `false` to keep it open with the user's input intact. While it runs, the buttons are disabled and a progress line shows; Escape cancels its token.

```csharp
var result = await dialogs.ShowExtendedAsync(new MessageBoxOptions
{
    Title = "Edit customer",
    Content = form,                 // your UserControl
    ContentWidth = 520,             // the width the form gets; the dialog adds its own chrome
    Buttons = MessageBoxButtons.OKCancel,
    CanCloseAsync = async (r, ct) =>
    {
        if (r.Result != MessageBoxResult.OK) return true;   // Cancel, Escape, X
        return await form.SaveAsync(ct);                     // false shows errors and stays open
    },
});
```

A custom button's `Command` is respected too: the button is disabled while `CanExecute` is false, and it never closes the dialog.

### Progress

```csharp
var rows = await dialogs.RunWithProgressAsync(async (progress, ct) =>
{
    for (var i = 0; i <= 100; i += 10)
    {
        ct.ThrowIfCancellationRequested();
        progress.Report(i);
        await Task.Delay(100, ct);
    }
    return 1284;
}, new ProgressOptions { Title = "Exporting report", Message = "Writing rows…", IsIndeterminate = false });
```

If the user presses Cancel, the generic overload throws `OperationCanceledException`, so a cancelled run is never mistaken for a real result.

Need more control? `ShowProgressAsync` returns an `IProgressController` with `Report(value, message)`, `SetDetail`, `SetIndeterminate` and `CloseAsync`. Every member is thread-safe.

### Toasts

```csharp
toasts.ShowError("Budget.xlsx couldn't be uploaded. Check your connection and try again.", "Upload failed");

toasts.Show(new ToastOptions
{
    Type = ToastType.Success,
    Message = "3 conversations moved to Archive.",
    ActionText = "Undo",
    OnAction = UndoArchive,
});
```

<img src="https://raw.githubusercontent.com/LongKelvin/FluentDialogs.Wpf/main/docs/screenshots/toasts-light.png" width="360" alt="Four toast notifications: success, info with an Undo button, warning and error">

## Theming

```csharp
theme.ApplyPreset(MessageBoxTheme.Dark);          // or Light, or System (follows Windows)
theme.SetAccentColor(Color.FromRgb(0x8B, 0x5C, 0xF6));
theme.UseSystemAccentColor();                     // follow the Windows accent, live
theme.SetToken(ThemeTokenKeys.SurfacePrimary, Colors.White);
theme.ApplyCustomPreset(new Uri("pack://application:,,,/MyApp;component/Themes/Brand.xaml"), "Brand");
```

`theme.IsDarkMode` tells you whether dialogs currently render dark (it resolves `System`), and `PresetChanged` fires when that changes. To have dialogs follow your app's own light/dark switch instead of calling `ApplyPreset`, set `o.FollowApplicationTheme = true`; it reads `Application.ThemeMode` (.NET 9+), WPF-UI's `ApplicationBackgroundColor`, or the main window's background.

Hover and pressed states are derived from your accent the way Fluent does it, and text on the accent picks black or white by contrast. Tokens are layered: **Primitives → Semantics (`FDSem*`) → Brushes (`FDBrush*`)**. Override semantics and every control follows. See the [Theming guide](docs/theming.md).

## Localization

```csharp
services.AddFluentDialogs(o =>
{
    o.Strings.Yes = "Ja";
    o.Strings.No = "Nein";
    o.Strings.Cancel = "Abbrechen";
    o.Strings.ClosesIn = "Schließt in {0} s";
});
```

## Services

| Service | What it does |
|---------|--------------|
| `IMessageBoxService` | Modal dialogs and progress |
| `IToastService` | Non-blocking notifications |
| `IFluentDialogThemeService` | Presets, accent color, token overrides |
| `IMessageBoxThemeService` | v1 theme API, kept for compatibility |

## Documentation

- [Getting started](docs/getting-started.md)
- [Dialogs](docs/dialogs.md) · [Fluent builder](docs/builder.md)
- [Progress](docs/progress.md) · [Toasts](docs/toasts.md)
- [Theming](docs/theming.md)
- [API reference](docs/api-reference.md)
- [Changelog](CHANGELOG.md)

## Demo app

`Demo/` is a gallery in the style of WinUI 3 Gallery. Every example has a live preview of the dialog, progress window or toast it opens, a button that runs it, its output, and the C# and XAML that produce it, with a Copy button. The code shown is extracted from the demo's own source, so it's always the code that runs. Search with Ctrl+E, switch Light/Dark/System in the pane, and try presets and accent colors on the Theming page. Run it with `dotnet run --project Demo`.

<img src="https://raw.githubusercontent.com/LongKelvin/FluentDialogs.Wpf/main/docs/screenshots/demo-light.png" width="640" alt="FluentDialogs Gallery: the Message boxes page with a live dialog preview and its C# source">

## Avoiding name clashes with System.Windows

`MessageBoxOptions` exists in both namespaces. Alias it, or use the `Fluent*` names:

```csharp
using MessageBoxOptions = FluentDialogs.Models.MessageBoxOptions;
// or
var options = new FluentMessageBoxOptions { /* ... */ };
```

## License

MIT
