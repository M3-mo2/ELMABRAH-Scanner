using System.Windows;

namespace Elmabrah.App;

/// <summary>
/// The shell window. It contains no business logic; the view-model supplies the current page.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}
