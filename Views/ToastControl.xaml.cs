using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using FluentDialogs.Enums;
using FluentDialogs.Models;

namespace FluentDialogs.Views;

/// <summary>
/// Individual toast notification control.
/// </summary>
public partial class ToastControl : UserControl
{
    private readonly ToastOptions _options;
    private readonly bool _slideFromTop;
    private Storyboard? _countdown;
    private bool _isClosing;

    /// <summary>
    /// Occurs when the toast has finished closing and can be removed.
    /// </summary>
    public event EventHandler? Closing;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToastControl"/> class.
    /// </summary>
    public ToastControl(ToastOptions options)
        : this(options, slideFromTop: true)
    {
    }

    internal ToastControl(ToastOptions options, bool slideFromTop)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _slideFromTop = slideFromTop;
        InitializeComponent();
        Initialize();
        Loaded += OnLoaded;
    }

    /// <summary>
    /// Gets the options this toast was created with.
    /// </summary>
    public ToastOptions Options => _options;

    /// <summary>
    /// Gets a value indicating whether the toast is closing or closed.
    /// </summary>
    public bool IsClosing => _isClosing;

    private void Initialize()
    {
        MessageText.Text = _options.Message;

        if (!string.IsNullOrEmpty(_options.Title))
        {
            TitleText.Text = _options.Title;
            TitleText.Visibility = Visibility.Visible;
        }

        Icon.Icon = _options.Type switch
        {
            ToastType.Success => MessageBoxIcon.Success,
            ToastType.Warning => MessageBoxIcon.Warning,
            ToastType.Error => MessageBoxIcon.Error,
            _ => MessageBoxIcon.Info
        };

        if (!string.IsNullOrEmpty(_options.ActionText) && _options.OnAction != null)
        {
            ActionButton.Content = _options.ActionText;
            ActionButton.Visibility = Visibility.Visible;
        }

        CloseButton.ToolTip = DialogStrings.Default.Dismiss;
        AutomationProperties.SetName(CloseButton, DialogStrings.Default.Dismiss);
        AutomationProperties.SetName(this, string.IsNullOrEmpty(_options.Title) ? _options.Message : $"{_options.Title}. {_options.Message}");

        if (_options.IsClickToClose || _options.OnClick != null)
        {
            Cursor = Cursors.Hand;
            MouseLeftButtonUp += OnToastClicked;
        }

        if (_options.PauseOnHover)
        {
            MouseEnter += (_, _) => _countdown?.Pause(this);
            MouseLeave += (_, _) => _countdown?.Resume(this);
        }

        Opacity = 0;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        PlayEnterAnimation();
        StartCountdown();
        AnnounceToScreenReaders();
    }

    private void PlayEnterAnimation()
    {
        if (!MessageBoxWindow.AnimationsEnabled)
        {
            Opacity = 1;
            return;
        }

        var ease = new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 5 };
        var duration = TimeSpan.FromMilliseconds(300);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        SlideTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(_slideFromTop ? -16 : 16, 0, duration) { EasingFunction = ease });
    }

    private void StartCountdown()
    {
        if (_options.Duration <= TimeSpan.Zero)
        {
            return;
        }

        if (_options.ShowCountdown)
        {
            CountdownBar.Visibility = Visibility.Visible;
        }

        // Animate a render transform, not ProgressBar.Value: no layout pass per frame.
        var drain = new DoubleAnimation(1, 0, new Duration(_options.Duration));
        Storyboard.SetTarget(drain, CountdownBar);
        Storyboard.SetTargetProperty(drain, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));

        _countdown = new Storyboard();
        Timeline.SetDesiredFrameRate(_countdown, MessageBoxWindow.CountdownFrameRate);
        _countdown.Children.Add(drain);
        _countdown.Completed += (_, _) => Close();
        _countdown.Begin(this, isControllable: true);

        if (_options.PauseOnHover && IsMouseOver)
        {
            _countdown.Pause(this);
        }
    }

    private void AnnounceToScreenReaders()
    {
        try
        {
            var peer = UIElementAutomationPeer.FromElement(MessageText) ?? UIElementAutomationPeer.CreatePeerForElement(MessageText);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[FluentDialogs] Toast announcement failed: {ex.Message}");
        }
    }

    private void OnToastClicked(object sender, MouseButtonEventArgs e)
    {
        if (_isClosing)
        {
            return;
        }

        SafeInvoke(_options.OnClick);
        if (_options.IsClickToClose)
        {
            Close();
        }
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (_isClosing)
        {
            return;
        }

        SafeInvoke(_options.OnAction);
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        Close();
    }

    /// <summary>
    /// Closes the toast with an exit animation. Safe to call more than once.
    /// </summary>
    public void Close()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _countdown?.Stop(this);
        IsHitTestVisible = false;

        if (!MessageBoxWindow.AnimationsEnabled || !IsLoaded)
        {
            Complete();
            return;
        }

        // Fade and slide out, then collapse the height so the stack closes the gap smoothly.
        var fadeDuration = TimeSpan.FromMilliseconds(167);
        var fade = new DoubleAnimation(0, fadeDuration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        fade.Completed += (_, _) =>
        {
            var collapse = new DoubleAnimation(ActualHeight, 0, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            collapse.Completed += (_, _) => Complete();
            BeginAnimation(HeightProperty, collapse);
        };

        BeginAnimation(OpacityProperty, fade);
        SlideTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 24, fadeDuration));
    }

    private void Complete()
    {
        SafeInvoke(_options.OnClose);
        Closing?.Invoke(this, EventArgs.Empty);
    }

    private void SafeInvoke(Action? action)
    {
        if (action == null)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception ex)
        {
            // A failing callback must not leave the toast stuck on screen, but the error must
            // still reach the app: rethrow it on the dispatcher so DispatcherUnhandledException sees it.
            Debug.WriteLine($"[FluentDialogs] Toast callback threw: {ex}");
            var captured = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
            Dispatcher.BeginInvoke(captured.Throw);
        }
    }
}
