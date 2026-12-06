using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Elmabrah.App.Services;
using Elmabrah.App.Strings;
using Elmabrah.Core;
using ImageMagick;

namespace Elmabrah.App.ViewModels;

/// <summary>The processing state of one imported image.</summary>
public enum WorkspaceStatus
{
    /// <summary>The image is imported and ready to be processed.</summary>
    Ready,

    /// <summary>The image is being processed.</summary>
    Processing,

    /// <summary>The image was processed successfully.</summary>
    Done,

    /// <summary>Processing failed for this image.</summary>
    Failed
}

/// <summary>The three viewer modes offered by the workspace.</summary>
public enum WorkspaceViewMode
{
    /// <summary>Original and enhanced side by side with a divider.</summary>
    Compare,

    /// <summary>Only the source image.</summary>
    Original,

    /// <summary>Only the enhanced result.</summary>
    Enhanced
}

/// <summary>The batch scope chosen in the processing modal.</summary>
public enum ProcessScope
{
    /// <summary>Every imported image.</summary>
    All,

    /// <summary>Only the currently selected images.</summary>
    Selected
}

/// <summary>
/// One imported image in the workspace rail. Only the thumbnail and the encoded enhanced result
/// are kept in memory; full-size originals live in a bounded cache owned by the view-model.
/// </summary>
public sealed class WorkspaceImageItem : ObservableObject
{
    private BitmapSource? _originalThumbnail;
    private BitmapSource? _resultThumbnail;
    private WorkspaceStatus _status = WorkspaceStatus.Ready;
    private EnhancementKind? _operator;
    private string? _operatorBadge;
    private byte[]? _enhancedPng;
    private string? _lastExportPath;
    private Recommendation? _recommendation;

    /// <summary>Initializes a new instance of the <see cref="WorkspaceImageItem"/> class.</summary>
    /// <param name="sourcePath">The original file path.</param>
    public WorkspaceImageItem(string sourcePath)
    {
        SourcePath = sourcePath ?? throw new ArgumentNullException(nameof(sourcePath));
        FileName = Path.GetFileName(sourcePath);
        Directory = Path.GetDirectoryName(sourcePath) ?? string.Empty;
    }

    /// <summary>Gets the original file path.</summary>
    public string SourcePath { get; }

    /// <summary>Gets the file name shown in the rail.</summary>
    public string FileName { get; }

    /// <summary>Gets the directory that contains the original file.</summary>
    public string Directory { get; }

    /// <summary>Gets the thumbnail currently shown for this image.</summary>
    public BitmapSource? Thumbnail => _resultThumbnail ?? _originalThumbnail;

    /// <summary>Gets or sets the downscaled source thumbnail.</summary>
    public BitmapSource? OriginalThumbnail
    {
        get => _originalThumbnail;
        set
        {
            if (SetProperty(ref _originalThumbnail, value))
            {
                OnPropertyChanged(nameof(Thumbnail));
                OnPropertyChanged(nameof(HasThumbnail));
            }
        }
    }

    /// <summary>Gets or sets the downscaled enhanced preview.</summary>
    public BitmapSource? ResultThumbnail
    {
        get => _resultThumbnail;
        set
        {
            if (SetProperty(ref _resultThumbnail, value))
            {
                OnPropertyChanged(nameof(Thumbnail));
                OnPropertyChanged(nameof(HasThumbnail));
            }
        }
    }

    /// <summary>Gets a value indicating whether a thumbnail is available.</summary>
    public bool HasThumbnail => Thumbnail != null;

    /// <summary>Gets or sets the processing status.</summary>
    public WorkspaceStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    /// <summary>Gets the Arabic status label shown in the rail.</summary>
    public string StatusText
    {
        get
        {
            switch (_status)
            {
                case WorkspaceStatus.Processing:
                    return Ar.StatusProcessing;
                case WorkspaceStatus.Done:
                    return Ar.StatusDone;
                case WorkspaceStatus.Failed:
                    return Ar.StatusFailed;
                default:
                    return Ar.StatusReady;
            }
        }
    }

    /// <summary>Gets or sets the operator this image was last processed with.</summary>
    public EnhancementKind? Operator
    {
        get => _operator;
        set => SetProperty(ref _operator, value);
    }

    /// <summary>Gets or sets the badge shown when the operator differs from the global choice.</summary>
    public string? OperatorBadge
    {
        get => _operatorBadge;
        set
        {
            if (SetProperty(ref _operatorBadge, value))
            {
                OnPropertyChanged(nameof(HasOperatorBadge));
            }
        }
    }

    /// <summary>Gets a value indicating whether an operator badge is shown.</summary>
    public bool HasOperatorBadge => !string.IsNullOrWhiteSpace(_operatorBadge);

    /// <summary>Gets a value indicating whether an enhanced result is available.</summary>
    public bool HasEnhanced => _enhancedPng != null && _enhancedPng.Length > 0;

    /// <summary>Gets the encoded enhanced PNG, when available.</summary>
    public byte[]? EnhancedPng => _enhancedPng;

