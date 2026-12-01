# Theming Guide

Customize the appearance of FluentDialogs.Wpf dialogs and toasts using the v2 design token system.

## Overview

FluentDialogs uses a **three-layer design token** architecture inspired by modern design systems:

```
┌─────────────────────────────────────────────────┐
│  Primitives  (_Primitives.xaml)                  │
│  Raw color palette — never referenced by controls│
├─────────────────────────────────────────────────┤
│  Semantics   (_Semantics.xaml)                   │
│  Meaning-based aliases — THE customization layer │
├─────────────────────────────────────────────────┤
│  Brushes     (_Brushes.xaml)                     │
│  SolidColorBrush resources consumed by controls  │
└─────────────────────────────────────────────────┘
```

Controls only reference **Brush** tokens (`FDBrush*`). Brushes bind to **Semantic** tokens (`FDSem*`). Semantics reference **Primitive** colors (`FDColor*`). To customize the look, you override the semantic layer — everything downstream updates automatically.

## Setting Up Themes

### 1. Merge Theme Resources (optional)

The theme loads itself on first use. Merge it in `App.xaml` when your own windows use the `FDBrush*` resources:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/FluentDialogs.Wpf;component/Themes/FluentDialogs.Theme.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

`FluentDialogs.Theme.xaml` loads all layers in the correct order:

1. `_Primitives.xaml` — Raw color palette
2. `_Semantics.xaml` — Meaning-based defaults (light)
3. `_Brushes.xaml` — SolidColorBrush public API
4. `_Typography.xaml` — Font families, sizes, weights
5. `_Layout.xaml` — Spacing, radii, sizing, elevation
6. `_Infrastructure.xaml` — Converters (BoolToVisibility, etc.)
7. `Controls/*.xaml` — Button, dialog, progress, toast, input, icon and scrollbar styles
8. `Legacy/v1-compat.xaml` — v1 key aliases (removed when `IncludeLegacyCompatibility = false`)

The active preset (Light, Dark, System or custom) is added at runtime by `IFluentDialogThemeService`.

### 2. Register Services

```csharp
services.AddFluentDialogs(options =>
{
    options.DefaultPreset = MessageBoxTheme.Light; // or Dark, or System
});
```

---

## Switching Themes at Runtime

### Using IFluentDialogThemeService (v2)

Inject `IFluentDialogThemeService` — the primary theme management interface:

```csharp
public class SettingsViewModel
{
    private readonly IFluentDialogThemeService _theme;

    public SettingsViewModel(IFluentDialogThemeService theme)
    {
        _theme = theme;
    }

    public bool IsDarkMode
    {
        get => _theme.CurrentPreset == MessageBoxTheme.Dark;
        set => _theme.ApplyPreset(value ? MessageBoxTheme.Dark : MessageBoxTheme.Light);
    }
}
```

### Using IMessageBoxThemeService (v1 Legacy)

The v1 interface still works via a built-in legacy adapter:

```csharp
// Still works — routes through the v2 service internally
_themeService.SetTheme(MessageBoxTheme.Dark);
```

---

## Preset Changed Event

React to theme preset changes across your application:

```csharp
public class AppViewModel : IDisposable
{
    private readonly IFluentDialogThemeService _theme;

    public AppViewModel(IFluentDialogThemeService theme)
    {
        _theme = theme;
        _theme.PresetChanged += OnPresetChanged;
    }

    private void OnPresetChanged(object? sender, ThemePresetChangedEventArgs e)
    {
        Console.WriteLine($"Theme changed from {e.OldPreset} to {e.NewPreset}");

        // Update app-specific theme elements
        UpdateApplicationTheme(e.NewPreset);

        // Persist preference
        Settings.Default.Theme = e.NewPreset.ToString();
        Settings.Default.Save();
    }

    public void Dispose()
    {
        _theme.PresetChanged -= OnPresetChanged;
    }
}
```

---

## Accent / Brand Color

Set a custom accent color that automatically derives hover and pressed states:

```csharp
services.AddFluentDialogs(options =>
{
    options.AccentColor = Color.FromRgb(0, 120, 212); // Your brand color
});
```

Or at runtime:

```csharp
_theme.SetAccentColor(Color.FromRgb(128, 0, 128)); // Purple brand
```

