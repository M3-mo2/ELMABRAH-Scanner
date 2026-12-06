using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Elmabrah.Core;

namespace Elmabrah.App.Services;

/// <summary>
/// Wraps <see cref="EnhancementPipeline"/> and opens source files as read-only streams.
/// </summary>
public sealed class ProcessingService : IProcessingService
{
    private readonly EnhancementPipeline _pipeline;
    private readonly RadiographAnalyzer _analyzer;
    private readonly MagickStatisticsReader _statistics;

    /// <summary>Initializes a new instance of the <see cref="ProcessingService"/> class.</summary>
    public ProcessingService()
        : this(new EnhancementPipeline())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ProcessingService"/> class.</summary>
    /// <param name="pipeline">The pipeline to wrap.</param>
    public ProcessingService(EnhancementPipeline pipeline)
    {
        _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        _analyzer = new RadiographAnalyzer();
        _statistics = new MagickStatisticsReader();
    }

    /// <inheritdoc />
    public Task<EnhancedImage> ProcessAsync(
        string path,
        EnhancementKind? choice,
        IProgress<ProcessingStage>? progress,
        CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A source path is required.", nameof(path));
        }

        return ProcessFileAsync(path, choice, progress, token);
    }

    /// <inheritdoc />
    public Task<Recommendation> AnalyzeAsync(string path, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A source path is required.", nameof(path));
        }

        return Task.Run(
            () =>
            {
                token.ThrowIfCancellationRequested();
                using (var image = new global::ImageMagick.MagickImage(path))
                {
                    token.ThrowIfCancellationRequested();
                    var stats = _statistics.Read(image);
                    return _analyzer.Recommend(stats);
                }
            },
            token);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProcessedImage>> ProcessManyAsync(
        IReadOnlyList<string> paths,
        EnhancementKind? choice,
        IProgress<ProcessingProgress>? progress,
        CancellationToken token)
    {
        if (paths is null)
        {
            throw new ArgumentNullException(nameof(paths));
        }

        var results = new List<ProcessedImage>(paths.Count);
        var completed = 0;

        try
        {
            foreach (var path in paths)
            {
                token.ThrowIfCancellationRequested();
                var currentPath = path;
                var stageProgress = new Progress<ProcessingStage>(
                    stage => progress?.Report(
                        new ProcessingProgress(completed, paths.Count, stage, currentPath)));

                var enhanced = await ProcessFileAsync(path, choice, stageProgress, token).ConfigureAwait(false);
                results.Add(new ProcessedImage(path, enhanced));
                completed++;
                progress?.Report(
                    new ProcessingProgress(completed, paths.Count, ProcessingStage.Writing, path));
            }

            return results;
        }
        catch
        {
            foreach (var result in results)
            {
                result.Image.Dispose();
            }

            throw;
        }
    }

    private async Task<EnhancedImage> ProcessFileAsync(
        string path,
        EnhancementKind? choice,
        IProgress<ProcessingStage>? progress,
        CancellationToken token)
    {
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
        {
            return await _pipeline.ProcessAsync(stream, choice, progress, token).ConfigureAwait(false);
        }
    }
}
