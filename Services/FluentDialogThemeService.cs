using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using FluentDialogs.Abstractions;
using FluentDialogs.Enums;
using FluentDialogs.Models;

namespace FluentDialogs.Services;

/// <summary>
/// v2 implementation of the FluentDialogs theme service.
/// Manages preset switching (including following the Windows app mode), accent color,
/// and runtime token overrides.
/// </summary>
/// <remarks>
/// <para>
/// Presets, derived tokens and runtime overrides are injected into <c>FluentDialogs.Theme.xaml</c>'s own
/// <see cref="ResourceDictionary.MergedDictionaries"/>, in that order (later wins).
/// </para>
/// <para>
/// <b>WPF limitation:</b> <c>DynamicResource</c> on <c>SolidColorBrush.Color</c> inside a
/// <see cref="ResourceDictionary"/> does not re-evaluate when the referenced Color changes, because
/// Freezables without a visual-tree mentor get no resource-change notifications. <c>SyncBrushColors</c>
/// runs after every mutation and pushes the resolved colors onto each brush.
/// </para>
/// <para>All public members must be called on the UI thread.</para>
/// </remarks>
public sealed class FluentDialogThemeService : IFluentDialogThemeService, IDisposable
{
    private static readonly Uri LightPresetUri =
        new("pack://application:,,,/FluentDialogs.Wpf;component/Themes/Presets/Light.xaml", UriKind.Absolute);

    private static readonly Uri DarkPresetUri =
        new("pack://application:,,,/FluentDialogs.Wpf;component/Themes/Presets/Dark.xaml", UriKind.Absolute);

    private static readonly Uri ThemeEntryUri =
        new("pack://application:,,,/FluentDialogs.Wpf;component/Themes/FluentDialogs.Theme.xaml", UriKind.Absolute);

    private const string ThemeEntryFileName = "FluentDialogs.Theme.xaml";

