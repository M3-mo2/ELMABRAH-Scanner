using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Elmabrah.App.ViewModels;

namespace Elmabrah.App.Views.Workspace;

/// <summary>
/// The workspace surface. Business behaviour lives in the view-model; this file only translates
/// pointer and keyboard input into viewer operations such as zoom, pan and drag-out.
/// </summary>
public partial class WorkspaceView : UserControl
{
    private const double MinimumZoom = 0.1;
    private const double MaximumZoom = 8.0;

    private double _zoom = 1.0;
    private double _panX;
    private double _panY;
    private double _divider = 0.5;
    private bool _pendingFit = true;
    private bool _isPanning;
    private bool _isDividerDragging;
    private Point _lastMouse;
    private Point _dragStart;
    private bool _dragArmed;
    private WorkspaceImageItem? _dragItem;

    /// <summary>Initializes a new instance of the <see cref="WorkspaceView"/> class.</summary>
    public WorkspaceView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private WorkspaceViewModel? ViewModel => DataContext as WorkspaceViewModel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateViewer();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is WorkspaceViewModel oldViewModel)
        {
            oldViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (e.NewValue is WorkspaceViewModel newViewModel)
        {
            newViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        _pendingFit = true;
        UpdateViewer();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(WorkspaceViewModel.SelectedItem):
                _pendingFit = true;
                UpdateViewer();
                break;
            case nameof(WorkspaceViewModel.OriginalSource):
            case nameof(WorkspaceViewModel.EnhancedSource):
            case nameof(WorkspaceViewModel.ViewMode):
                UpdateViewer();
                break;
        }
    }

    private void OnViewerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateViewer();
    }

    private void UpdateViewer()
    {
        var viewModel = ViewModel;
        if (viewModel == null)
        {
            return;
        }

        var original = viewModel.OriginalSource as BitmapSource;
        var enhanced = viewModel.EnhancedSource as BitmapSource;
        var basis = original ?? enhanced;

        if (basis == null || viewModel.IsEmpty)
        {
            OriginalImageElement.Visibility = Visibility.Collapsed;
            EnhancedClipLayer.Visibility = Visibility.Collapsed;
            OriginalTag.Visibility = Visibility.Collapsed;
            EnhancedTag.Visibility = Visibility.Collapsed;
            DividerRectangle.Visibility = Visibility.Collapsed;
            DividerHandle.Visibility = Visibility.Collapsed;
            return;
        }

        if (_pendingFit)
        {
            FitImage(basis.PixelWidth, basis.PixelHeight);
            _pendingFit = false;
        }

        var viewportWidth = ViewerRoot.ActualWidth;
        var viewportHeight = ViewerRoot.ActualHeight;
        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        var displayWidth = basis.PixelWidth * _zoom;
        var displayHeight = basis.PixelHeight * _zoom;
        var left = (viewportWidth - displayWidth) / 2.0 + _panX;
        var top = (viewportHeight - displayHeight) / 2.0 + _panY;

        PositionImage(OriginalImageElement, left, top, displayWidth, displayHeight);
        PositionImage(EnhancedImageElement, left, top, displayWidth, displayHeight);

        EnhancedClipLayer.Width = viewportWidth;
        EnhancedClipLayer.Height = viewportHeight;

        var mode = viewModel.ViewMode;
        OriginalImageElement.Visibility = mode == WorkspaceViewMode.Enhanced
            ? Visibility.Collapsed
            : Visibility.Visible;

        EnhancedClipLayer.Visibility = mode != WorkspaceViewMode.Original && enhanced != null
            ? Visibility.Visible
            : Visibility.Collapsed;

        var isCompare = mode == WorkspaceViewMode.Compare && enhanced != null;
        if (isCompare)
        {
            var dividerX = _divider * viewportWidth;
            EnhancedClipLayer.Clip = new RectangleGeometry(
                new Rect(dividerX, 0, Math.Max(0, viewportWidth - dividerX), viewportHeight));

            DividerRectangle.Visibility = Visibility.Visible;
            DividerHandle.Visibility = Visibility.Visible;
            DividerRectangle.Height = viewportHeight;
            Canvas.SetLeft(DividerRectangle, dividerX - 1);
            Canvas.SetTop(DividerRectangle, 0);
            Canvas.SetLeft(DividerHandle, dividerX - DividerHandle.Width / 2.0);
            Canvas.SetTop(DividerHandle, (viewportHeight - DividerHandle.Height) / 2.0);
        }
        else
        {
            EnhancedClipLayer.Clip = null;
            DividerRectangle.Visibility = Visibility.Collapsed;
            DividerHandle.Visibility = Visibility.Collapsed;
        }

        OriginalTag.Visibility = mode == WorkspaceViewMode.Original || isCompare
            ? Visibility.Visible
            : Visibility.Collapsed;
        EnhancedTag.Visibility = mode == WorkspaceViewMode.Enhanced || isCompare
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static void PositionImage(FrameworkElement image, double left, double top, double width, double height)
    {
        image.Width = width;
        image.Height = height;
        Canvas.SetLeft(image, left);
        Canvas.SetTop(image, top);
    }

    private void FitImage(double imageWidth, double imageHeight)
    {
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return;
        }

        var viewportWidth = ViewerRoot.ActualWidth;
        var viewportHeight = ViewerRoot.ActualHeight;
        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        _zoom = Math.Min((viewportWidth - 8) / imageWidth, (viewportHeight - 8) / imageHeight);
        if (_zoom <= 0)
        {
            _zoom = MinimumZoom;
        }

        _panX = 0;
        _panY = 0;
    }

    private void OnFitClick(object sender, RoutedEventArgs e)
    {
        var basis = ViewModel?.OriginalSource as BitmapSource ?? ViewModel?.EnhancedSource as BitmapSource;
        if (basis == null)
        {
            return;
        }

        FitImage(basis.PixelWidth, basis.PixelHeight);
        UpdateViewer();
        e.Handled = true;
    }

    private void OnActualSizeClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel?.OriginalSource == null && ViewModel?.EnhancedSource == null)
        {
            return;
        }

        _zoom = 1.0;
        _panX = 0;
        _panY = 0;
        UpdateViewer();
        e.Handled = true;
    }

    private void OnViewerMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ViewModel == null || ViewModel.IsEmpty || IsOverButton(e.OriginalSource as DependencyObject))
        {
            return;
        }

        var basis = ViewModel.OriginalSource as BitmapSource ?? ViewModel.EnhancedSource as BitmapSource;
        if (basis == null)
        {
            return;
        }

        var position = e.GetPosition(ViewerRoot);
        var factor = e.Delta > 0 ? 1.1 : 1.0 / 1.1;
        ZoomAt(position, factor, basis.PixelWidth, basis.PixelHeight);
        e.Handled = true;
    }

    private void ZoomAt(Point position, double factor, double imageWidth, double imageHeight)
    {
        var oldZoom = _zoom;
        var newZoom = Math.Min(MaximumZoom, Math.Max(MinimumZoom, oldZoom * factor));
        if (Math.Abs(newZoom - oldZoom) < 0.0001)
        {
            return;
        }

        var viewportWidth = ViewerRoot.ActualWidth;
        var viewportHeight = ViewerRoot.ActualHeight;
        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        var centerX = viewportWidth / 2.0 + _panX;
        var centerY = viewportHeight / 2.0 + _panY;

        var imageX = (position.X - centerX) / oldZoom + imageWidth / 2.0;
        var imageY = (position.Y - centerY) / oldZoom + imageHeight / 2.0;

        _zoom = newZoom;
        _panX = position.X - (imageX - imageWidth / 2.0) * newZoom - viewportWidth / 2.0;
        _panY = position.Y - (imageY - imageHeight / 2.0) * newZoom - viewportHeight / 2.0;
        UpdateViewer();
    }

    private void OnViewerMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var viewModel = ViewModel;
        if (viewModel == null || viewModel.IsEmpty || IsOverButton(e.OriginalSource as DependencyObject))
        {
            return;
        }

        if (viewModel.OriginalSource == null && viewModel.EnhancedSource == null)
        {
            return;
        }

        var position = e.GetPosition(ViewerRoot);
        var dividerX = _divider * ViewerRoot.ActualWidth;
        if (viewModel.ViewMode == WorkspaceViewMode.Compare &&
            viewModel.EnhancedSource != null &&
            Math.Abs(position.X - dividerX) <= 14)
        {
            _isDividerDragging = true;
            ViewerRoot.CaptureMouse();
            e.Handled = true;
            return;
        }

        _isPanning = true;
        _lastMouse = position;
        ViewerRoot.CaptureMouse();
        ViewerRoot.Cursor = Cursors.SizeAll;
        e.Handled = true;
    }

    private void OnViewerMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isPanning && !_isDividerDragging)
        {
            return;
        }

        var position = e.GetPosition(ViewerRoot);
        if (_isDividerDragging)
        {
            if (ViewerRoot.ActualWidth > 0)
            {
                _divider = Math.Min(1.0, Math.Max(0.0, position.X / ViewerRoot.ActualWidth));
                UpdateViewer();
            }

            return;
        }

        _panX += position.X - _lastMouse.X;
        _panY += position.Y - _lastMouse.Y;
        _lastMouse = position;
        UpdateViewer();
    }

    private void OnViewerMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isPanning || _isDividerDragging)
        {
            _isPanning = false;
            _isDividerDragging = false;
            ViewerRoot.Cursor = Cursors.Arrow;
            if (ViewerRoot.IsMouseCaptured)
            {
                ViewerRoot.ReleaseMouseCapture();
            }

            e.Handled = true;
        }
    }

    private void OnViewerMouseLeave(object sender, MouseEventArgs e)
    {
        if (ViewerRoot.IsMouseCaptured)
        {
            return;
        }

        _isPanning = false;
        _isDividerDragging = false;
        ViewerRoot.Cursor = Cursors.Arrow;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var viewModel = ViewModel;
        if (viewModel == null || viewModel.IsAlgorithmsOpen || viewModel.IsProcessDialogOpen)
        {
            return;
        }

        if (e.Key == Key.Left)
        {
            viewModel.MoveSelection(-1);
            e.Handled = true;
        }
        else if (e.Key == Key.Right)
        {
            viewModel.MoveSelection(1);
            e.Handled = true;
        }
    }

    private void OnImageSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var viewModel = ViewModel;
        if (viewModel == null)
        {
            return;
        }

        var selected = ImageList.SelectedItems
            .OfType<WorkspaceImageItem>()
            .ToList();

        viewModel.SetSelectedItems(selected);

        if (selected.Count > 0)
        {
            ImageList.ScrollIntoView(selected[selected.Count - 1]);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (!e.Data.GetDataPresent(DataFormats.FileDrop) ||
            !(e.Data.GetData(DataFormats.FileDrop) is string[] files) ||
            files.Length == 0)
        {
            return;
        }

        var viewModel = ViewModel;
        if (viewModel == null)
        {
            return;
        }

        await viewModel.ImportPathsAsync(files);
    }

    private void OnListPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        var container = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        if (container?.DataContext is WorkspaceImageItem item)
        {
            _dragItem = item;
            _dragStart = e.GetPosition(ImageList);
            _dragArmed = true;
        }
    }

    private void OnListPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragArmed || _dragItem == null)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _dragArmed = false;
            _dragItem = null;
            return;
        }

        var position = e.GetPosition(ImageList);
        if (Math.Abs(position.X - _dragStart.X) < 6 && Math.Abs(position.Y - _dragStart.Y) < 6)
        {
            return;
        }

        var item = _dragItem;
        _dragArmed = false;
        _dragItem = null;

        var path = !string.IsNullOrWhiteSpace(item.LastExportPath) && File.Exists(item.LastExportPath)
            ? item.LastExportPath
            : item.SourcePath;

        if (!File.Exists(path))
        {
            return;
        }

        var data = new DataObject(DataFormats.FileDrop, new[] { path });
        DragDrop.DoDragDrop(ImageList, data, DragDropEffects.Copy);
        e.Handled = true;
    }

    private void OnListPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragArmed = false;
        _dragItem = null;
    }

    private bool IsOverButton(DependencyObject? source)
    {
        return FindAncestor<ButtonBase>(source) != null;
    }

    private static T? FindAncestor<T>(DependencyObject? current)
        where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }

            current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
