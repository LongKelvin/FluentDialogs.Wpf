using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using FluentDialogs.Enums;
using FluentDialogs.Models;

namespace FluentDialogs.ViewModels;

/// <summary>
/// ViewModel for a message box button.
/// </summary>
public sealed class MessageBoxButtonViewModel : INotifyPropertyChanged
{
    private readonly MessageBoxButtonDefinition _definition;
    private bool _isEnabled = true;
    private bool _isBusy;
    private bool _commandCanExecute = true;
    private bool _detached;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageBoxButtonViewModel"/> class.
    /// </summary>
    /// <param name="definition">The button definition.</param>
    /// <param name="clickCommand">The command to execute when the button is clicked.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> or <paramref name="clickCommand"/> is null.</exception>
    public MessageBoxButtonViewModel(MessageBoxButtonDefinition definition, ICommand clickCommand)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        ClickCommand = clickCommand ?? throw new ArgumentNullException(nameof(clickCommand));

        if (_definition.Command is { } command)
        {
            _commandCanExecute = command.CanExecute(_definition.CommandParameter);
            command.CanExecuteChanged += OnCommandCanExecuteChanged;
        }
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the text displayed on the button.
    /// </summary>
    public string Text => _definition.Text;

    /// <summary>
    /// Gets the visual style of the button.
    /// </summary>
    public ButtonStyle Style => _definition.Style;

    /// <summary>
    /// Gets a value indicating whether this button is the default button.
    /// </summary>
    public bool IsDefault => _definition.IsDefault;

    /// <summary>
    /// Gets a value indicating whether this button is the cancel button.
    /// </summary>
    public bool IsCancel => _definition.IsCancel;

    /// <summary>
    /// Gets the result value returned when this button is clicked.
    /// </summary>
    public MessageBoxResult Result => _definition.Result;

    /// <summary>
    /// Gets the definition this button was created from.
    /// </summary>
    public MessageBoxButtonDefinition Definition => _definition;

    /// <summary>
    /// Gets or sets a value indicating whether the button can be clicked.
    /// </summary>
    /// <remarks>
    /// The getter also reports <c>false</c> while the button's <see cref="MessageBoxButtonDefinition.Command"/>
    /// cannot execute, and while a close guard is running. The setter controls only the dialog's own
    /// state (accept buttons are disabled while a license has not been scrolled to the end).
    /// </remarks>
    public bool IsEnabled
    {
        get => _isEnabled && _commandCanExecute && !_isBusy;
        set
        {
            if (_isEnabled != value)
            {
                _isEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the button's command can execute
    /// (always <c>true</c> when the button has no command).
    /// </summary>
    internal bool CommandCanExecute => _commandCanExecute;

    /// <summary>
    /// Gets or sets whether a close guard is running, which disables every button.
    /// </summary>
    internal bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (_isBusy != value)
            {
                _isBusy = value;
                OnPropertyChanged(nameof(IsEnabled));
            }
        }
    }

    /// <summary>
    /// Re-reads <see cref="ICommand.CanExecute"/> for the button's command.
    /// </summary>
    internal void RefreshCanExecute()
    {
        if (_detached || _definition.Command is not { } command)
        {
            return;
        }

        var canExecute = command.CanExecute(_definition.CommandParameter);
        if (_commandCanExecute != canExecute)
        {
            _commandCanExecute = canExecute;
            OnPropertyChanged(nameof(IsEnabled));
        }
    }

    /// <summary>
    /// Stops listening to the command, so a long-lived command does not keep the dialog alive.
    /// </summary>
    internal void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        if (_definition.Command is { } command)
        {
            command.CanExecuteChanged -= OnCommandCanExecuteChanged;
        }
    }

    private void OnCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            RefreshCanExecute();
        }
        else
        {
            dispatcher.BeginInvoke(RefreshCanExecute);
        }
    }

    /// <summary>
    /// Gets the command to execute when the button is clicked.
    /// </summary>
    public ICommand ClickCommand { get; }

    /// <summary>
    /// Gets the custom command defined in the button definition.
    /// </summary>
    internal ICommand? CustomCommand => _definition.Command;

    /// <summary>
    /// Gets the parameter to pass to the custom command.
    /// </summary>
    internal object? CustomCommandParameter => _definition.CommandParameter;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
