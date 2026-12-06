using System;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Elmabrah.App.Services;

/// <summary>
/// A small observable toast that hides itself after four seconds.
/// </summary>
public sealed class ToastService : ObservableObject, IToastService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(4);

    private readonly DispatcherTimer _timer;
    private string? _message;
    private bool _isVisible;

    /// <summary>Initializes a new instance of the <see cref="ToastService"/> class.</summary>
    public ToastService()
    {
        _timer = new DispatcherTimer { Interval = Lifetime };
        _timer.Tick += OnTimerTick;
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
    public void Show(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        Message = message;
        IsVisible = true;
        _timer.Stop();
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _timer.Stop();
        IsVisible = false;
    }
}
