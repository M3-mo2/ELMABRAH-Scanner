using System;
using System.Windows.Input;

namespace Elmabrah.App.Services;

/// <summary>
/// Shows a transient message at the bottom edge of the shell, optionally with one action.
/// </summary>
public interface IToastService
{
    /// <summary>Gets the message currently shown, if any.</summary>
    string? Message { get; }

    /// <summary>Gets a value indicating whether a toast is currently visible.</summary>
    bool IsVisible { get; }

    /// <summary>Gets the optional action label shown next to the message.</summary>
    string? ActionLabel { get; }

    /// <summary>Gets a value indicating whether the current toast offers an action.</summary>
    bool HasAction { get; }

    /// <summary>Gets the command invoked when the toast action is chosen.</summary>
    ICommand ActionCommand { get; }

    /// <summary>Shows the supplied message for a short time.</summary>
    /// <param name="message">The formal Arabic message.</param>
    void Show(string message);

    /// <summary>Shows the supplied message with one optional action.</summary>
    /// <param name="message">The formal Arabic message.</param>
    /// <param name="actionLabel">The action label, or <c>null</c> for no action.</param>
    /// <param name="action">The action to invoke, or <c>null</c> for no action.</param>
    void Show(string message, string? actionLabel, Action? action);
}