    /// <summary>
    /// Every SolidColorBrush key mapped to the semantic Color key it renders.
    /// Covers the v2 FDBrush* layer and the v1-compat legacy aliases.
    /// </summary>
    private static readonly (string BrushKey, string ColorKey)[] BrushColorMappings =
    [
        // ── v2 public API brushes (_Brushes.xaml) ──
        (ThemeTokenKeys.Brushes.SurfacePrimary, ThemeTokenKeys.SurfacePrimary),
        (ThemeTokenKeys.Brushes.SurfaceSecondary, ThemeTokenKeys.SurfaceSecondary),
        (ThemeTokenKeys.Brushes.SurfaceOverlay, ThemeTokenKeys.SurfaceOverlay),
        (ThemeTokenKeys.Brushes.OnSurfacePrimary, ThemeTokenKeys.OnSurfacePrimary),
        (ThemeTokenKeys.Brushes.OnSurfaceSecondary, ThemeTokenKeys.OnSurfaceSecondary),
        (ThemeTokenKeys.Brushes.InteractiveDefault, ThemeTokenKeys.InteractiveDefault),
        (ThemeTokenKeys.Brushes.InteractiveHover, ThemeTokenKeys.InteractiveHover),
        (ThemeTokenKeys.Brushes.InteractivePressed, ThemeTokenKeys.InteractivePressed),
        (ThemeTokenKeys.Brushes.OnInteractive, ThemeTokenKeys.OnInteractive),
        (ThemeTokenKeys.Brushes.NeutralDefault, ThemeTokenKeys.NeutralDefault),
        (ThemeTokenKeys.Brushes.NeutralHover, ThemeTokenKeys.NeutralHover),
        (ThemeTokenKeys.Brushes.NeutralPressed, ThemeTokenKeys.NeutralPressed),
        (ThemeTokenKeys.Brushes.StatusError, ThemeTokenKeys.StatusError),
        (ThemeTokenKeys.Brushes.StatusErrorSubtle, ThemeTokenKeys.StatusErrorSubtle),
        (ThemeTokenKeys.Brushes.OnStatusError, ThemeTokenKeys.OnStatusError),
        (ThemeTokenKeys.Brushes.StatusErrorHover, ThemeTokenKeys.StatusErrorHover),
        (ThemeTokenKeys.Brushes.StatusErrorPressed, ThemeTokenKeys.StatusErrorPressed),
        (ThemeTokenKeys.Brushes.StatusWarning, ThemeTokenKeys.StatusWarning),
        (ThemeTokenKeys.Brushes.StatusWarningSubtle, ThemeTokenKeys.StatusWarningSubtle),
        (ThemeTokenKeys.Brushes.StatusSuccess, ThemeTokenKeys.StatusSuccess),
        (ThemeTokenKeys.Brushes.StatusSuccessSubtle, ThemeTokenKeys.StatusSuccessSubtle),
        (ThemeTokenKeys.Brushes.StatusInfo, ThemeTokenKeys.StatusInfo),
        (ThemeTokenKeys.Brushes.BorderDefault, ThemeTokenKeys.BorderDefault),
        (ThemeTokenKeys.Brushes.BorderStrong, ThemeTokenKeys.BorderStrong),
        (ThemeTokenKeys.Brushes.Shadow, ThemeTokenKeys.Shadow),
        (ThemeTokenKeys.Brushes.LinkDefault, ThemeTokenKeys.LinkDefault),
        (ThemeTokenKeys.Brushes.LinkHover, ThemeTokenKeys.LinkHover),
        (ThemeTokenKeys.Brushes.CloseHover, ThemeTokenKeys.CloseHover),
        (ThemeTokenKeys.Brushes.ClosePressed, ThemeTokenKeys.ClosePressed),
        (ThemeTokenKeys.Brushes.OnClose, ThemeTokenKeys.OnClose),
        (ThemeTokenKeys.Brushes.SurfaceFooter, ThemeTokenKeys.SurfaceFooter),
        (ThemeTokenKeys.Brushes.StatusInfoSubtle, ThemeTokenKeys.StatusInfoSubtle),
        (ThemeTokenKeys.Brushes.OnStatusSolid, ThemeTokenKeys.OnStatusSolid),
        (ThemeTokenKeys.Brushes.FocusStroke, ThemeTokenKeys.FocusStroke),

        // ── v1-compat legacy brush aliases (Legacy/v1-compat.xaml) ──
        ("DialogBackgroundBrush", ThemeTokenKeys.SurfacePrimary),
        ("DialogOverlayBrush", ThemeTokenKeys.SurfaceOverlay),
        ("DialogForegroundBrush", ThemeTokenKeys.OnSurfacePrimary),
        ("DialogSecondaryForegroundBrush", ThemeTokenKeys.OnSurfaceSecondary),
        ("DialogBorderBrush", ThemeTokenKeys.BorderDefault),
        ("DialogShadowBrush", ThemeTokenKeys.Shadow),
        ("ButtonBackgroundBrush", ThemeTokenKeys.NeutralDefault),
        ("ButtonForegroundBrush", ThemeTokenKeys.OnSurfacePrimary),
        ("ButtonBorderBrush", ThemeTokenKeys.BorderDefault),
        ("ButtonHoverBackgroundBrush", ThemeTokenKeys.NeutralHover),
        ("ButtonHoverBorderBrush", ThemeTokenKeys.BorderStrong),
        ("ButtonPressedBackgroundBrush", ThemeTokenKeys.NeutralPressed),
        ("PrimaryButtonBackgroundBrush", ThemeTokenKeys.InteractiveDefault),
        ("PrimaryButtonForegroundBrush", ThemeTokenKeys.OnInteractive),
        ("PrimaryButtonHoverBackgroundBrush", ThemeTokenKeys.InteractiveHover),
        ("PrimaryButtonPressedBackgroundBrush", ThemeTokenKeys.InteractivePressed),
        ("DangerButtonBackgroundBrush", ThemeTokenKeys.StatusError),
        ("DangerButtonForegroundBrush", ThemeTokenKeys.OnInteractive),
        ("DangerButtonHoverBackgroundBrush", ThemeTokenKeys.StatusErrorHover),
        ("DangerButtonPressedBackgroundBrush", ThemeTokenKeys.StatusErrorPressed),
        ("ExceptionBackgroundBrush", ThemeTokenKeys.StatusErrorSubtle),
        ("ExceptionBorderBrush", ThemeTokenKeys.OnStatusError),
        ("ExceptionForegroundBrush", ThemeTokenKeys.OnStatusError),
        ("HyperlinkBrush", ThemeTokenKeys.LinkDefault),
        ("HyperlinkHoverBrush", ThemeTokenKeys.LinkHover),
        ("ErrorDialogBorderBrush", ThemeTokenKeys.StatusError),
        ("ErrorDialogAccentBrush", ThemeTokenKeys.StatusErrorSubtle),
        ("WarningDialogBorderBrush", ThemeTokenKeys.StatusWarning),
        ("WarningDialogAccentBrush", ThemeTokenKeys.StatusWarningSubtle),
        ("DialogBackground", ThemeTokenKeys.SurfacePrimary),
        ("DialogForeground", ThemeTokenKeys.OnSurfacePrimary),
        ("DialogSecondaryForeground", ThemeTokenKeys.OnSurfaceSecondary),
    ];

