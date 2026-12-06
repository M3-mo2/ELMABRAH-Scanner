using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using Elmabrah.App.Services;
using Elmabrah.App.Strings;
using Elmabrah.Core;

namespace Elmabrah.App.ViewModels;

/// <summary>
/// Drives the first-run story: Welcome, then FirstScan, then Result.
/// </summary>
public sealed class OnboardingViewModel : ViewModelBase
{
    private readonly IAppSettings _settings;
    private readonly IDialogService _dialogs;
    private readonly IProcessingService _processing;
    private readonly INavigationService _navigation;
    private readonly IToastService _toast;
    private readonly WorkspaceViewModel _workspace;

    private int _stepIndex;
    private string _stageText = Ar.ProcessingImage;
    private ImageSource? _originalImage;
    private ImageSource? _enhancedImage;
    private CancellationTokenSource? _cancellation;

    /// <summary>Initializes a new instance of the <see cref="OnboardingViewModel"/> class.</summary>
    /// <param name="settings">The persisted application settings.</param>
    /// <param name="dialogs">The dialog service.</param>
    /// <param name="processing">The processing service.</param>
    /// <param name="navigation">The navigation service.</param>
    /// <param name="toast">The toast service.</param>
    /// <param name="workspace">The workspace page shown when the story completes.</param>
    public OnboardingViewModel(
        IAppSettings settings,
        IDialogService dialogs,
        IProcessingService processing,
        INavigationService navigation,
        IToastService toast,
        WorkspaceViewModel workspace)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _processing = processing ?? throw new ArgumentNullException(nameof(processing));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _toast = toast ?? throw new ArgumentNullException(nameof(toast));
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));

        Title = Ar.AppName;

        ContinueCommand = new RelayCommand(Continue, () => StepIndex == 0);
        ChooseImageCommand = new AsyncRelayCommand(ChooseImageAsync, CanChooseImage);
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
        FinishCommand = new RelayCommand(Finish, () => StepIndex == 2);
    }

    /// <summary>Gets the zero-based onboarding step: welcome, first scan, result.</summary>
    public int StepIndex
    {
        get => _stepIndex;
        private set
        {
            if (SetProperty(ref _stepIndex, value))
            {
                OnPropertyChanged(nameof(StepKey));
                NotifyCommands();
            }
        }
    }

    /// <summary>Gets a stable key used by the shell to select the matching step view.</summary>
    public string StepKey =>
        StepIndex == 1 ? "FirstScan" :
        StepIndex == 2 ? "Result" :
        "Welcome";

    /// <summary>Gets the processing message shown by the staged overlay.</summary>
    public string StageText
    {
        get => _stageText;
        private set => SetProperty(ref _stageText, value);
    }

    /// <summary>Gets the original radiograph shown by the result step.</summary>
    public ImageSource? OriginalImage
    {
        get => _originalImage;
        private set => SetProperty(ref _originalImage, value);
    }

    /// <summary>Gets the enhanced radiograph shown by the result step.</summary>
    public ImageSource? EnhancedImage
    {
        get => _enhancedImage;
        private set => SetProperty(ref _enhancedImage, value);
    }

    /// <summary>Gets the command that advances from the welcome step.</summary>
    public IRelayCommand ContinueCommand { get; }

    /// <summary>Gets the command that chooses and processes the first image.</summary>
    public IAsyncRelayCommand ChooseImageCommand { get; }

    /// <summary>Gets the command that cancels the running processing operation.</summary>
    public IRelayCommand CancelCommand { get; }

    /// <summary>Gets the command that completes onboarding and opens the workspace.</summary>
    public IRelayCommand FinishCommand { get; }

    private void Continue()
    {
        SetStep(1);
    }

    private bool CanChooseImage()
    {
        return !IsBusy && StepIndex == 1;
    }

    private async Task ChooseImageAsync()
    {
        var files = _dialogs.OpenImages();
        if (files.Count == 0)
        {
            return;
        }

        await ProcessFileAsync(files[0]).ConfigureAwait(true);
    }

    private async Task ProcessFileAsync(string path)
    {
        SetBusy(true);
        StageText = Ar.ProcessingImage;

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        try
        {
            var progress = new Progress<ProcessingStage>(stage => StageText = MapStage(stage));
            var enhanced = await _processing
                .ProcessAsync(path, null, progress, cancellation.Token)
                .ConfigureAwait(true);

            try
            {
                var original = LoadFromFile(path);
                var result = LoadFromBytes(enhanced.Png) ?? LoadFromBytes(enhanced.Jpeg);
                if (result == null)
                {
                    _toast.Show(Ar.ProcessingFailed);
                    return;
                }

                OriginalImage = original;
                EnhancedImage = result;
                SetStep(2);
            }
            finally
            {
                enhanced.Dispose();
            }
        }
        catch (OperationCanceledException)
        {
            _toast.Show(Ar.ProcessingCancelled);
        }
        catch (Exception)
        {
            _toast.Show(Ar.ProcessingFailed);
        }
        finally
        {
            _cancellation = null;
            cancellation.Dispose();
            StageText = Ar.ProcessingImage;
            SetBusy(false);
        }
    }

    private void Cancel()
    {
        _cancellation?.Cancel();
    }

    private void Finish()
    {
        if (StepIndex != 2)
        {
            return;
        }

        _settings.OnboardingCompleted = true;
        try
        {
            _settings.Save();
        }
        catch (Exception)
        {
            _toast.Show(Ar.SettingsSaveFailed);
        }

        _navigation.GoTo(_workspace);
    }

    private void SetStep(int step)
    {
        StepIndex = step;
    }

    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        NotifyCommands();
    }

    private void NotifyCommands()
    {
        ContinueCommand.NotifyCanExecuteChanged();
        ChooseImageCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
        FinishCommand.NotifyCanExecuteChanged();
    }

    private static string MapStage(ProcessingStage stage)
    {
        switch (stage)
        {
            case ProcessingStage.Enhancing:
                return Ar.ProcessingEnhance;
            case ProcessingStage.Encoding:
            case ProcessingStage.Writing:
                return Ar.ProcessingPrepare;
            default:
                return Ar.ProcessingImage;
        }
    }

    private static ImageSource? LoadFromFile(string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static ImageSource? LoadFromBytes(byte[] bytes)
    {
        try
        {
            using (var stream = new MemoryStream(bytes))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }
}
