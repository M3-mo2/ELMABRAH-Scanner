using System.Windows;
using Elmabrah.App.Services;
using Elmabrah.App.ViewModels;

namespace Elmabrah.App;

/// <summary>
/// The composition root. Builds the small service graph by hand and shows the shell.
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settings = new AppSettings();
        var dialogs = new DialogService();
        var processing = new ProcessingService();
        var navigation = new NavigationService();
        var toast = new ToastService();

        var workspace = new WorkspaceViewModel(settings, dialogs, processing, toast);
        var onboarding = new OnboardingViewModel(
            settings,
            dialogs,
            processing,
            navigation,
            toast,
            workspace);

        var shell = new ShellViewModel(navigation, toast);

        if (settings.OnboardingCompleted)
        {
            navigation.GoTo(workspace);
        }
        else
        {
            navigation.GoTo(onboarding);
        }

        var window = new MainWindow { DataContext = shell };
        MainWindow = window;
        window.Show();
    }
}
