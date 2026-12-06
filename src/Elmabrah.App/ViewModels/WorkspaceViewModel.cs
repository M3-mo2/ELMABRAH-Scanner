using CommunityToolkit.Mvvm.Input;
using Elmabrah.App.Strings;

namespace Elmabrah.App.ViewModels;

/// <summary>
/// Placeholder for the workspace. T3 replaces the empty commands with real behaviour.
/// </summary>
public sealed class WorkspaceViewModel : ViewModelBase
{
    /// <summary>Initializes a new instance of the <see cref="WorkspaceViewModel"/> class.</summary>
    public WorkspaceViewModel()
    {
        Title = Ar.AppName;

        ImportCommand = new RelayCommand(() => { });
        AlgorithmsCommand = new RelayCommand(() => { });
        ProcessCommand = new RelayCommand(() => { });
        CompareCommand = new RelayCommand(() => { });
        ExportCommand = new RelayCommand(() => { });
        ShareCommand = new RelayCommand(() => { });
    }

    /// <summary>Gets the import command. Wire-up belongs to T3.</summary>
    public IRelayCommand ImportCommand { get; }

    /// <summary>Gets the algorithms command. Wire-up belongs to T3.</summary>
    public IRelayCommand AlgorithmsCommand { get; }

    /// <summary>Gets the process command. Wire-up belongs to T3.</summary>
    public IRelayCommand ProcessCommand { get; }

    /// <summary>Gets the compare command. Wire-up belongs to T3.</summary>
    public IRelayCommand CompareCommand { get; }

    /// <summary>Gets the export command. Wire-up belongs to T3.</summary>
    public IRelayCommand ExportCommand { get; }

    /// <summary>Gets the share command. Wire-up belongs to T3.</summary>
    public IRelayCommand ShareCommand { get; }
}