    private readonly FluentDialogOptions _options;
    private ResourceDictionary _derivedTokens = new();
    private readonly ResourceDictionary _runtimeOverrides = new();
    private readonly SystemThemeWatcher _systemWatcher = new();

    private ResourceDictionary? _themeDict;
    private ResourceDictionary? _activePresetDict;
    private ResourceDictionary? _target;
    private Color? _accentColor;
    private bool _useSystemAccent;
    private bool _followSystem;
    private bool _isLoaded;
    private bool _disposed;

    /// <inheritdoc/>
    public MessageBoxTheme CurrentPreset { get; private set; }

    /// <inheritdoc/>
    public bool IsFollowingSystemTheme => _followSystem;

    /// <inheritdoc/>
    public string? CurrentCustomPresetName { get; private set; }

    /// <inheritdoc/>
    public event EventHandler<ThemePresetChangedEventArgs>? PresetChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="FluentDialogThemeService"/> class.
    /// </summary>
    /// <param name="options">The theming options.</param>
    public FluentDialogThemeService(FluentDialogOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _followSystem = options.DefaultPreset == MessageBoxTheme.System && options.CustomPresetUri is null;
        CurrentPreset = Resolve(options.DefaultPreset);
        _accentColor = options.AccentColor;
        _useSystemAccent = options.UseSystemAccentColor && !options.AccentColor.HasValue;
        _systemWatcher.Changed += OnSystemThemeChanged;
    }

    /// <summary>
    /// Gets a value indicating whether the theme has been loaded into the application resources.
    /// </summary>
    public bool IsLoaded => _isLoaded;

