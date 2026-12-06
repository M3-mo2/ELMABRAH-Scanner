using System.Windows.Controls;

namespace Elmabrah.App.Views.Workspace;

/// <summary>
/// Placeholder workspace view. The top bar is present and wired to empty commands; T3 fills the
/// rest of the surface.
/// </summary>
public partial class WorkspaceView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="WorkspaceView"/> class.</summary>
    public WorkspaceView()
    {
        InitializeComponent();
    }
}
