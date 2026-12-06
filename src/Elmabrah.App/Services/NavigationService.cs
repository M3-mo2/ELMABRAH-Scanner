using System;
using System.Collections.Generic;
using Elmabrah.App.ViewModels;

namespace Elmabrah.App.Services;

/// <summary>
/// A small in-memory navigation stack. Pages are plain view-models; the shell maps them to views
/// through data templates.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly Stack<ViewModelBase> _backStack = new Stack<ViewModelBase>();
    private ViewModelBase? _current;

    /// <inheritdoc />
    public ViewModelBase? Current => _current;

    /// <inheritdoc />
    public bool CanGoBack => _backStack.Count > 0;

    /// <inheritdoc />
    public event EventHandler? CurrentChanged;

    /// <inheritdoc />
    public void GoTo(ViewModelBase viewModel)
    {
        if (viewModel is null)
        {
            throw new ArgumentNullException(nameof(viewModel));
        }

        if (_current != null)
        {
            _backStack.Push(_current);
        }

        _current = viewModel;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void GoBack()
    {
        if (_current == null || _backStack.Count == 0)
        {
            return;
        }

        _current = _backStack.Pop();
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }
}
