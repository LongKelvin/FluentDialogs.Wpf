# Changelog

All notable changes to FluentDialogs.Wpf. The format follows [Keep a Changelog](https://keepachangelog.com/), and the project uses [Semantic Versioning](https://semver.org/).

## [2.1.1] — 2026-12-02

### Fixed

- **Custom button commands:** a button whose `Command.CanExecute` is false was still enabled, and clicking it closed the dialog without running the command. The button now follows `CanExecute` and `CanExecuteChanged`, and never closes the dialog while the command can't run.
- **`Window.Close()` on a dialog did nothing**, so the task never completed. It now dismisses the dialog like Escape (`CloseReason.External`). `Application.Shutdown()` with a dialog open also completes the task.
- **`ShowAsync` and `ShowExtendedAsync` blocked the caller** on the UI thread until the dialog closed. They now return a pending task at once, so you can show a dialog, start work, then await it.
- **`RunWithProgressAsync<T>` returned `default(T)` on Cancel.** It now throws `OperationCanceledException`.
- `DialogResult.ClickedButton` was null after Escape, the X button or Alt+F4. It is now the cancel button (or the only button).
- A `ComboBox` inside `Content` could look flat. The combo box template now has a fixed chevron column, the Fluent bottom stroke, and supports `IsEditable`.

### Added

- `MessageBoxOptions.CanCloseAsync` and `MessageBoxBuilder.WithCloseGuard`: an async check before the dialog closes. Return `false` to keep it open (for example, to show server validation errors). Buttons are disabled and a progress line shows while it runs.
- `DialogResult.CloseReason` and the `CloseReason` enum: Button, DefaultKey (Enter), Escape, CloseButton, External, Timeout, Cancellation.
- `MessageBoxOptions.ContentWidth` and `MessageBoxBuilder.WithContentWidth`: size the dialog by the width its content needs. `Width` remains the outer window size, which includes a 24 px shadow margin on each side. With a debugger attached, clipped content writes a hint to the output window.
- `IFluentDialogThemeService.IsDarkMode` and `FluentDialogThemeService.IsSystemDarkMode`.
- `FluentDialogOptions.FollowApplicationTheme`: dialogs, progress windows and toasts match the app's light/dark theme (`Application.ThemeMode`, WPF-UI, or the main window background).
- With a debugger attached and a non-English UI culture, the first dialog lists the `DialogStrings` still in English in the output window.

### Demo

- The demo is now a gallery modeled on WinUI 3 Gallery. It has 51 examples in 9 categories. Each example shows a live preview of the dialog, progress window or toast it opens, a button that runs it, its output, and its C# and XAML source with syntax highlighting and Copy. The code shown is extracted at runtime from the demo's own sample files, so it always matches what runs. There's also search (Ctrl+E), a Home page with the setup code, and the Light/Dark/System switcher.

## [2.1.0] — 2026-12-01

### Redesign

- Dialogs follow the Windows 11 Fluent 2 ContentDialog layout: a header with the status icon, a 20px title and a subtle close button; a body indented under the title; and a tinted footer band with equal-width buttons.
- Light and dark presets now use the Windows 11 Fluent 2 color values (accent `#005FB8` / `#60CDFF`, critical, caution and success colors, and the footer surface).
- Status icons are drawn from theme tokens. They follow presets, custom presets and accent overrides. In dark mode they switch to the pastel status colors with dark glyphs.
- New Fluent control styles: text fields with the accent underline on focus, a 20px checkbox, list and combo items with a selection pill, a thin overlay scrollbar (scoped to dialogs), and a progress bar with a sliding indeterminate segment.
- Keyboard focus rings (Fluent double stroke) appear only for keyboard focus.
- The progress window uses the same chrome as dialogs: title, message with percentage, a detail line, and a footer with Cancel.
- Toasts are redesigned as Fluent notification cards. They slide in, can show an action button, and show a thin countdown line that pauses while hovered.
- Motion: dialogs scale and fade in (250ms) and fade out (120ms). All motion is skipped when Windows "Animation effects" is off.
- Segoe UI Variable typography, with Segoe UI as the fallback.

### Added

- `MessageBoxTheme.System` follows the Windows light/dark setting and updates live.
- `FluentDialogOptions.UseSystemAccentColor` and `IFluentDialogThemeService.UseSystemAccentColor()` follow the Windows accent color.
- Accent colors derive hover and pressed states by blending over the surface, as Fluent does. Text on the accent is chosen by WCAG contrast. Link colors are adjusted to 4.5:1.
- Input validation: `InputValidator`, `InputIsRequired`, `InputMaxLength`, `InputIsMultiline`.
- `MessageBoxOptions.CancellationToken` closes a dialog from code. Check `DialogResult.WasCancelled`.
- `DialogResult.ClickedButton` tells custom buttons that share a result apart.
- `DialogStrings` localizes every built-in string. Configure it through `FluentDialogOptions.Strings`.
- Owner dimming (`FluentDialogOptions.DimOwnerWindow`, `MessageBoxOptions.DimOwner`).
- System sounds that match the icon (`FluentDialogOptions.PlaySounds`, `MessageBoxOptions.PlaySound`).
- `MessageBoxOptions.ShowCloseButton`.
- Ctrl+C copies the dialog text in the classic `MessageBox` format. The message text is selectable.
- Toasts: `ActionText` / `OnAction`, `PauseOnHover`, `ShowCountdown`. `Duration = TimeSpan.Zero` keeps a toast open until dismissed.
- Progress: `ProgressOptions.Detail`, `ProgressOptions.BlockOwner`, `IProgressController.Report(value, message)` and `SetDetail(...)`.
- Builder: `WithException`, `WithIconContent`, `WithHyperlink`, `WithTimeout`, `WithDetailedText`, `WithSelection`, `WithInputValidation`, `WithRequiredInput`, `WithInputOptions`, `WithSizeLimits`, `WithCloseButton`, `WithCancellation`, `WithSound`, `WithOwnerDimming`.
- Theme tokens `SurfaceFooter`, `StatusInfoSubtle`, `OnStatusSolid` and `FocusStroke`. They are derived automatically when a custom preset written for 2.0 omits them.
- `IFluentDialogThemeService.IsFollowingSystemTheme` and `CurrentCustomPresetName`.
- Multi-targeting: `net8.0-windows` and `net10.0-windows`. Added SourceLink-ready, deterministic packaging.
- Unit test project, and tests in CI.
- Demo app redesigned to match: Windows 11 navigation, a Light/Dark/System switcher, a sidebar that always shows the last dialog result, a "New in 2.1" section, and System preset and Windows-accent options on the Theming page. Its styles are built on the library's own Fluent styles. The demo now targets .NET 10.

### Fixed

- **UI hang:** showing more toasts than `MaxToasts` looped forever, because removing a toast is animated.
- **License dialogs:** `RequireScrollToBottom` was never enforced. OK/Yes stay disabled until the text is read.
- **Crash on first dialog** when `FluentDialogs.Theme.xaml` wasn't merged in App.xaml, or when `MessageBoxService` was created without a theme service. The theme now loads before any window is created.
- The v1 `IMessageBoxThemeService` constructor path loaded v1-only resources that the v2 windows can't use. It now drives the v2 theme.
- `MessageBoxOptions.IconContent` was ignored.
- `MessageBoxIcon.None` showed the Info icon.
- Progress: the cancellation token was disposed when the window closed (`ObjectDisposedException` for callers). Alt+F4 closed the window without cancelling. Cross-thread updates blocked the caller with `Dispatcher.Invoke`. `CloseAsync` was not idempotent.
- `RunWithProgressAsync` swallowed every `OperationCanceledException`. It now swallows only user cancellation.
- Toasts stole keyboard focus from the app.
- A toast with its own `Position` moved every other toast. Each position now has its own stack.
- Centered toasts ignored the work area's left offset. Toasts appear on the monitor of the active window.
- Hidden toast windows kept the app running after the main window closed.
- `OnClose` could fire twice. Exceptions in toast callbacks left the toast on screen. They are now rethrown on the dispatcher.
- Dialogs crashed when the resolved owner window had not been shown yet. Dialogs without an owner had no taskbar entry and could get lost behind other apps.
- A second `AddFluentDialogs()` call duplicated registrations and overwrote the first call's strings.
- Several resource keys referenced by styles did not exist (`FDSizeIconPresenterDefault`, `FDSizeDetailPanelMinHeight`, `FDSpacingDialogExceptionPadding`, `FDTypeLineHeightRelaxed`, `FDColorShadow`).
- The list and combo item styles were never applied.

### Performance

- Progress updates from background threads are coalesced: the window keeps at most one pending UI update and shows the newest values. 200,000 reports went from 1.26 s and 195 MB allocated to 6 ms and 0.3 MB.
- Dropdowns virtualize their items. Opening a 20,000-item dropdown went from 2 s and 20,000 item containers to 0.14 s and 10. List selection also sets recycling virtualization explicitly.
- Countdown lines (auto-close dialogs, toasts) animate a render transform at 30 fps instead of `ProgressBar.Value`. Five counting-down toasts went from about 150 layout passes in 2 s to none.
- Theme updates swap whole dictionaries in place (one resource-change notification instead of one per key) and skip the update when derived colors haven't changed. This matters because Windows raises preference-change events often.
- `IncludeLegacyCompatibility = false` now works: it drops the v1 key aliases from the theme. Before, the option had no effect.
- `ColorContrastConverter` returns shared frozen brushes instead of allocating one per conversion.
- Leak check: after 25 dialogs, 20 toasts and 10 progress windows, no window, view model or toast stays alive after GC.

### Changed (behavior)

- Escape and the close button return the Cancel button's result. With only one button, they return that button's result, matching Win32 `MessageBox` (an OK-only dialog now returns `OK` instead of `Cancel`). Alt+F4 does the same.
- Input, selection, dropdown and license shortcuts no longer show the question icon, following the Windows guidance to avoid it for prompts.
- Hyperlinks open only `http`, `https` and `mailto` URLs, so data from untrusted sources can't launch programs.
- The default dialog width is 448px of visible card (window width 496 including the shadow margin).
- `MessageBoxThemeService` (the v1 implementation) is marked `[Obsolete]`. `LegacyThemeServiceAdapter` is unchanged.

## [2.0.0]

Theming engine and Fluent design overhaul. See the [release notes](https://github.com/LongKelvin/FluentDialogs.Wpf/compare/v1.1.0...v2.0.0).
