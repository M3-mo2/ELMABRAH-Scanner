namespace Elmabrah.App.Services;

/// <summary>
/// Shows a transient message at the bottom edge of the shell.
/// </summary>
public interface IToastService
{
    /// <summary>Gets the message currently shown, if any.</summary>
    string? Message { get; }

    /// <summary>Gets a value indicating whether a toast is currently visible.</summary>
    bool IsVisible { get; }

    /// <summary>Shows the supplied message for a short time.</summary>
    /// <param name="message">The formal Arabic message.</param>
    void Show(string message);
}
