using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using Elmabrah.App.Strings;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Elmabrah.App.Services;

/// <summary>
/// Implements <see cref="IDialogService"/> with the Windows 7 safe dialogs:
/// <see cref="OpenFileDialog"/>, <see cref="SaveFileDialog"/>, a folder browser and a message box.
/// </summary>
public sealed class DialogService : IDialogService
{
    /// <inheritdoc />
    public IReadOnlyList<string> OpenImages()
    {
        var dialog = new OpenFileDialog
        {
            Title = Ar.OpenImageTitle,
            Filter = Ar.ImageDialogFilter,
            Multiselect = true,
            CheckFileExists = true,
            ValidateNames = true
        };

        return dialog.ShowDialog() == true
            ? (IReadOnlyList<string>)dialog.FileNames
            : Array.Empty<string>();
    }

    /// <inheritdoc />
    public string? SaveEnhanced(string? suggestedFileName = null)
    {
        var dialog = new SaveFileDialog
        {
            Title = Ar.SaveEnhancedTitle,
            Filter = Ar.SaveDialogFilter,
            DefaultExt = ".png",
            AddExtension = true,
            OverwritePrompt = true,
            ValidateNames = true
        };

        if (!string.IsNullOrWhiteSpace(suggestedFileName))
        {
            dialog.FileName = Path.GetFileName(suggestedFileName);
            var directory = Path.GetDirectoryName(suggestedFileName);
            if (!string.IsNullOrEmpty(directory))
            {
                dialog.InitialDirectory = directory;
            }
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public bool Confirm(string message, string title)
    {
        return MessageBox.Show(
                   message,
                   title,
                   MessageBoxButton.YesNo,
                   MessageBoxImage.Question,
                   MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    /// <inheritdoc />
    public string? Folder(string? initialPath = null)
    {
        using (var dialog = new Forms.FolderBrowserDialog
               {
                   Description = Ar.FolderDialogDescription,
                   ShowNewFolderButton = true
               })
        {
            if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            {
                dialog.SelectedPath = initialPath;
            }

            return dialog.ShowDialog() == Forms.DialogResult.OK
                ? dialog.SelectedPath
                : null;
        }
    }
}
