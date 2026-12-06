using System;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Elmabrah.App.Services;

/// <summary>
/// A small observable toast that hides itself after four seconds.
/// </summary>
public sealed class ToastService : ObservableObject, IToastService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(4);

    private readonly DispatcherTimer _timer;
    private readonly RelayCommand _actionCommand;
    private string? _message;
    private string? _actionLabel;
    private Action? _action;
    private bool _isVisible;

    /// <summary>Initializes a new instance of the <see cref="ToastService"/> class.</summary>
    public ToastService()
    {
        _timer = new DispatcherTimer { Interval = Lifetime };
        _timer.Tick += OnTimerTick;
        _actionCommand = new RelayCommand(InvokeAction, () => _action != null);
    }

    /// <inheritdoc />
    public string? Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    /// <inheritdoc />
    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    /// <inheritdoc />
    public string? ActionLabel
    {
        get => _actionLabel;
        private set => SetProperty(ref _actionLabel, value);
    }

    /// <inheritdoc />
    public bool HasAction => _action != null;

    /// <inheritdoc />
    public ICommand ActionCommand => _actionCommand;

    /// <inheritdoc />
    public void Show(string message)
    {
        Show(message, null, null);
    }

    /// <inheritdoc />
    public void Show(string message, string? actionLabel, Action? action)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        _action = action;
        ActionLabel = actionLabel;
        OnPropertyChanged(nameof(HasAction));
        _actionCommand.NotifyCanExecuteChanged();

        Message = message;
        IsVisible = true;
        _timer.Stop();
        _timer.Start();
    }

    private void InvokeAction()
    {
        var action = _action;
        _action = null;
        ActionLabel = null;
        OnPropertyChanged(nameof(HasAction));
        _actionCommand.NotifyCanExecuteChanged();
        IsVisible = false;
        _timer.Stop();
        action?.Invoke();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _timer.Stop();
        IsVisible = false;
        _action = null;
        ActionLabel = null;
        OnPropertyChanged(nameof(HasAction));
        _actionCommand.NotifyCanExecuteChanged();
    }
}
