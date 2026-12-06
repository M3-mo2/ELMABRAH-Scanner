using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Elmabrah.App.Services;
using Elmabrah.App.Strings;
using Elmabrah.App.ViewModels;
using Elmabrah.App.Views.Onboarding;
using Elmabrah.App.Views.Workspace;
using Elmabrah.Core;
using ImageMagick;

namespace Elmabrah.Shots;

/// <summary>
/// Renders the real WPF views to PNG at 1440x900 without showing a window. The result is the
/// set of screenshots the owner reviews; no mock-up drawing is used.
/// </summary>
internal static class Program
{
    private const int ShotWidth = 1440;
    private const int ShotHeight = 900;
    private static string OutputDirectory = string.Empty;

    /// <summary>Runs every shot and returns zero only when every view rendered.</summary>
    [STAThread]
    public static int Main()
    {
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        OutputDirectory = ResolveOutputDirectory();
        Directory.CreateDirectory(OutputDirectory);

        var written = new List<string>();
        var failed = false;
        Fixtures? fixtures = null;

        try
        {
            CreateApplication();
            fixtures = new Fixtures();
            var services = new ShotServices(Path.Combine(fixtures.Directory, "settings.json"));

            RenderOnboarding(services, fixtures, written, ref failed);
            RenderWorkspace(services, fixtures, written, ref failed);
        }
        catch (Exception exception)
        {
            failed = true;
            Console.WriteLine("FAILED setup");
            Console.WriteLine(exception);
        }
        finally
        {
            fixtures?.Dispose();
        }

        foreach (var path in written)
        {
            Console.WriteLine(path);
        }

        return failed ? 1 : 0;
    }

    private static void RenderOnboarding(
        ShotServices services,
        Fixtures fixtures,
        List<string> written,
        ref bool failed)
    {
        var workspace = services.NewWorkspace();
        var onboarding = services.NewOnboarding(workspace);

        Set(onboarding, "StepIndex", 0);
        RenderShot("onboarding-welcome", new WelcomeView { DataContext = onboarding }, null, written, ref failed);

        Set(onboarding, "StepIndex", 1);
        RenderShot("onboarding-first-scan", new FirstScanView { DataContext = onboarding }, null, written, ref failed);

        Set(onboarding, "StepIndex", 2);
        Set(onboarding, "OriginalImage", fixtures.DarkBitmap);
        Set(onboarding, "EnhancedImage", fixtures.EnhancedBitmap);
        RenderShot("onboarding-result", new ResultView { DataContext = onboarding }, null, written, ref failed);
    }

    private static void RenderWorkspace(
        ShotServices services,
        Fixtures fixtures,
        List<string> written,
        ref bool failed)
    {
        var empty = services.NewWorkspace();
        Set(empty, "ActiveTab", "Compare");
        RenderShot("workspace-empty", new WorkspaceView { DataContext = empty }, null, written, ref failed);

        var compare = services.NewWorkspace();
        PopulateWorkspace(compare, fixtures, processing: false);
        Set(compare, "ActiveTab", "Compare");
        var compareView = new WorkspaceView { DataContext = compare };
        RenderShot(
            "workspace-compare",
            compareView,
            () => ForceViewer(compareView),
            written,
            ref failed);

        var algorithms = services.NewWorkspace();
        PopulateWorkspace(algorithms, fixtures, processing: false);
        Set(algorithms, "ActiveTab", "Algorithms");
        Set(algorithms, "IsAlgorithmsOpen", true);
        Set(algorithms, "RecommendationSummary", RecommendationText(fixtures.DarkRecommendation));
        SelectAlgorithm(algorithms, fixtures.DarkRecommendation.Kind);
        var algorithmsView = new WorkspaceView { DataContext = algorithms };
        RenderShot(
            "workspace-algorithms",
            algorithmsView,
            () => ForceViewer(algorithmsView),
            written,
            ref failed);

        var processing = services.NewWorkspace();
        PopulateWorkspace(processing, fixtures, processing: true);
        Set(processing, "ActiveTab", "Process");
        Set(processing, "IsProcessDialogOpen", true);
        Set(processing, "IsProcessing", true);
        Set(processing, "ProcessProgress", 50.0);
        Set(processing, "ProcessStageText", Ar.ProcessingEnhance);
        Set(processing, "ProcessCounterText", string.Format(CultureInfo.InvariantCulture, Ar.ProcessCounterFormat, 1, 2));
        Set(processing, "ProcessCurrentName", Path.GetFileName(fixtures.WashedPath));
        var processingView = new WorkspaceView { DataContext = processing };
        RenderShot(
            "workspace-processing",
            processingView,
            () => ForceViewer(processingView),
            written,
            ref failed);
    }

