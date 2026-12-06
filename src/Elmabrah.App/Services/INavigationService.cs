using System;
using Elmabrah.App.ViewModels;

namespace Elmabrah.App.Services;

/// <summary>
/// Owns the application page stack and notifies the shell when the current page changes.
/// </summary>
public interface INavigationService
{
    /// <summary>Gets the page currently shown by the shell.</summary>
    ViewModelBase? Current { get; }

    /// <summary>Gets a value indicating whether a previous page can be shown.</summary>
    bool CanGoBack { get; }

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    event EventHandler? CurrentChanged;

    /// <summary>Shows the supplied page and pushes the current page onto the back stack.</summary>
    /// <param name="viewModel">The page to show.</param>
    void GoTo(ViewModelBase viewModel);

    /// <summary>Shows the previous page when one is available.</summary>
    void GoBack();
}