    /// <inheritdoc/>
    public void EnsureThemeLoaded(ResourceDictionary? target = null)
    {
        VerifyUIThread();

        if (_isLoaded)
        {
            // Called before every dialog, progress window and toast.
            SyncWithApplicationTheme();
            return;
        }

        _target = target ?? Application.Current?.Resources
            ?? throw new InvalidOperationException(
                "Application.Current.Resources is not available. Provide a target ResourceDictionary explicitly.");

        // 1. Find FluentDialogs.Theme.xaml already merged from App.xaml, or merge it ourselves.
        _themeDict = FindExistingThemeDict(_target);
        if (_themeDict is null)
        {
            _themeDict = new ResourceDictionary { Source = ThemeEntryUri };
            _target.MergedDictionaries.Add(_themeDict);
        }

        // Optional: drop the v1 key aliases (about 70 brushes and styles) when the app does not use them.
        if (!_options.IncludeLegacyCompatibility)
        {
            RemoveLegacyCompatibility(_themeDict);
        }

        // 2. Preset → derived tokens → runtime overrides (last wins).
        var presetUri = _options.CustomPresetUri ?? GetBuiltInPresetUri(CurrentPreset);
        _activePresetDict = new ResourceDictionary { Source = presetUri };
        _themeDict.MergedDictionaries.Add(_activePresetDict);
        _themeDict.MergedDictionaries.Add(_derivedTokens);
        _themeDict.MergedDictionaries.Add(_runtimeOverrides);

        if (_options.CustomPresetUri is not null)
        {
            CurrentCustomPresetName = _options.CustomPresetUri.OriginalString;
        }

        foreach (var kvp in _options.TokenOverrides)
        {
            _runtimeOverrides[kvp.Key] = kvp.Value;
        }

        _isLoaded = true;
        UpdateSystemWatcher();
        Refresh();

        ThemeValidator.ValidateIfDebug(_target);

        SyncWithApplicationTheme();
    }

    /// <inheritdoc/>
    public bool IsDarkMode =>
        CurrentPreset == MessageBoxTheme.Dark ||
        (CurrentPreset == MessageBoxTheme.System && SystemThemeWatcher.IsDarkMode());

    /// <summary>
    /// Gets a value indicating whether Windows apps are currently set to dark mode
    /// (Settings › Personalization › Colors › Choose your mode).
    /// </summary>
    public static bool IsSystemDarkMode => SystemThemeWatcher.IsDarkMode();

    /// <summary>
    /// When <see cref="FluentDialogOptions.FollowApplicationTheme"/> is on, switches the preset to match
    /// the host application's theme. Custom presets are left alone.
    /// </summary>
    internal void SyncWithApplicationTheme()
    {
        if (!_options.FollowApplicationTheme || !_isLoaded || CurrentCustomPresetName is not null)
        {
            return;
        }

        var appTheme = ReadApplicationTheme();
        if (appTheme is null)
        {
            return;
        }

        if (appTheme == MessageBoxTheme.System)
        {
            if (!_followSystem)
            {
                ApplyPreset(MessageBoxTheme.System);
            }
        }
        else if (_followSystem || CurrentPreset != appTheme)
        {
            ApplyPreset(appTheme.Value);
        }
    }

    /// <summary>
    /// Reads the host application's light/dark theme: <c>Application.ThemeMode</c> (.NET 9 and later),
    /// then an <c>ApplicationBackgroundColor</c> resource (WPF-UI and similar libraries),
    /// then the main window's background. Returns null when none of them says.
    /// </summary>
    internal static MessageBoxTheme? ReadApplicationTheme()
    {
        var app = Application.Current;
        if (app is null)
        {
            return null;
        }

        // Read through reflection: ThemeMode does not exist on .NET 8 and is marked experimental on .NET 9.
        try
        {
            var themeMode = typeof(Application).GetProperty("ThemeMode")?.GetValue(app);
            var value = themeMode?.GetType().GetProperty("Value")?.GetValue(themeMode) as string;
            switch (value)
            {
                case "Light": return MessageBoxTheme.Light;
                case "Dark": return MessageBoxTheme.Dark;
                case "System": return MessageBoxTheme.System;
            }
        }
        catch (Exception ex) when (ex is System.Reflection.TargetInvocationException or InvalidOperationException)
        {
            // Fall through to the other sources.
        }

        if (app.TryFindResource("ApplicationBackgroundColor") is Color background)
        {
            return ColorMath.IsLight(background) ? MessageBoxTheme.Light : MessageBoxTheme.Dark;
        }

        if (app.MainWindow?.Background is SolidColorBrush { Color.A: 255 } brush)
        {
            return ColorMath.IsLight(brush.Color) ? MessageBoxTheme.Light : MessageBoxTheme.Dark;
        }

        return null;
    }