    private static void PopulateWorkspace(WorkspaceViewModel viewModel, Fixtures fixtures, bool processing)
    {
        var dark = new WorkspaceImageItem(fixtures.DarkPath)
        {
            Operator = fixtures.DarkRecommendation.Kind,
            Status = WorkspaceStatus.Done,
            Recommendation = fixtures.DarkRecommendation,
            OriginalThumbnail = fixtures.DarkThumbnail,
            ResultThumbnail = fixtures.EnhancedThumbnail
        };
        dark.SetEnhanced(fixtures.EnhancedPng);

        var washed = new WorkspaceImageItem(fixtures.WashedPath)
        {
            Operator = fixtures.WashedRecommendation.Kind,
            Status = processing ? WorkspaceStatus.Processing : WorkspaceStatus.Ready,
            Recommendation = fixtures.WashedRecommendation,
            OriginalThumbnail = fixtures.WashedThumbnail
        };

        viewModel.Images.Add(dark);
        viewModel.Images.Add(washed);

        Set(viewModel, "SelectedItem", dark);
        Set(viewModel, "OriginalSource", fixtures.DarkBitmap);
        Set(viewModel, "EnhancedSource", fixtures.EnhancedBitmap);
    }

    private static void SelectAlgorithm(WorkspaceViewModel viewModel, EnhancementKind kind)
    {
        var id = EnhancementCatalog.ForKind(kind).Id;
        foreach (var option in viewModel.Algorithms)
        {
            var selected = string.Equals(option.Id, id, StringComparison.OrdinalIgnoreCase);
            option.IsRecommended = selected;
            option.IsSelected = selected;
        }
    }