    /// <summary>Gets or sets the last path this image was exported or shared to.</summary>
    public string? LastExportPath
    {
        get => _lastExportPath;
        set => SetProperty(ref _lastExportPath, value);
    }

    /// <summary>Gets or sets the analyser recommendation for this image.</summary>
    public Recommendation? Recommendation
    {
        get => _recommendation;
        set => SetProperty(ref _recommendation, value);
    }

    /// <summary>Stores the encoded enhanced result and notifies the bound viewer.</summary>
    /// <param name="png">The enhanced PNG bytes.</param>
    public void SetEnhanced(byte[] png)
    {
        _enhancedPng = png ?? throw new ArgumentNullException(nameof(png));
        _lastExportPath = null;
        OnPropertyChanged(nameof(EnhancedPng));
        OnPropertyChanged(nameof(HasEnhanced));
        OnPropertyChanged(nameof(LastExportPath));
    }
}

/// <summary>One operator row inside the algorithms panel.</summary>
public sealed class AlgorithmOption : ObservableObject
{
    private bool _isRecommended;
    private bool _isSelected;

    /// <summary>Initializes a new instance of the <see cref="AlgorithmOption"/> class.</summary>
    /// <param name="id">The stable operator identifier, or <c>auto</c>.</param>
    /// <param name="name">The Arabic name.</param>
    /// <param name="description">The Arabic description.</param>
    public AlgorithmOption(string id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    /// <summary>Gets the stable identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the Arabic name.</summary>
    public string Name { get; }

    /// <summary>Gets the Arabic description.</summary>
    public string Description { get; }

    /// <summary>Gets or sets a value indicating whether this operator is recommended.</summary>
    public bool IsRecommended
    {
        get => _isRecommended;
        set => SetProperty(ref _isRecommended, value);
    }

    /// <summary>Gets or sets a value indicating whether this operator is the global choice.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

/// <summary>
/// Drives the workspace: importing, the thumbnail rail, the comparison viewer, the algorithm panel,
/// processing, export and share.
/// </summary>
public sealed class WorkspaceViewModel : ViewModelBase
{
    private const int OriginalCacheLimit = 6;

    private readonly IAppSettings _settings;
    private readonly IDialogService _dialogs;
    private readonly IProcessingService _processing;
    private readonly IToastService _toast;

    private readonly object _cacheGate = new object();
    private readonly Dictionary<string, BitmapSource> _originalCache =
        new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<string> _originalOrder = new LinkedList<string>();

    private WorkspaceImageItem? _selectedItem;
    private IReadOnlyList<WorkspaceImageItem> _selectedItems = Array.Empty<WorkspaceImageItem>();
    private EnhancementKind? _globalChoice;
    private string _activeTab = "Compare";
    private WorkspaceViewMode _viewMode = WorkspaceViewMode.Compare;
    private bool _isAlgorithmsOpen;
    private string _recommendationSummary = Ar.RecommendationNoImage;
    private bool _isProcessDialogOpen;
    private ProcessScope _processScope = ProcessScope.All;
    private bool _isProcessing;
    private double _processProgress;
    private string _processStageText = Ar.ProcessingImage;
    private string _processCounterText = string.Empty;
    private string _processCurrentName = string.Empty;
    private CancellationTokenSource? _processCancellation;
    private ImageSource? _originalSource;
    private ImageSource? _enhancedSource;
    private int _viewerVersion;
    private bool _isImporting;

    /// <summary>Initializes a new instance of the <see cref="WorkspaceViewModel"/> class.</summary>
    /// <param name="settings">The persisted application settings.</param>
    /// <param name="dialogs">The dialog service.</param>
    /// <param name="processing">The processing service.</param>
    /// <param name="toast">The toast service.</param>
    public WorkspaceViewModel(
        IAppSettings settings,
        IDialogService dialogs,
        IProcessingService processing,
        IToastService toast)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _processing = processing ?? throw new ArgumentNullException(nameof(processing));
        _toast = toast ?? throw new ArgumentNullException(nameof(toast));

        Title = Ar.AppName;
        _globalChoice = EnhancementCatalog.ForId(settings.PreferredOperatorId ?? string.Empty)?.Kind;

        Images = new ObservableCollection<WorkspaceImageItem>();
        Images.CollectionChanged += OnImagesChanged;

        Algorithms = new ObservableCollection<AlgorithmOption>
        {
            new AlgorithmOption("auto", Ar.AutoAlgorithm, Ar.AutoAlgorithmDescription)
        };
        foreach (var enhancement in EnhancementCatalog.All)
        {
            Algorithms.Add(new AlgorithmOption(enhancement.Id, enhancement.ArabicName, enhancement.ArabicDescription));
        }

        UpdateAlgorithmSelection();

        ImportCommand = new AsyncRelayCommand(ImportAsync, () => !_isImporting);
        AlgorithmsCommand = new AsyncRelayCommand(OpenAlgorithmsAsync);
        ProcessCommand = new RelayCommand(OpenProcess, () => Images.Count > 0);
        CompareCommand = new RelayCommand(ShowCompare);
        ExportCommand = new AsyncRelayCommand(ExportAsync, () => Images.Count > 0);
        ShareCommand = new AsyncRelayCommand(ShareAsync, () => SelectedItem?.HasEnhanced == true);

        ShowCompareCommand = new RelayCommand(ShowCompare);
        ShowOriginalCommand = new RelayCommand(ShowOriginal);
        ShowEnhancedCommand = new RelayCommand(ShowEnhanced);

        ChooseAlgorithmCommand = new AsyncRelayCommand<string?>(ChooseAlgorithmAsync);
        CloseAlgorithmsCommand = new RelayCommand(CloseAlgorithms);

        StartProcessCommand = new AsyncRelayCommand(StartProcessAsync, () => !_isProcessing);
        CancelProcessCommand = new RelayCommand(CancelProcess);
    }

    /// <summary>Gets the imported images.</summary>
    public ObservableCollection<WorkspaceImageItem> Images { get; }

    /// <summary>Gets the algorithm rows shown by the picker.</summary>
    public ObservableCollection<AlgorithmOption> Algorithms { get; }

    /// <summary>Gets the number of imported images.</summary>
    public int ImageCount => Images.Count;

    /// <summary>Gets a value indicating whether no image has been imported.</summary>
    public bool IsEmpty => Images.Count == 0;

    /// <summary>Gets a value indicating whether at least one image has been imported.</summary>
    public bool HasImages => Images.Count > 0;

    /// <summary>Gets the number of selected images.</summary>
    public int SelectedCount => _selectedItems.Count;

    /// <summary>Gets the image shown by the viewer.</summary>
    public WorkspaceImageItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (!SetProperty(ref _selectedItem, value))
            {
                return;
            }

            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(RecommendedReason));
            ShareCommand.NotifyCanExecuteChanged();
            OriginalSource = null;
            EnhancedSource = null;
            _ = LoadViewerImagesAsync(value);