    /// <inheritdoc/>
    public void ApplyPreset(MessageBoxTheme preset)
    {
        VerifyUIThread();
        EnsureLoaded();

        _followSystem = preset == MessageBoxTheme.System;
        UpdateSystemWatcher();
        SwitchToBuiltInPreset(Resolve(preset), force: true);
    }

    /// <inheritdoc/>
    public void ApplyCustomPreset(Uri presetUri, string? presetName = null)
    {
        VerifyUIThread();
        EnsureLoaded();

        ArgumentNullException.ThrowIfNull(presetUri);

        var oldPreset = CurrentPreset;
        _followSystem = false;
        UpdateSystemWatcher();

        SwapPreset(new ResourceDictionary { Source = presetUri });
        CurrentCustomPresetName = presetName ?? presetUri.OriginalString;

        // Report Light/Dark from the custom preset's surface so callers can adapt their own UI.
        if (_activePresetDict?[ThemeTokenKeys.SurfacePrimary] is Color surface)
        {
            CurrentPreset = ColorMath.IsLight(surface) ? MessageBoxTheme.Light : MessageBoxTheme.Dark;
        }

        Refresh();

        PresetChanged?.Invoke(this, new ThemePresetChangedEventArgs(oldPreset, CurrentPreset, presetName));
    }

    /// <inheritdoc/>
    public void SetToken(string tokenKey, Color color)
    {
        VerifyUIThread();
        EnsureLoaded();

        ArgumentException.ThrowIfNullOrWhiteSpace(tokenKey);
        _runtimeOverrides[tokenKey] = color;

        Refresh();
    }

    /// <inheritdoc/>
    public void SetAccentColor(Color accentColor)
    {
        VerifyUIThread();
        EnsureLoaded();

        _accentColor = accentColor;
        _useSystemAccent = false;
        UpdateSystemWatcher();
        Refresh();
    }

    /// <inheritdoc/>
    public void UseSystemAccentColor()
    {
        VerifyUIThread();
        EnsureLoaded();

        _accentColor = null;
        _useSystemAccent = true;
        UpdateSystemWatcher();
        Refresh();
    }

    /// <inheritdoc/>
    public void ClearOverrides()
    {
        VerifyUIThread();
        EnsureLoaded();

        _runtimeOverrides.Clear();
        _accentColor = null;
        _useSystemAccent = false;
        UpdateSystemWatcher();
        Refresh();
    }