This derives the following semantic tokens the way Fluent does, so the result works on both light and dark surfaces:
- `FDSemInteractiveDefault`: the accent color
- `FDSemInteractiveHover`: the accent at 90% over the surface
- `FDSemInteractivePressed`: the accent at 80% over the surface
- `FDSemOnInteractive`: black or white, whichever has more contrast with the accent
- `FDSemLinkDefault` / `FDSemLinkHover`: the accent, adjusted to at least 4.5:1 contrast with the surface

The accent is re-derived when you switch presets. To follow the Windows accent instead, call `UseSystemAccentColor()` (see [Theme Synchronization](#theme-synchronization)). Explicit `SetToken` overrides always win over derived values.

---

## Custom Header Color

Color the dialog header per dialog (`TitleBarColor`):

```csharp
var options = new MessageBoxOptions
{
    Title = "Brand Dialog",
    Message = "This dialog uses your brand color.",
    Buttons = MessageBoxButtons.OK,
    TitleBarColor = Color.FromRgb(0, 120, 212)
};

await _messageBox.ShowAsync(options);
```

The text color automatically adjusts for contrast (light text on dark backgrounds, dark text on light backgrounds).

---

## Customizing with Token Overrides

### At Registration Time

Override individual tokens when configuring the service:

```csharp
services.AddFluentDialogs(options =>
{
    options.DefaultPreset = MessageBoxTheme.Light;

    // Override specific tokens
    options.TokenOverrides[ThemeTokenKeys.InteractiveDefault] = Colors.Purple;
    options.TokenOverrides[ThemeTokenKeys.StatusSuccess] = Color.FromRgb(0, 168, 107);
});
```

### At Runtime

Override tokens dynamically via C#:

```csharp
// Override a single token
_theme.SetToken(ThemeTokenKeys.InteractiveDefault, Colors.DarkOrange);

// Clear all overrides (revert to preset values)
_theme.ClearOverrides();
```

### In XAML (App.xaml)

Override semantic tokens after merging the theme entry point:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/FluentDialogs.Wpf;component/Themes/FluentDialogs.Theme.xaml"/>
        </ResourceDictionary.MergedDictionaries>

        <!-- Override semantic tokens directly -->
        <Color x:Key="FDSemInteractiveDefault">#00A86B</Color>
        <Color x:Key="FDSemInteractiveHover">#008F5A</Color>
        <Color x:Key="FDSemInteractivePressed">#007A4D</Color>
        <Color x:Key="FDSemStatusError">#C42B1C</Color>
    </ResourceDictionary>
</Application.Resources>
```

---

## Semantic Token Reference

All `FDSem*` tokens and what they color. Override these to customize the look. Values follow the Windows 11 Fluent 2 palette.

### Surface

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemSurfacePrimary` | Dialog, toast and progress backgrounds | `#FFFFFF` | `#2B2B2B` |
| `FDSemSurfaceSecondary` | Detail panels, lists | `#FAFAFA` | `#333333` |
| `FDSemSurfaceFooter` *(2.1, optional)* | Button band at the bottom of dialogs | `#F3F3F3` | `#202020` |
| `FDSemSurfaceOverlay` | Smoke layer over the owner window | `#4D000000` | `#4D000000` |

### On Surface (Text)

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemOnSurfacePrimary` | Titles and body text | `#1B1B1B` | `#FFFFFF` |
| `FDSemOnSurfaceSecondary` | Hints, captions, toast messages | `#616161` | `#CFCFCF` |

### Interactive (Accent)

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemInteractiveDefault` | Primary buttons, focus underline, selection pill | `#005FB8` | `#60CDFF` |
| `FDSemInteractiveHover` | Primary hover | `#196FBF` | `#5BBDEA` |
| `FDSemInteractivePressed` | Primary pressed | `#337FC6` | `#55ADD5` |
| `FDSemOnInteractive` | Text on primary and danger buttons | `#FFFFFF` | `#000000` |

`SetAccentColor` and `UseSystemAccentColor` set all four, plus the link colors, from one color.

### Neutral (Standard Buttons and Fields)

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemNeutralDefault` | Standard buttons, text fields | `#FBFBFB` | `#373737` |
| `FDSemNeutralHover` | Hover | `#F5F5F5` | `#3D3D3D` |
| `FDSemNeutralPressed` | Pressed | `#EEEEEE` | `#303030` |

### Status

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemStatusError` | Error icon, danger button, validation underline | `#C42B1C` | `#FF99A4` |
| `FDSemStatusErrorSubtle` | Exception card background | `#FDE7E9` | `#442726` |
| `FDSemOnStatusError` | Error text (validation, exception type) | `#A4262C` | `#FF99A4` |
| `FDSemStatusErrorHover` | Danger hover | `#B02719` | `#E88A95` |
| `FDSemStatusErrorPressed` | Danger pressed | `#9C2316` | `#CC7A83` |
| `FDSemStatusWarning` | Warning icon | `#9D5D00` | `#FCE100` |
| `FDSemStatusWarningSubtle` | Warning tint | `#FFF4CE` | `#433519` |
| `FDSemStatusSuccess` | Success icon | `#0F7B0F` | `#6CCB5F` |
| `FDSemStatusSuccessSubtle` | Success tint | `#DFF6DD` | `#393D1B` |
| `FDSemStatusInfo` | Info icon | `#005FB8` | `#60CDFF` |
| `FDSemStatusInfoSubtle` *(2.1, optional)* | Info tint | `#EEF4FA` | `#2C3A44` |
| `FDSemOnStatusSolid` *(2.1, optional)* | Glyph drawn on status icons | `#FFFFFF` | `#000000` |

### Border, Focus and Shadow

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemBorderDefault` | Card, button and field borders | `#E5E5E5` | `#3D3D3D` |
| `FDSemBorderStrong` | Field underline, checkbox border, scrollbar thumb | `#8A8A8A` | `#9A9A9A` |
| `FDSemFocusStroke` *(2.1, optional)* | Keyboard focus ring | `#1B1B1B` | `#FFFFFF` |
| `FDSemShadow` | Elevation shadow color | `#000000` | `#000000` |

### Link

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemLinkDefault` | Hyperlinks, "Show details" | `#005FB8` | `#99EBFF` |
| `FDSemLinkHover` | Hyperlink hover | `#003E92` | `#60CDFF` |

### Subtle Buttons (Close, Copy, List Hover)

| Token Key | Used for | Light | Dark |
|-----------|----------|-------|------|
| `FDSemCloseHover` | Subtle button hover, list item hover | `#EBEBEB` | `#3A3A3A` |
| `FDSemClosePressed` | Subtle button pressed | `#E0E0E0` | `#333333` |
| `FDSemOnClose` | Reserved for custom templates | `#1B1B1B` | `#FFFFFF` |

### Optional tokens and older presets

Tokens marked *optional* were added in 2.1. When a custom preset leaves them out, the theme service derives them from the preset's other colors:
- The footer is a slightly darker shade of the surface.
- Icon glyphs pick black or white by contrast.
- The focus ring uses the primary text color.

Presets written for 2.0 keep working unchanged.

### Layout, type and motion tokens

Spacing, radius, elevation, sizes and durations live in `_Layout.xaml`; fonts, sizes and weights live in `_Typography.xaml`. Override any of them in `App.xaml` after the theme dictionary, for example:

```xml
<CornerRadius x:Key="FDRadiusMd">4</CornerRadius>
<FontFamily x:Key="FDTypeFontFamily">Inter, Segoe UI</FontFamily>
```

---

## Creating a Custom Preset

Create a complete custom preset by defining all `FDSem*` keys in a ResourceDictionary.

### MyBrandPreset.xaml

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Surface -->
    <Color x:Key="FDSemSurfacePrimary">#1A1A2E</Color>
    <Color x:Key="FDSemSurfaceSecondary">#22223A</Color>
    <Color x:Key="FDSemSurfaceOverlay">#40000000</Color>

    <!-- Text -->
    <Color x:Key="FDSemOnSurfacePrimary">#EAEAEA</Color>
    <Color x:Key="FDSemOnSurfaceSecondary">#A0A0B0</Color>

    <!-- Interactive / Accent -->
    <Color x:Key="FDSemInteractiveDefault">#E94560</Color>
    <Color x:Key="FDSemInteractiveHover">#D63850</Color>
    <Color x:Key="FDSemInteractivePressed">#C02040</Color>
    <Color x:Key="FDSemOnInteractive">#FFFFFF</Color>

    <!-- Neutral -->
    <Color x:Key="FDSemNeutralDefault">#2A2A4E</Color>
    <Color x:Key="FDSemNeutralHover">#3A3A6E</Color>
    <Color x:Key="FDSemNeutralPressed">#1A1A2E</Color>

    <!-- Status -->
    <Color x:Key="FDSemStatusError">#FF6B6B</Color>
    <Color x:Key="FDSemStatusErrorSubtle">#3D2020</Color>
    <Color x:Key="FDSemOnStatusError">#FFFFFF</Color>
    <Color x:Key="FDSemStatusErrorHover">#E55A5A</Color>
    <Color x:Key="FDSemStatusErrorPressed">#CC4A4A</Color>
    <Color x:Key="FDSemStatusWarning">#FCB828</Color>
    <Color x:Key="FDSemStatusWarningSubtle">#3D3519</Color>
    <Color x:Key="FDSemStatusSuccess">#6CCB5F</Color>
    <Color x:Key="FDSemStatusSuccessSubtle">#2D3D1B</Color>
    <Color x:Key="FDSemStatusInfo">#60CDFF</Color>

    <!-- Border & Shadow -->
    <Color x:Key="FDSemBorderDefault">#2A2A4E</Color>
    <Color x:Key="FDSemBorderStrong">#4A4A7E</Color>
    <Color x:Key="FDSemShadow">#60000000</Color>

    <!-- Link -->
    <Color x:Key="FDSemLinkDefault">#E94560</Color>
    <Color x:Key="FDSemLinkHover">#D63850</Color>

    <!-- Subtle buttons (close, copy, list hover) -->
    <Color x:Key="FDSemCloseHover">#2E2E50</Color>
    <Color x:Key="FDSemClosePressed">#26264A</Color>
    <Color x:Key="FDSemOnClose">#EAEAEA</Color>

    <!-- Optional (2.1): derived automatically when omitted -->
    <Color x:Key="FDSemSurfaceFooter">#141428</Color>
    <Color x:Key="FDSemFocusStroke">#EAEAEA</Color>
</ResourceDictionary>
```

### Apply Custom Preset

#### At Registration

```csharp
services.AddFluentDialogs(options =>
{
    options.CustomPresetUri = new Uri(
        "pack://application:,,,/YourApp;component/Themes/MyBrandPreset.xaml");
});
```

#### At Runtime

```csharp
_theme.ApplyCustomPreset(
    new Uri("pack://application:,,,/YourApp;component/Themes/MyBrandPreset.xaml"),
    "My Brand");
```

---

## Theme Synchronization

### Follow the Windows Theme

Since 2.1 this is built in. Apply `MessageBoxTheme.System`, and dialogs switch between Light and Dark when the user changes **Settings › Personalization › Colors › Choose your mode**:

```csharp
// At startup
services.AddFluentDialogs(o => o.DefaultPreset = MessageBoxTheme.System);

// Or at runtime
theme.ApplyPreset(MessageBoxTheme.System);

theme.IsFollowingSystemTheme; // true
theme.CurrentPreset;          // the resolved Light or Dark
```

`PresetChanged` fires each time Windows switches, so your own UI can follow along. Applying `Light`, `Dark` or a custom preset stops following the system.

### Follow the Windows Accent Color

```csharp
services.AddFluentDialogs(o => o.UseSystemAccentColor = true);
// or
theme.UseSystemAccentColor();
```

The library uses the accent shade Windows itself uses for each mode: a darker shade on light surfaces and a lighter one on dark. It updates when the user changes the accent. `SetAccentColor` or `ClearOverrides` turns it off.

### Persist Theme Preference

```csharp
public class SettingsViewModel
{
    private readonly IFluentDialogThemeService _theme;

    public SettingsViewModel(IFluentDialogThemeService theme)
    {
        _theme = theme;

        // Load saved preference
        if (Enum.TryParse<MessageBoxTheme>(Settings.Default.Theme, out var preset))
        {
            _theme.ApplyPreset(preset);
        }

        // Save on change
        _theme.PresetChanged += (_, e) =>
        {
            Settings.Default.Theme = e.NewPreset.ToString();
            Settings.Default.Save();
        };
    }
}
```

---

## Token Architecture Deep Dive

### Naming Convention

All resource keys follow the pattern: `FD{Layer}{Category}{Variant}{State}`

| Prefix | Layer | Purpose |
|--------|-------|---------|
| `FDColor` | Primitive | Raw palette values (Neutral000–1000, Accent100–600, etc.) |
| `FDSem` | Semantic | Meaning-based aliases — the customization surface |
| `FDBrush` | Brush | `SolidColorBrush` resources consumed by styles |
| `FDType` | Typography | Font family, size, weight |
| `FDRadius` | Layout | Corner radii |
| `FDSpacing` | Layout | Margins and padding |
| `FDSize` | Layout | Component sizing |

### How Layers Connect

```xml
<!-- _Primitives.xaml — raw value -->
<Color x:Key="FDColorAccent400">#005FB8</Color>

<!-- _Semantics.xaml — meaning -->
<Color x:Key="FDSemInteractiveDefault">#005FB8</Color>

<!-- _Brushes.xaml — brush that controls consume -->
<SolidColorBrush x:Key="FDBrushInteractiveDefault"
                 Color="{DynamicResource FDSemInteractiveDefault}"/>
```

When you override `FDSemInteractiveDefault`, the brush updates automatically because it uses `DynamicResource`.

### ThemeTokenKeys Constants

Use `ThemeTokenKeys` from C# to avoid magic strings:

```csharp
using FluentDialogs;

// Semantic keys
_theme.SetToken(ThemeTokenKeys.InteractiveDefault, Colors.Purple);
_theme.SetToken(ThemeTokenKeys.StatusError, Color.FromRgb(220, 50, 50));

// Brush keys (for FindResource)
var brush = (SolidColorBrush)FindResource(ThemeTokenKeys.Brushes.InteractiveDefault);
```

---

## Disabling Legacy Compatibility

By default, `FluentDialogs.Theme.xaml` includes `Legacy/v1-compat.xaml` which maps old v1 keys (`DialogBackgroundColor`, `PrimaryButtonBackgroundColor`, etc.) to the v2 token system. To opt out for a smaller resource tree:

```csharp
services.AddFluentDialogs(options =>
{
    options.IncludeLegacyCompatibility = false;
});
```

> **Warning:** Only set this to `false` if you have no code or XAML referencing v1 resource keys.

---

## v1 → v2 Key Migration Reference

If migrating custom theme overrides from v1 to v2:

| v1 Key | v2 Semantic Token |
|--------|-------------------|
| `DialogBackgroundColor` | `FDSemSurfacePrimary` |
| `DialogForegroundColor` | `FDSemOnSurfacePrimary` |
| `DialogSecondaryForegroundColor` | `FDSemOnSurfaceSecondary` |
| `DialogBorderColor` | `FDSemBorderDefault` |
| `PrimaryButtonBackgroundColor` | `FDSemInteractiveDefault` |
| `PrimaryButtonHoverBackgroundColor` | `FDSemInteractiveHover` |
| `PrimaryButtonPressedBackgroundColor` | `FDSemInteractivePressed` |
| `PrimaryButtonForegroundColor` | `FDSemOnInteractive` |
| `ButtonBackgroundColor` | `FDSemNeutralDefault` |
| `ButtonHoverBackgroundColor` | `FDSemNeutralHover` |
| `ButtonPressedBackgroundColor` | `FDSemNeutralPressed` |
| `DangerButtonBackgroundColor` | `FDSemStatusError` |
| `DangerButtonHoverBackgroundColor` | `FDSemStatusErrorHover` |
| `DangerButtonPressedBackgroundColor` | `FDSemStatusErrorPressed` |
| `InfoIconColor` | `FDSemStatusInfo` |
| `WarningIconColor` | `FDSemStatusWarning` |
| `ErrorIconColor` | `FDSemStatusError` |
| `SuccessIconColor` | `FDSemStatusSuccess` |
| `ToastBackgroundColor` | `FDSemSurfacePrimary` |
| `ToastForegroundColor` | `FDSemOnSurfacePrimary` |

---

## Best Practices

1. **Merge only `FluentDialogs.Theme.xaml`** — It handles all internal dependencies and ordering
2. **Override semantics, not brushes** — Override `FDSem*` Color tokens; brushes update automatically via DynamicResource
3. **Use `ThemeTokenKeys` constants** — Avoid magic strings in C# when calling `SetToken()`
4. **Test both presets** — Ensure custom overrides look correct in both Light and Dark modes
5. **Consider accessibility** — Ensure sufficient contrast ratios (4.5:1 for text, 3:1 for large text)
6. **Keep presets complete** — When creating a custom preset, define ALL `FDSem*` keys (use `Presets/Light.xaml` as a template)
7. **Use accent color for branding** — `SetAccentColor()` or `options.AccentColor` is the simplest way to apply a brand color