    private static string RecommendationText(Recommendation recommendation)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Ar.RecommendationFormat,
            EnhancementCatalog.ForKind(recommendation.Kind).ArabicName,
            recommendation.ArabicReason);
    }

    private static void RenderShot(
        string name,
        FrameworkElement view,
        Action? afterFirstLayout,
        List<string> written,
        ref bool failed)
    {
        try
        {
            var host = new Grid
            {
                Width = ShotWidth,
                Height = ShotHeight,
                Background = new SolidColorBrush(Color.FromRgb(0x07, 0x0B, 0x10)),
                FlowDirection = FlowDirection.RightToLeft,
                Language = XmlLanguage.GetLanguage("ar-SA"),
                UseLayoutRounding = true,
                SnapsToDevicePixels = true
            };
            host.Children.Add(view);

            Layout(host);
            afterFirstLayout?.Invoke();
            Layout(host);

            var bitmap = new RenderTargetBitmap(ShotWidth, ShotHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(host);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            var path = Path.Combine(OutputDirectory, name + ".png");
            using (var stream = File.Create(path))
            {
                encoder.Save(stream);
            }

            written.Add(path);
        }
        catch (Exception exception)
        {
            failed = true;
            Console.WriteLine("FAILED " + name);
            Console.WriteLine(exception);
        }
    }

    private static void Layout(FrameworkElement host)
    {
        host.Measure(new Size(ShotWidth, ShotHeight));
        host.Arrange(new Rect(0, 0, ShotWidth, ShotHeight));
        host.UpdateLayout();
    }

    private static string ResolveOutputDirectory()
    {
        var fromCurrent = FindRepositoryRoot(new DirectoryInfo(Environment.CurrentDirectory));
        if (fromCurrent != null)
        {
            return Path.Combine(fromCurrent, "shots");
        }

        var fromBinary = FindRepositoryRoot(new DirectoryInfo(AppContext.BaseDirectory));
        if (fromBinary != null)
        {
            return Path.Combine(fromBinary, "shots");
        }

        return Path.Combine(Environment.CurrentDirectory, "shots");
    }

    private static string? FindRepositoryRoot(DirectoryInfo? directory)
    {
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Elmabrah.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static void ForceViewer(WorkspaceView view)
    {
        var method = typeof(WorkspaceView).GetMethod(
            "UpdateViewer",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null)
        {
            throw new InvalidOperationException("WorkspaceView.UpdateViewer was not found.");
        }

        method.Invoke(view, null);
    }

    private static void Set(object target, string propertyName, object? value)
    {
        var property = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
        {
            throw new InvalidOperationException(
                "Property '" + propertyName + "' was not found on " + target.GetType().FullName + ".");
        }

        var setter = property.GetSetMethod(nonPublic: true);
        if (setter == null)
        {
            throw new InvalidOperationException(
                "Property '" + propertyName + "' has no setter on " + target.GetType().FullName + ".");
        }

        setter.Invoke(target, new object[] { value! });
    }

    private static void CreateApplication()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AddDictionary(application, "Colors.xaml");
        AddDictionary(application, "Typography.xaml");
        AddDictionary(application, "Icons.xaml");
        AddDictionary(application, "Controls.xaml");
        application.Resources["BoolToVisibility"] = new BooleanToVisibilityConverter();
    }

    private static void AddDictionary(Application application, string fileName)
    {
        var source = new Uri(
            "pack://application:,,,/Elmabrah.App;component/Resources/" + fileName,
            UriKind.Absolute);
        application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = source });
    }

    private sealed class ShotServices
    {
        public ShotServices(string settingsPath)
        {
            Settings = new AppSettings(settingsPath);
            Dialogs = new DialogService();
            Processing = new ProcessingService();
            Navigation = new NavigationService();
            Toast = new ToastService();
        }

        public AppSettings Settings { get; }

        public DialogService Dialogs { get; }

        public ProcessingService Processing { get; }

        public NavigationService Navigation { get; }

        public ToastService Toast { get; }

        public WorkspaceViewModel NewWorkspace()
        {
            return new WorkspaceViewModel(Settings, Dialogs, Processing, Toast);
        }

        public OnboardingViewModel NewOnboarding(WorkspaceViewModel workspace)
        {
            return new OnboardingViewModel(Settings, Dialogs, Processing, Navigation, Toast, workspace);
        }
    }

    private sealed class Fixtures : IDisposable
    {
        public Fixtures()
        {
            Directory = Path.Combine(
                Path.GetTempPath(),
                "elmabrah-shots-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(Directory);

            DarkPath = Path.Combine(Directory, "radiograph-dark.png");
            WashedPath = Path.Combine(Directory, "radiograph-washed.png");

            WriteRadiograph(DarkPath, 8, 30);
            WriteRadiograph(WashedPath, 100, 40);

            DarkRecommendation = Analyze(DarkPath);
            WashedRecommendation = Analyze(WashedPath);

            EnhancedPng = Enhance(DarkPath, DarkRecommendation.Kind);

            DarkBitmap = LoadBitmap(DarkPath, 0);
            EnhancedBitmap = LoadBitmap(EnhancedPng, 0);
            DarkThumbnail = LoadBitmap(DarkPath, 148);
            WashedThumbnail = LoadBitmap(WashedPath, 148);
            EnhancedThumbnail = LoadBitmap(EnhancedPng, 148);
        }

        public string Directory { get; }

        public string DarkPath { get; }

        public string WashedPath { get; }

        public Recommendation DarkRecommendation { get; }

        public Recommendation WashedRecommendation { get; }

        public byte[] EnhancedPng { get; }

        public BitmapSource DarkBitmap { get; }

        public BitmapSource EnhancedBitmap { get; }

        public BitmapSource DarkThumbnail { get; }

        public BitmapSource WashedThumbnail { get; }

        public BitmapSource EnhancedThumbnail { get; }

        public void Dispose()
        {
            try
            {
                if (System.IO.Directory.Exists(Directory))
                {
                    System.IO.Directory.Delete(Directory, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void WriteRadiograph(string path, int start, int span)
        {
            const int width = 900;
            const int height = 1200;

            using var image = new MagickImage(MagickColors.Black, width, height);
            image.Depth = 8;

            var values = new ushort[width * height * 3];
            for (var y = 0; y < height; y++)
            {
                var rib = (int)(10.0 * Math.Sin(y / 48.0));
                for (var x = 0; x < width; x++)
                {
                    var intensity = start + (x * span / (width - 1)) + rib;
                    if (intensity < 0)
                    {
                        intensity = 0;
                    }
                    else if (intensity > 255)
                    {
                        intensity = 255;
                    }

                    var value = (ushort)(intensity * 257);
                    var index = (y * width + x) * 3;
                    values[index] = value;
                    values[index + 1] = value;
                    values[index + 2] = value;
                }
            }

            image.GetPixels().SetPixels(values);
            image.Write(path, MagickFormat.Png);
        }

        private static Recommendation Analyze(string path)
        {
            using var image = new MagickImage(path);
            var statistics = new MagickStatisticsReader().Read(image);
            return new RadiographAnalyzer().Recommend(statistics);
        }

        private static byte[] Enhance(string path, EnhancementKind kind)
        {
            var pipeline = new EnhancementPipeline();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var enhanced = pipeline
                .ProcessAsync(stream, kind, null, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            return enhanced.Png;
        }

        private static BitmapSource LoadBitmap(string path, int decodeWidth)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            if (decodeWidth > 0)
            {
                bitmap.DecodePixelWidth = decodeWidth;
            }

            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private static BitmapSource LoadBitmap(byte[] bytes, int decodeWidth)
        {
            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            if (decodeWidth > 0)
            {
                bitmap.DecodePixelWidth = decodeWidth;
            }

            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
    }
}