    /// <summary>
    /// Stops listening for Windows theme changes.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _systemWatcher.Changed -= OnSystemThemeChanged;
        _systemWatcher.Dispose();
    }

    // ═══════════════ Private helpers ═══════════════

    private static MessageBoxTheme Resolve(MessageBoxTheme preset) => preset switch
    {
        MessageBoxTheme.System => SystemThemeWatcher.IsDarkMode() ? MessageBoxTheme.Dark : MessageBoxTheme.Light,
        _ => preset
    };

    private void SwitchToBuiltInPreset(MessageBoxTheme resolved, bool force)
    {
        if (!force && resolved == CurrentPreset && CurrentCustomPresetName is null)
        {
            Refresh();
            return;
        }

        var oldPreset = CurrentPreset;
        SwapPreset(new ResourceDictionary { Source = GetBuiltInPresetUri(resolved) });
        CurrentPreset = resolved;
        CurrentCustomPresetName = null;

        Refresh();

        PresetChanged?.Invoke(this, new ThemePresetChangedEventArgs(oldPreset, resolved));
    }

    private void OnSystemThemeChanged(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || _disposed) return;

        dispatcher.BeginInvoke(DispatcherPriority.Normal, () =>
        {
            if (_disposed || !_isLoaded) return;

            if (_followSystem)
            {
                SwitchToBuiltInPreset(Resolve(MessageBoxTheme.System), force: false);
            }
            else if (_useSystemAccent)
            {
                Refresh();
            }
        });
    }

    private void UpdateSystemWatcher()
    {
        if (_followSystem || _useSystemAccent)
        {
            _systemWatcher.Start();
        }
        else
        {
            _systemWatcher.Stop();
        }
    }

    private void SwapPreset(ResourceDictionary newPreset)
    {
        if (_themeDict is null) return;

        // Replace in place: one resource change notification instead of remove/re-add of
        // preset, derived tokens and overrides (each of which invalidates every window).
        var index = _activePresetDict is null ? -1 : _themeDict.MergedDictionaries.IndexOf(_activePresetDict);
        if (index >= 0)
        {
            _themeDict.MergedDictionaries[index] = newPreset;
        }
        else
        {
            _themeDict.MergedDictionaries.Remove(_derivedTokens);
            _themeDict.MergedDictionaries.Remove(_runtimeOverrides);
            _themeDict.MergedDictionaries.Add(newPreset);
            _themeDict.MergedDictionaries.Add(_derivedTokens);
            _themeDict.MergedDictionaries.Add(_runtimeOverrides);
        }

        _activePresetDict = newPreset;
    }

    /// <summary>Recomputes derived tokens and pushes every resolved color onto its brush.</summary>
    private void Refresh()
    {
        UpdateDerivedTokens();
        SyncBrushColors();
    }

    /// <summary>
    /// Fills in tokens the active preset does not define (presets written for v2.0 lack the v2.1
    /// tokens) and the accent-derived tokens, so every combination stays legible.
    /// </summary>
    private void UpdateDerivedTokens()
    {
        if (_themeDict is null) return;

        var next = new Dictionary<string, Color>();
        void SetDerived(string key, Color color)
        {
            // Explicit runtime overrides always win over derived values.
            if (!_runtimeOverrides.Contains(key))
            {
                next[key] = color;
            }
        }

        var surface = ResolveColor(ThemeTokenKeys.SurfacePrimary, Colors.White);
        var onSurface = ResolveColor(ThemeTokenKeys.OnSurfacePrimary, Colors.Black);
        var isLight = ColorMath.IsLight(surface);

        // Accent (explicit color or the Windows accent) → interactive and link states.
        var accent = _accentColor ?? (_useSystemAccent ? SystemThemeWatcher.GetAccentColor(!isLight) : null);
        if (accent is { } a)
        {
            // Fluent derives hover/pressed by lowering the accent's opacity over the surface.
            SetDerived(ThemeTokenKeys.InteractiveDefault, a);
            SetDerived(ThemeTokenKeys.InteractiveHover, ColorMath.Blend(a, surface, 0.9));
            SetDerived(ThemeTokenKeys.InteractivePressed, ColorMath.Blend(a, surface, 0.8));
            SetDerived(ThemeTokenKeys.OnInteractive, ColorMath.ReadableOn(a));

            var link = ColorMath.EnsureContrast(a, surface, 4.5);
            SetDerived(ThemeTokenKeys.LinkDefault, link);
            SetDerived(ThemeTokenKeys.LinkHover, isLight ? ColorMath.Darken(link, 0.2) : ColorMath.Lighten(link, 0.2));
        }

        // Optional v2.1 tokens a custom preset may leave out.
        if (!IsDefinedByPreset(ThemeTokenKeys.SurfaceFooter))
        {
            SetDerived(ThemeTokenKeys.SurfaceFooter, ColorMath.Darken(surface, isLight ? 0.047 : 0.25));
        }

        if (!IsDefinedByPreset(ThemeTokenKeys.StatusInfoSubtle))
        {
            var info = ResolveColor(ThemeTokenKeys.StatusInfo, Colors.SteelBlue);
            SetDerived(ThemeTokenKeys.StatusInfoSubtle, ColorMath.Blend(info, surface, isLight ? 0.07 : 0.14));
        }

        if (!IsDefinedByPreset(ThemeTokenKeys.OnStatusSolid))
        {
            SetDerived(ThemeTokenKeys.OnStatusSolid, ColorMath.ReadableOn(ResolveColor(ThemeTokenKeys.StatusInfo, Colors.SteelBlue)));
        }

        if (!IsDefinedByPreset(ThemeTokenKeys.FocusStroke))
        {
            SetDerived(ThemeTokenKeys.FocusStroke, onSurface);
        }

        // Windows raises UserPreferenceChanged often; skip the update when nothing changed, and
        // otherwise swap the whole dictionary (one change notification instead of one per key).
        if (next.Count == _derivedTokens.Count && next.All(kv => _derivedTokens[kv.Key] is Color c && c == kv.Value))
        {
            return;
        }

        var replacement = new ResourceDictionary();
        foreach (var (key, color) in next)
        {
            replacement[key] = color;
        }

        var index = _themeDict.MergedDictionaries.IndexOf(_derivedTokens);
        if (index >= 0)
        {
            _themeDict.MergedDictionaries[index] = replacement;
        }

        _derivedTokens = replacement;
    }

    private bool IsDefinedByPreset(string key) =>
        (_activePresetDict?.Contains(key) ?? false) || _runtimeOverrides.Contains(key);

    private Color ResolveColor(string key, Color fallback)
    {
        if (_runtimeOverrides[key] is Color o) return o;
        if (_activePresetDict?[key] is Color p) return p;
        return _themeDict?[key] is Color t ? t : fallback;
    }

    private void SyncBrushColors()
    {
        if (_themeDict is null) return;

        foreach (var (brushKey, colorKey) in BrushColorMappings)
        {
            // v1 aliases are skipped when the compatibility layer is turned off.
            if (!_options.IncludeLegacyCompatibility && !brushKey.StartsWith("FDBrush", StringComparison.Ordinal))
                continue;

            // Resolves through MergedDictionaries last-to-first:
            // overrides → derived → preset → … → _Semantics.
            if (_themeDict[colorKey] is not Color resolvedColor)
                continue;

            if (_themeDict[brushKey] is SolidColorBrush brush && !brush.IsFrozen)
            {
                brush.Color = resolvedColor;
            }
            else
            {
                // BAML-loaded brushes are frozen. A direct entry in _themeDict shadows the
                // frozen original; DynamicResource holders re-resolve to the new instance.
                _themeDict[brushKey] = new SolidColorBrush(resolvedColor);
            }
        }
    }

    private static void RemoveLegacyCompatibility(ResourceDictionary themeDict)
    {
        for (var i = themeDict.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            if (themeDict.MergedDictionaries[i].Source is { } uri &&
                uri.OriginalString.Contains("Legacy/v1-compat.xaml", StringComparison.OrdinalIgnoreCase))
            {
                themeDict.MergedDictionaries.RemoveAt(i);
            }
        }
    }

    private static ResourceDictionary? FindExistingThemeDict(ResourceDictionary target)
    {
        foreach (var dict in target.MergedDictionaries)
        {
            if (dict.Source is { } uri && uri.OriginalString.Contains(ThemeEntryFileName, StringComparison.OrdinalIgnoreCase))
            {
                return dict;
            }
        }

        return null;
    }

    private static Uri GetBuiltInPresetUri(MessageBoxTheme preset) => preset switch
    {
        MessageBoxTheme.Dark => DarkPresetUri,
        _ => LightPresetUri
    };

    private void EnsureLoaded()
    {
        if (!_isLoaded)
        {
            EnsureThemeLoaded();
        }
    }

    private static void VerifyUIThread()
    {
        if (Application.Current?.Dispatcher is { } dispatcher &&
            !dispatcher.CheckAccess())
        {
            throw new InvalidOperationException(
                "FluentDialogThemeService must be called from the UI thread. " +
                "Use Dispatcher.Invoke() to marshal the call.");
        }
    }
}
