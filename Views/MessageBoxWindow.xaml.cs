using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using FluentDialogs.ViewModels;

namespace FluentDialogs.Views;

/// <summary>
/// Code-behind for the MessageBoxWindow.
/// Handles window chrome interactions, focus, motion and event routing from the ViewModel.
/// </summary>
public partial class MessageBoxWindow : Window
{
    private static readonly Duration OpenDuration = new(TimeSpan.FromMilliseconds(250));
    private static readonly Duration CloseDuration = new(TimeSpan.FromMilliseconds(120));

    /// <summary>Frame rate for countdown lines: smooth enough for a thin bar, half the cost of 60 fps.</summary>
    internal const int CountdownFrameRate = 30;

    private bool _closeAllowed;
    private bool _isClosing;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxWindow"/> class.
    /// </summary>
    public MessageBoxWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnWindowLoaded;
        KeyDown += OnWindowKeyDown;
        PreviewKeyDown += OnWindowPreviewKeyDown;
    }

    /// <summary>
    /// Gets or sets the result of the message box dialog.
    /// </summary>
    public MessageBoxResult Result { get; set; } = MessageBoxResult.None;

    private MessageBoxViewModel? ViewModel => DataContext as MessageBoxViewModel;

    /// <summary>
    /// Gets a value indicating whether Windows client-area animations are enabled
    /// (Settings › Accessibility › Visual effects › Animation effects).
    /// </summary>
    internal static bool AnimationsEnabled => SystemParameters.ClientAreaAnimation;

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        DetailedTextScroller.ScrollChanged += OnDetailedTextScrollChanged;
        PasswordBox.PasswordChanged += OnPasswordChanged;

        if (ViewModel is { } vm)
        {
            if (vm.InputIsPassword && !string.IsNullOrEmpty(vm.InputText))
            {
                PasswordBox.Password = vm.InputText;
            }

            if (vm.IsResizable)
            {
                ResizeMode = ResizeMode.CanResize;

                // The visible card sits inside a transparent shadow margin, so the resize
                // hit area spans that margin plus a few pixels of the card edge.
                var margin = Root.Margin.Left;
                WindowChrome.SetWindowChrome(this, new WindowChrome
                {
                    CaptionHeight = 0,
                    ResizeBorderThickness = new Thickness(margin + 4),
                    GlassFrameThickness = new Thickness(0),
                    CornerRadius = new CornerRadius(0),
                    UseAeroCaptionButtons = false
                });
            }

            if (vm.HasTimeout && vm.TimeoutSeconds > 0)
            {
                // Render-transform only (no layout per frame), and 30 fps is plenty for a 2px line.
                var countdown = new DoubleAnimation(1, 0, vm.TimeoutDuration);
                Timeline.SetDesiredFrameRate(countdown, CountdownFrameRate);
                CountdownBar.RenderTransform.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, countdown);
            }
        }

        PlayOpenAnimation();
        FocusInitialElement();
        Dispatcher.BeginInvoke(WarnIfContentClipped, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Custom content wider than the body is clipped (the body scrolls only vertically, so text can wrap).
    /// Tell the developer how to size the dialog instead of failing silently.
    /// </summary>
    private void WarnIfContentClipped()
    {
        if (!System.Diagnostics.Debugger.IsAttached || ContentHost.Content is not FrameworkElement content)
        {
            return;
        }

        var available = ContentHost.ActualWidth;
        var needed = content.ActualWidth + content.Margin.Left + content.Margin.Right;
        if (available > 0 && needed > available + 0.5)
        {
            System.Diagnostics.Debugger.Log(0, "FluentDialogs",
                $"[FluentDialogs] Dialog content is {needed:F0} px wide but the body has {available:F0} px, so it is clipped. " +
                $"Set MessageBoxOptions.ContentWidth = {Math.Ceiling(needed)} instead of Width.{Environment.NewLine}");
        }
    }

    private void FocusInitialElement()
    {
        if (ViewModel is not { } vm)
        {
            return;
        }

        if (vm.HasInput)
        {
            if (vm.InputIsPassword)
            {
                PasswordBox.Focus();
            }
            else
            {
                InputTextBox.Focus();
                InputTextBox.SelectAll();
            }

            return;
        }

        if (vm.HasSelection)
        {
            SelectionList.Focus();
            return;
        }

        if (vm.HasDropdown)
        {
            DropdownBox.Focus();
            return;
        }

        // Focus the default button so Enter/Space act on it and screen readers announce it.
        Dispatcher.BeginInvoke(() =>
        {
            var defaultButton = FindButtons(ButtonsHost).FirstOrDefault(b => b.IsDefault && b.IsEnabled)
                                ?? FindButtons(ButtonsHost).FirstOrDefault(b => b.IsEnabled);
            defaultButton?.Focus();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private static IEnumerable<Button> FindButtons(DependencyObject parent)
    {
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is Button button)
            {
                yield return button;
            }

            foreach (var nested in FindButtons(child))
            {
                yield return nested;
            }
        }
    }

    private void PlayOpenAnimation()
    {
        if (!AnimationsEnabled)
        {
            return;
        }

        var ease = new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 5 };
        Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, OpenDuration) { EasingFunction = ease });
        RootScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, new DoubleAnimation(1.05, 1, OpenDuration) { EasingFunction = ease });
        RootScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(1.05, 1, OpenDuration) { EasingFunction = ease });
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MessageBoxViewModel oldViewModel)
        {
            oldViewModel.CloseRequested -= OnCloseRequested;
            oldViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (e.NewValue is MessageBoxViewModel newViewModel)
        {
            newViewModel.CloseRequested += OnCloseRequested;
            newViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private IInputElement? _focusBeforeBusy;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MessageBoxViewModel.IsBusy) || ViewModel is not { } vm || _isClosing)
        {
            return;
        }

        if (vm.IsBusy)
        {
            // Disabling the buttons drops focus; remember where it was.
            _focusBeforeBusy = Keyboard.FocusedElement;
            return;
        }

        // The guard kept the dialog open: give focus back once the buttons are enabled again.
        var target = _focusBeforeBusy;
        _focusBeforeBusy = null;
        Dispatcher.BeginInvoke(() =>
        {
            if (_isClosing)
            {
                return;
            }

            if (target is UIElement { IsEnabled: true, IsVisible: true } element && element.Focus())
            {
                return;
            }

            FocusInitialElement();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void OnCloseRequested(object? sender, MessageBoxResult result)
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;

        if (ViewModel is { } viewModel)
        {
            viewModel.StopTimeoutTimer();

            if (viewModel.InputIsPassword)
            {
                viewModel.InputText = PasswordBox.Password;
            }
        }

        Result = result;

        if (!AnimationsEnabled || !IsLoaded)
        {
            FinishClose(result);
            return;
        }

        var fade = new DoubleAnimation(0, CloseDuration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        fade.Completed += (_, _) => FinishClose(result);
        Root.BeginAnimation(OpacityProperty, fade);
        RootScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, new DoubleAnimation(0.98, CloseDuration));
        RootScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(0.98, CloseDuration));
    }

    private void FinishClose(MessageBoxResult result)
    {
        _closeAllowed = true;

        try
        {
            // DialogResult can only be set on a window shown with ShowDialog.
            DialogResult = result != MessageBoxResult.None;
        }
        catch (InvalidOperationException)
        {
            Close();
        }
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Enter clicks the default button through the access-key manager, after this event.
        // Mark it so the close guard sees CloseReason.DefaultKey rather than Button.
        if (e.Key == Key.Enter && ViewModel is { } vm)
        {
            vm.NotifyDefaultKeyPressed();
            Dispatcher.BeginInvoke(vm.ClearDefaultKeyPressed, System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !e.Handled)
        {
            e.Handled = true;
            ViewModel?.RequestCancel(Enums.CloseReason.Escape);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // DragMove throws if the mouse button was released before the call.
            }
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is { } viewModel)
        {
            viewModel.RequestCancel(Enums.CloseReason.CloseButton);
            return;
        }

        Result = MessageBoxResult.Cancel;
        FinishClose(Result);
    }

    private void OnDetailedTextScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer && ViewModel is { RequireScrollToBottom: true } viewModel)
        {
            if (scrollViewer.VerticalOffset >= scrollViewer.ScrollableHeight - 10)
            {
                viewModel.HasScrolledToBottom = true;
            }
        }
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ViewModel is { } viewModel)
        {
            viewModel.InputText = PasswordBox.Password;
        }
    }

    /// <inheritdoc/>
    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4, the system menu and Window.Close() go through the same dismiss logic as Escape.
        // The dismiss runs after this handler returns: closing the window from inside Closing
        // (by setting DialogResult) is ignored by WPF, which left the dialog open for ever.
        if (!_closeAllowed && ViewModel is { } viewModel)
        {
            e.Cancel = true;
            if (!_isClosing)
            {
                Dispatcher.BeginInvoke(() => viewModel.RequestCancel(Enums.CloseReason.External));
            }

            return;
        }

        base.OnClosing(e);
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        if (ViewModel is { } viewModel)
        {
            if (!_isClosing)
            {
                // Closed without our consent (Application.Shutdown ignores Cancel): report a dismiss.
                _isClosing = true;
                viewModel.MarkClosedExternally();
                Result = viewModel.Result;
            }

            viewModel.CloseRequested -= OnCloseRequested;
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            viewModel.StopTimeoutTimer();
            viewModel.Detach();
        }

        PreviewKeyDown -= OnWindowPreviewKeyDown;

        DetailedTextScroller.ScrollChanged -= OnDetailedTextScrollChanged;
        PasswordBox.PasswordChanged -= OnPasswordChanged;
        DataContextChanged -= OnDataContextChanged;
        Loaded -= OnWindowLoaded;
        KeyDown -= OnWindowKeyDown;
        base.OnClosed(e);
    }
}
