using System.Collections.Generic;

namespace Elmabrah.App.Services;

/// <summary>
/// Wraps the Win32 file dialogs and confirmation prompts behind an injectable contract.
/// </summary>
public interface IDialogService
{
    /// <summary>Opens a multi-select image dialog and returns the chosen paths.</summary>
    /// <returns>The chosen paths, or an empty list when the dialog is cancelled.</returns>
    IReadOnlyList<string> OpenImages();

    /// <summary>Opens a save dialog for an enhanced image.</summary>
    /// <param name="suggestedFileName">The optional suggested file name.</param>
    /// <returns>The chosen path, or <c>null</c> when the dialog is cancelled.</returns>
    string? SaveEnhanced(string? suggestedFileName = null);

    /// <summary>Shows a yes/no confirmation.</summary>
    /// <param name="message">The question shown to the user.</param>
    /// <param name="title">The dialog title.</param>
    /// <returns><c>true</c> when the user chooses yes.</returns>
    bool Confirm(string message, string title);

    /// <summary>Opens a folder picker.</summary>
    /// <param name="initialPath">An optional folder selected when the picker opens.</param>
    /// <returns>The chosen folder, or <c>null</c> when the dialog is cancelled.</returns>
    string? Folder(string? initialPath = null);
}
