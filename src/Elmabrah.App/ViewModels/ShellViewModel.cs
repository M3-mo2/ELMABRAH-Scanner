using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Elmabrah.App.Services;

namespace Elmabrah.App.ViewModels;

/// <summary>
/// Hosts the page currently selected by the navigation service and exposes the toast.
/// </summary>
public sealed class ShellViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private ViewModelBase? _currentPage;

    /// <summary>Initializes a new instance of the <see cref="ShellViewModel"/> class.</summary>
    /// <param name="navigation">The navigation service.</param>
    /// <param name="toast">The toast service.</param>
    public ShellViewModel(INavigationService navigation, IToastService toast)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        ToastService = toast ?? throw new ArgumentNullException(nameof(toast));

        _currentPage = _navigation.Current;
        _navigation.CurrentChanged += OnCurrentChanged;
    }

    /// <summary>Gets the page currently shown by the shell.</summary>
    public ViewModelBase? CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    /// <summary>Gets the toast service bound by the shell overlay.</summary>
    public IToastService ToastService { get; }

    private void OnCurrentChanged(object? sender, EventArgs e)
    {
        CurrentPage = _navigation.Current;
    }
}