            if (IsAlgorithmsOpen && value != null)
            {
                _ = RefreshRecommendationAsync(value);
            }
        }
    }

    /// <summary>Gets the current viewer mode.</summary>
    public WorkspaceViewMode ViewMode
    {
        get => _viewMode;
        private set
        {
            if (SetProperty(ref _viewMode, value))
            {
                OnPropertyChanged(nameof(IsCompareMode));
                OnPropertyChanged(nameof(IsOriginalMode));
                OnPropertyChanged(nameof(IsEnhancedMode));
            }
        }
    }

    /// <summary>Gets a value indicating whether the comparison mode is active.</summary>
    public bool IsCompareMode => _viewMode == WorkspaceViewMode.Compare;

    /// <summary>Gets a value indicating whether the source-only mode is active.</summary>
    public bool IsOriginalMode => _viewMode == WorkspaceViewMode.Original;

    /// <summary>Gets a value indicating whether the enhanced-only mode is active.</summary>
    public bool IsEnhancedMode => _viewMode == WorkspaceViewMode.Enhanced;

    /// <summary>Gets the full-size source image shown by the viewer.</summary>
    public ImageSource? OriginalSource
    {
        get => _originalSource;
        private set
        {
            if (SetProperty(ref _originalSource, value))
            {
                OnPropertyChanged(nameof(SelectedSizeText));
            }
        }
    }

    /// <summary>Gets the pixel dimensions of the selected source, formatted for the viewer strip.</summary>
    public string SelectedSizeText
    {
        get
        {
            if (_originalSource is BitmapSource bitmap)
            {
                return bitmap.PixelWidth + " × " + bitmap.PixelHeight;
            }

            return string.Empty;
        }
    }

    /// <summary>Gets the Arabic reason for the analyser recommendation of the selected image.</summary>
    public string? RecommendedReason => SelectedItem?.Recommendation?.ArabicReason;

    /// <summary>Gets the full-size enhanced image shown by the viewer.</summary>
    public ImageSource? EnhancedSource
    {
        get => _enhancedSource;
        private set => SetProperty(ref _enhancedSource, value);
    }

    /// <summary>Gets or sets the top-bar action currently emphasised.</summary>
    public string ActiveTab
    {
        get => _activeTab;
        private set => SetProperty(ref _activeTab, value);
    }

    /// <summary>Gets a value indicating whether the algorithms panel is open.</summary>
    public bool IsAlgorithmsOpen
    {
        get => _isAlgorithmsOpen;
        private set => SetProperty(ref _isAlgorithmsOpen, value);
    }

    /// <summary>Gets the recommendation summary shown in the algorithms panel.</summary>
    public string RecommendationSummary
    {
        get => _recommendationSummary;
        private set => SetProperty(ref _recommendationSummary, value);
    }

    /// <summary>Gets a value indicating whether the processing modal is open.</summary>
    public bool IsProcessDialogOpen
    {
        get => _isProcessDialogOpen;
        private set
        {
            if (SetProperty(ref _isProcessDialogOpen, value))
            {
                OnPropertyChanged(nameof(IsProcessChooserVisible));
            }
        }
    }

    /// <summary>Gets a value indicating whether the processing modal shows its two choices.</summary>
    public bool IsProcessChooserVisible => _isProcessDialogOpen && !_isProcessing;

    /// <summary>Gets or sets a value indicating whether the batch is running.</summary>
    public bool IsProcessing
    {
        get => _isProcessing;
        private set
        {
            if (SetProperty(ref _isProcessing, value))
            {
                OnPropertyChanged(nameof(IsProcessChooserVisible));
            }
        }
    }

    /// <summary>Gets or sets the batch scope.</summary>
    public ProcessScope ProcessScope
    {
        get => _processScope;
        set
        {
            if (SetProperty(ref _processScope, value))
            {
                OnPropertyChanged(nameof(ProcessAll));
                OnPropertyChanged(nameof(ProcessSelected));
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether every image is processed.</summary>
    public bool ProcessAll
    {
        get => _processScope == ProcessScope.All;
        set
        {
            if (value)
            {
                ProcessScope = ProcessScope.All;
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether only the selection is processed.</summary>
    public bool ProcessSelected
    {
        get => _processScope == ProcessScope.Selected;
        set
        {
            if (value)
            {
                ProcessScope = ProcessScope.Selected;
            }
        }
    }

    /// <summary>Gets the label of the all-images choice.</summary>
    public string ProcessAllText => string.Format(Ar.ProcessAllFormat, Images.Count);

    /// <summary>Gets the determinate batch progress from zero to one hundred.</summary>
    public double ProcessProgress
    {
        get => _processProgress;
        private set => SetProperty(ref _processProgress, value);
    }

    /// <summary>Gets the staged processing text.</summary>
    public string ProcessStageText
    {
        get => _processStageText;
        private set => SetProperty(ref _processStageText, value);
    }

    /// <summary>Gets the batch counter text.</summary>
    public string ProcessCounterText
    {
        get => _processCounterText;
        private set => SetProperty(ref _processCounterText, value);
    }

    /// <summary>Gets the name of the image currently being processed.</summary>
    public string ProcessCurrentName
    {
        get => _processCurrentName;
        private set => SetProperty(ref _processCurrentName, value);
    }

    /// <summary>Gets the import command.</summary>
    public IAsyncRelayCommand ImportCommand { get; }

    /// <summary>Gets the algorithms command.</summary>
    public IAsyncRelayCommand AlgorithmsCommand { get; }

    /// <summary>Gets the process command.</summary>
    public IRelayCommand ProcessCommand { get; }

    /// <summary>Gets the compare command.</summary>
    public IRelayCommand CompareCommand { get; }

    /// <summary>Gets the export command.</summary>
    public IAsyncRelayCommand ExportCommand { get; }

    /// <summary>Gets the share command.</summary>
    public IAsyncRelayCommand ShareCommand { get; }

    /// <summary>Gets the command that switches to comparison mode.</summary>
    public IRelayCommand ShowCompareCommand { get; }

    /// <summary>Gets the command that shows only the source image.</summary>
    public IRelayCommand ShowOriginalCommand { get; }

    /// <summary>Gets the command that shows only the enhanced image.</summary>
    public IRelayCommand ShowEnhancedCommand { get; }

    /// <summary>
    /// Gets the command that chooses an operator by identifier. Item templates reach it through
    /// the ancestor DataContext so the algorithm cards stay presentational.
    /// </summary>
    public IAsyncRelayCommand<string?> ChooseAlgorithmCommand { get; }

    /// <summary>Gets the command that closes the algorithms panel.</summary>
    public IRelayCommand CloseAlgorithmsCommand { get; }

    /// <summary>Gets the command that starts the chosen batch.</summary>
    public IAsyncRelayCommand StartProcessCommand { get; }

    /// <summary>Gets the command that cancels or dismisses processing.</summary>
    public IRelayCommand CancelProcessCommand { get; }

    /// <summary>Updates the selected images from the rail.</summary>
    /// <param name="items">The selected cards.</param>
    public void SetSelectedItems(IEnumerable<WorkspaceImageItem> items)
    {
        var list = items?
            .Where(Images.Contains)
            .Distinct()
            .ToList() ?? new List<WorkspaceImageItem>();

        _selectedItems = list;
        OnPropertyChanged(nameof(SelectedCount));
        ShareCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Moves the viewer selection backwards or forwards with wrap-around.</summary>
    /// <param name="offset">A negative value moves back, a positive value moves forward.</param>
    public void MoveSelection(int offset)
    {
        if (Images.Count == 0)
        {
            return;
        }

        var index = SelectedItem == null ? -1 : Images.IndexOf(SelectedItem);
        index = ((index + offset) % Images.Count + Images.Count) % Images.Count;
        var item = Images[index];
        SelectedItem = item;
        _selectedItems = new[] { item };
        OnPropertyChanged(nameof(SelectedCount));
        ShareCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Imports the supplied paths, rejecting anything that is not a supported image.</summary>
    /// <param name="paths">The candidate paths, usually from a drop.</param>
    /// <returns>A task that completes when thumbnails have been prepared.</returns>
    public async Task ImportPathsAsync(IReadOnlyList<string> paths)
    {
        if (paths == null || paths.Count == 0 || _isImporting)
        {
            return;
        }

        _isImporting = true;
        ImportCommand.NotifyCanExecuteChanged();
        ActiveTab = "Import";

        var added = new List<WorkspaceImageItem>();
        try
        {
            foreach (var candidate in paths)
            {
                var path = NormalizePath(candidate);
                if (path == null)
                {
                    _toast.Show(string.Format(Ar.DroppedNotImageFormat, SafeName(candidate)));
                    continue;
                }

                if (!IsSupportedImage(path))
                {
                    _toast.Show(string.Format(Ar.DroppedNotImageFormat, Path.GetFileName(path)));
                    continue;
                }

                if (Images.Any(item => string.Equals(item.SourcePath, path, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var item = new WorkspaceImageItem(path) { Operator = _globalChoice };
                Images.Add(item);
                added.Add(item);

                try
                {
                    item.OriginalThumbnail = await Task.Run(() => ImageBitmapFactory.CreateThumbnail(path, 148)).ConfigureAwait(true);
                    item.Status = WorkspaceStatus.Ready;
                }
                catch (Exception)
                {
                    item.Status = WorkspaceStatus.Failed;
                    _toast.Show(string.Format(Ar.ImportFailedFormat, item.FileName));
                }
            }
        }
        finally
        {
            _isImporting = false;
            ImportCommand.NotifyCanExecuteChanged();
        }

        if (SelectedItem == null && added.Count > 0)
        {
            SelectedItem = added[0];
        }

        UpdateOperatorBadges();
        NotifyWorkspaceState();
    }

    private async Task ImportAsync()
    {
        var files = _dialogs.OpenImages();
        if (files.Count == 0)
        {
            return;
        }

        await ImportPathsAsync(files).ConfigureAwait(true);
    }

    private async Task OpenAlgorithmsAsync()
    {
        ActiveTab = "Algorithms";
        IsAlgorithmsOpen = true;
        UpdateAlgorithmSelection();

        if (SelectedItem == null)
        {
            RecommendationSummary = Ar.RecommendationNoImage;
            MarkRecommendation(null);
            return;
        }

        await RefreshRecommendationAsync(SelectedItem).ConfigureAwait(true);
    }

    private async Task RefreshRecommendationAsync(WorkspaceImageItem item)
    {
        RecommendationSummary = Ar.AnalyzingRecommendation;
        MarkRecommendation(null);

        try
        {
            var recommendation = item.Recommendation
                ?? await _processing.AnalyzeAsync(item.SourcePath, CancellationToken.None).ConfigureAwait(true);

            item.Recommendation = recommendation;
            if (!ReferenceEquals(SelectedItem, item))
            {
                return;
            }

            OnPropertyChanged(nameof(RecommendedReason));
            var name = EnhancementCatalog.ForKind(recommendation.Kind).ArabicName;
            RecommendationSummary = string.Format(Ar.RecommendationFormat, name, recommendation.ArabicReason);
            MarkRecommendation(recommendation.Kind);
        }
        catch (Exception)
        {
            if (ReferenceEquals(SelectedItem, item))
            {
                RecommendationSummary = Ar.RecommendationUnavailable;
                MarkRecommendation(null);
            }
        }
    }

    private async Task ChooseAlgorithmAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        EnhancementKind? choice;
        if (string.Equals(id, "auto", StringComparison.OrdinalIgnoreCase))
        {
            choice = null;
        }
        else
        {
            var enhancement = EnhancementCatalog.ForId(id!);
            if (enhancement == null)
            {
                return;
            }

            choice = enhancement.Kind;
        }

        _globalChoice = choice;
        _settings.PreferredOperatorId = choice.HasValue
            ? EnhancementCatalog.ForKind(choice.Value).Id
            : null;
        SaveSettings();

        UpdateAlgorithmSelection();
        UpdateOperatorBadges();
        IsAlgorithmsOpen = false;
        ActiveTab = "Compare";

        var targets = (_selectedItems.Count > 0 ? _selectedItems.ToList() : SelectedItem == null
            ? new List<WorkspaceImageItem>()
            : new List<WorkspaceImageItem> { SelectedItem });

        if (targets.Count == 0)
        {
            return;
        }

        foreach (var item in targets)
        {
            item.Operator = choice;
        }

        UpdateOperatorBadges();
        await RunProcessingAsync(targets).ConfigureAwait(true);
    }

    private void CloseAlgorithms()
    {
        IsAlgorithmsOpen = false;
        ActiveTab = "Compare";
    }

    private void OpenProcess()
    {
        if (Images.Count == 0)
        {
            return;
        }

        ActiveTab = "Process";
        ProcessScope = ProcessScope.All;
        ProcessProgress = 0;
        ProcessCounterText = string.Empty;
        ProcessCurrentName = string.Empty;
        ProcessStageText = Ar.ProcessingImage;
        IsProcessDialogOpen = true;
    }

    private async Task StartProcessAsync()
    {
        if (_isProcessing)
        {
            return;
        }

        IReadOnlyList<WorkspaceImageItem> targets;
        if (_processScope == ProcessScope.All)
        {
            targets = Images.ToList();
        }
        else
        {
            targets = _selectedItems.ToList();
        }

        if (targets.Count == 0)
        {
            _toast.Show(Ar.SelectionRequired);
            return;
        }

        await RunProcessingAsync(targets).ConfigureAwait(true);
    }

    private async Task RunProcessingAsync(IReadOnlyList<WorkspaceImageItem> targets)
    {
        if (_isProcessing || targets.Count == 0)
        {
            return;
        }

        _isProcessing = true;
        IsProcessDialogOpen = true;
        IsProcessing = true;
        StartProcessCommand.NotifyCanExecuteChanged();
        ActiveTab = "Process";

        ProcessProgress = 0;
        ProcessCounterText = string.Format(Ar.ProcessCounterFormat, 0, targets.Count);
        ProcessStageText = Ar.ProcessingImage;

        var cancellation = new CancellationTokenSource();
        _processCancellation = cancellation;

        var completed = 0;
        var failures = 0;
        var cancelled = false;

        try
        {
            foreach (var item in targets)
            {
                if (cancellation.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                ProcessCurrentName = item.FileName;
                item.Status = WorkspaceStatus.Processing;
                ProcessStageText = Ar.ProcessingImage;

                var progress = new Progress<ProcessingStage>(
                    stage =>
                    {
                        if (!cancellation.IsCancellationRequested)
                        {
                            ProcessStageText = MapStage(stage);
                        }
                    });

                try
                {
                    var enhanced = await _processing
                        .ProcessAsync(item.SourcePath, item.Operator, progress, cancellation.Token)
                        .ConfigureAwait(true);

                    try
                    {
                        item.SetEnhanced(enhanced.Png);
                        item.ResultThumbnail = await Task.Run(
                                () => ImageBitmapFactory.CreateThumbnailFromBytes(enhanced.Png, 148))
                            .ConfigureAwait(true);
                    }
                    finally
                    {
                        enhanced.Dispose();
                    }

                    item.Status = WorkspaceStatus.Done;
                    if (ReferenceEquals(item, SelectedItem))
                    {
                        await LoadViewerImagesAsync(item).ConfigureAwait(true);
                    }
                }
                catch (OperationCanceledException)
                {
                    item.Status = WorkspaceStatus.Ready;
                    cancelled = true;
                    break;
                }
                catch (Exception)
                {
                    item.Status = WorkspaceStatus.Failed;
                    failures++;
                    _toast.Show(string.Format(Ar.ImageProcessingFailedFormat, item.FileName));
                }

                completed++;
                ProcessProgress = targets.Count == 0 ? 0 : completed * 100.0 / targets.Count;
                ProcessCounterText = string.Format(Ar.ProcessCounterFormat, completed, targets.Count);
            }
        }
        finally
        {
            foreach (var item in targets)
            {
                if (item.Status == WorkspaceStatus.Processing)
                {
                    item.Status = WorkspaceStatus.Ready;
                }
            }

            _processCancellation = null;
            cancellation.Dispose();
            IsProcessing = false;
            IsProcessDialogOpen = false;
            StartProcessCommand.NotifyCanExecuteChanged();
            NotifyWorkspaceState();
        }

        if (cancelled)
        {
            _toast.Show(Ar.ProcessingCancelled);
        }
        else if (failures == 0)
        {
            _toast.Show(Ar.ProcessComplete);
        }
    }

    private void CancelProcess()
    {
        if (_isProcessing)
        {
            _processCancellation?.Cancel();
            return;
        }

        IsProcessDialogOpen = false;
        ActiveTab = "Compare";
    }

    private void ShowCompare()
    {
        ViewMode = WorkspaceViewMode.Compare;
        ActiveTab = "Compare";
    }

    private void ShowOriginal()
    {
        ViewMode = WorkspaceViewMode.Original;
        ActiveTab = "Compare";
    }

    private void ShowEnhanced()
    {
        ViewMode = WorkspaceViewMode.Enhanced;
        ActiveTab = "Compare";
    }

    private async Task ExportAsync()
    {
        ActiveTab = "Export";

        var enhancedItems = Images.Where(item => item.HasEnhanced).ToList();
        if (enhancedItems.Count == 0)
        {
            _toast.Show(Ar.ExportNoEnhanced);
            return;
        }

        var chosen = _dialogs.Folder(_settings.LastExportFolder);
        if (!string.IsNullOrWhiteSpace(chosen))
        {
            _settings.LastExportFolder = chosen;
            SaveSettings();
        }

        var written = new List<string>();
        foreach (var item in enhancedItems)
        {
            try
            {
                var virtualSource = string.IsNullOrWhiteSpace(chosen)
                    ? item.SourcePath
                    : Path.Combine(chosen, Path.GetFileName(item.SourcePath));

                var path = await WriteEncodedAsync(item.EnhancedPng!, virtualSource).ConfigureAwait(true);
                item.LastExportPath = path;
                written.Add(path);
            }
            catch (Exception)
            {
                _toast.Show(string.Format(Ar.ExportFailedFormat, item.FileName));
            }
        }

        if (written.Count == 0)
        {
            return;
        }

        var location = !string.IsNullOrWhiteSpace(chosen)
            ? chosen!
            : ResolveCommonDirectory(written) ?? Ar.OriginalFolders;

        var first = written[0];
        _toast.Show(
            string.Format(Ar.ExportResultFormat, written.Count, location),
            Ar.ShowInFolder,
            () => ShowInFolder(first));

        NotifyWorkspaceState();
    }

    private async Task ShareAsync()
    {
        ActiveTab = "Share";

        var item = SelectedItem;
        if (item == null || !item.HasEnhanced)
        {
            _toast.Show(Ar.ShareNeedsEnhanced);
            return;
        }

        string path;
        try
        {
            if (!string.IsNullOrWhiteSpace(item.LastExportPath) && File.Exists(item.LastExportPath))
            {
                path = item.LastExportPath!;
            }
            else
            {
                var folder = Path.Combine(Path.GetTempPath(), "Elmabrah", "Share");
                Directory.CreateDirectory(folder);
                var virtualSource = Path.Combine(folder, Path.GetFileName(item.SourcePath));
                path = await WriteEncodedAsync(item.EnhancedPng!, virtualSource).ConfigureAwait(true);
                item.LastExportPath = path;
            }

            var files = new StringCollection();
            files.Add(path);
            Clipboard.SetFileDropList(files);
        }
        catch (Exception)
        {
            _toast.Show(Ar.ShareFailed);
            return;
        }

        _toast.Show(
            string.Format(Ar.ShareResultFormat, Path.GetFileName(path)),
            Ar.ShowInFolder,
            () => ShowInFolder(path));
    }

    private Task<BitmapSource> GetOriginalAsync(string path)
    {
        lock (_cacheGate)
        {
            if (_originalCache.TryGetValue(path, out var cached))
            {
                TouchLocked(path);
                return Task.FromResult(cached);
            }
        }

        return Task.Run(
            () =>
            {
                var bitmap = ImageBitmapFactory.DecodeFile(path);
                lock (_cacheGate)
                {
                    AddToCacheLocked(path, bitmap);
                }

                return bitmap;
            });
    }

    private async Task LoadViewerImagesAsync(WorkspaceImageItem? item)
    {
        var version = Interlocked.Increment(ref _viewerVersion);

        if (item == null)
        {
            OriginalSource = null;
            EnhancedSource = null;
            return;
        }

        var png = item.EnhancedPng;
        try
        {
            var original = await GetOriginalAsync(item.SourcePath).ConfigureAwait(true);
            var enhanced = png == null
                ? null
                : await Task.Run(() => ImageBitmapFactory.DecodeEncoded(png)).ConfigureAwait(true);

            if (version != _viewerVersion)
            {
                return;
            }

            OriginalSource = original;
            EnhancedSource = enhanced;
        }
        catch (Exception)
        {
            if (version == _viewerVersion)
            {
                OriginalSource = null;
                EnhancedSource = null;
            }
        }
    }

    private void OnImagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        NotifyWorkspaceState();
    }

    private void NotifyWorkspaceState()
    {
        OnPropertyChanged(nameof(ImageCount));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasImages));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(ProcessAllText));

        ImportCommand.NotifyCanExecuteChanged();
        ProcessCommand.NotifyCanExecuteChanged();
        ExportCommand.NotifyCanExecuteChanged();
        ShareCommand.NotifyCanExecuteChanged();
        StartProcessCommand.NotifyCanExecuteChanged();
    }

    private void UpdateAlgorithmSelection()
    {
        foreach (var option in Algorithms)
        {
            option.IsSelected = string.Equals(option.Id, "auto", StringComparison.OrdinalIgnoreCase)
                ? !_globalChoice.HasValue
                : _globalChoice.HasValue && string.Equals(
                    option.Id,
                    EnhancementCatalog.ForKind(_globalChoice.Value).Id,
                    StringComparison.OrdinalIgnoreCase);
        }
    }

    private void UpdateOperatorBadges()
    {
        foreach (var item in Images)
        {
            if (item.Operator == _globalChoice)
            {
                item.OperatorBadge = null;
            }
            else if (item.Operator.HasValue)
            {
                item.OperatorBadge = EnhancementCatalog.ForKind(item.Operator.Value).ArabicName;
            }
            else
            {
                item.OperatorBadge = Ar.AutoAlgorithmShort;
            }
        }
    }

    private void MarkRecommendation(EnhancementKind? kind)
    {
        var recommendedId = kind.HasValue
            ? EnhancementCatalog.ForKind(kind.Value).Id
            : null;

        foreach (var option in Algorithms)
        {
            option.IsRecommended = recommendedId != null &&
                                   string.Equals(option.Id, recommendedId, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void SaveSettings()
    {
        try
        {
            _settings.Save();
        }
        catch (Exception)
        {
            _toast.Show(Ar.SettingsSaveFailed);
        }
    }

    private void AddToCacheLocked(string path, BitmapSource bitmap)
    {
        _originalCache[path] = bitmap;
        _originalOrder.AddLast(path);

        while (_originalOrder.Count > OriginalCacheLimit)
        {
            var oldest = _originalOrder.First;
            if (oldest == null)
            {
                break;
            }

            _originalOrder.RemoveFirst();
            _originalCache.Remove(oldest.Value);
        }
    }

    private void TouchLocked(string path)
    {
        _originalOrder.Remove(path);
        _originalOrder.AddLast(path);
    }

    private static Task<string> WriteEncodedAsync(byte[] data, string virtualSource)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        return Task.Run(
            () =>
            {
                var plan = new ExportPlan(virtualSource, ExportFormat.Png);
                for (var attempt = 0; attempt < 1024; attempt++)
                {
                    var path = plan.ResolveOutputPath(virtualSource);
                    try
                    {
                        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                        stream.Write(data, 0, data.Length);
                        return path;
                    }
                    catch (IOException) when (File.Exists(path))
                    {
                        // Another file appeared at the candidate name; resolve the next free name.
                    }
                }

                throw new IOException("No free export file name could be written.");
            });
    }

    private static void ShowInFolder(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            else if (Directory.Exists(path))
            {
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
        }
        catch (Exception)
        {
            // Opening Explorer is best effort; the file still exists on disk.
        }
    }

    private static string? ResolveCommonDirectory(IReadOnlyList<string> paths)
    {
        var directories = paths
            .Select(Path.GetDirectoryName)
            .Where(directory => !string.IsNullOrEmpty(directory))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return directories.Count == 1 ? directories[0] : null;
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

    private static string? NormalizePath(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        try
        {
            var fullPath = Path.GetFullPath(candidate);
            return File.Exists(fullPath) ? fullPath : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string SafeName(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFileName(candidate);
        }
        catch (Exception)
        {
            return candidate ?? string.Empty;
        }
    }

    private static bool IsSupportedImage(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".png":
            case ".jpg":
            case ".jpeg":
            case ".tif":
            case ".tiff":
            case ".bmp":
            case ".webp":
                return true;
            default:
                return false;
        }
    }
}

/// <summary>Decodes images with Magick.NET and produces frozen WPF bitmaps for the UI thread.</summary>
internal static class ImageBitmapFactory
{
    /// <summary>Creates a downscaled source thumbnail.</summary>
    /// <param name="path">The source file path.</param>
    /// <param name="maximum">The maximum width and height in pixels.</param>
    /// <returns>A frozen bitmap.</returns>
    public static BitmapSource CreateThumbnail(string path, uint maximum)
    {
        using var image = new MagickImage(path);
        return CreateThumbnail(image, maximum);
    }

    /// <summary>Creates a downscaled thumbnail from encoded bytes.</summary>
    /// <param name="bytes">The encoded image bytes.</param>
    /// <param name="maximum">The maximum width and height in pixels.</param>
    /// <returns>A frozen bitmap.</returns>
    public static BitmapSource CreateThumbnailFromBytes(byte[] bytes, uint maximum)
    {
        using var image = new MagickImage(bytes);
        return CreateThumbnail(image, maximum);
    }

    /// <summary>Decodes a full-size source image for the viewer.</summary>
    /// <param name="path">The source file path.</param>
    /// <returns>A frozen bitmap.</returns>
    public static BitmapSource DecodeFile(string path)
    {
        using var image = new MagickImage(path);
        image.AutoOrient();
        image.Depth = 8;
        return Decode(image.ToByteArray(MagickFormat.Png));
    }

    /// <summary>Decodes an encoded enhanced image for the viewer.</summary>
    /// <param name="bytes">The encoded image bytes.</param>
    /// <returns>A frozen bitmap.</returns>
    public static BitmapSource DecodeEncoded(byte[] bytes)
    {
        using var image = new MagickImage(bytes);
        image.Depth = 8;
        return Decode(image.ToByteArray(MagickFormat.Png));
    }

    private static BitmapSource CreateThumbnail(MagickImage image, uint maximum)
    {
        image.AutoOrient();
        if (image.Width > maximum || image.Height > maximum)
        {
            image.Thumbnail(maximum, maximum);
        }

        image.Depth = 8;
        return Decode(image.ToByteArray(MagickFormat.Png));
    }

    private static BitmapSource Decode(byte[] png)
    {
        using var stream = new MemoryStream(png);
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
