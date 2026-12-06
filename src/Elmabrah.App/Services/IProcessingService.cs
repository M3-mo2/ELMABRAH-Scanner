using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Elmabrah.Core;

namespace Elmabrah.App.Services;

/// <summary>
/// The application-facing wrapper around the core enhancement pipeline.
/// </summary>
public interface IProcessingService
{
    /// <summary>Processes one image from disk.</summary>
    /// <param name="path">The source file path. The file is only read.</param>
    /// <param name="choice">The chosen operator, or <c>null</c> for automatic analysis.</param>
    /// <param name="progress">An optional stage reporter.</param>
    /// <param name="token">A token that cancels the operation.</param>
    /// <returns>The enhanced image and its encoded forms.</returns>
    Task<EnhancedImage> ProcessAsync(
        string path,
        EnhancementKind? choice,
        IProgress<ProcessingStage>? progress,
        CancellationToken token);

    /// <summary>Analyses one image from disk and returns the recommended operator.</summary>
    /// <param name="path">The source file path. The file is only read.</param>
    /// <param name="token">A token that cancels the analysis.</param>
    /// <returns>The analyser recommendation with its formal Arabic reason.</returns>
    Task<Recommendation> AnalyzeAsync(string path, CancellationToken token);

    /// <summary>Processes several images from disk, one after another.</summary>
    /// <param name="paths">The source file paths.</param>
    /// <param name="choice">The chosen operator, or <c>null</c> for automatic analysis.</param>
    /// <param name="progress">An optional count and stage reporter.</param>
    /// <param name="token">A token that cancels the operation.</param>
    /// <returns>The enhanced images in the same order as the input paths.</returns>
    Task<IReadOnlyList<ProcessedImage>> ProcessManyAsync(
        IReadOnlyList<string> paths,
        EnhancementKind? choice,
        IProgress<ProcessingProgress>? progress,
        CancellationToken token);
}

/// <summary>
/// One enhanced image together with the source path it came from.
/// </summary>
public sealed class ProcessedImage
{
    /// <summary>Initializes a new instance of the <see cref="ProcessedImage"/> class.</summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <param name="image">The enhanced image.</param>
    public ProcessedImage(string sourcePath, EnhancedImage image)
    {
        SourcePath = sourcePath;
        Image = image;
    }

    /// <summary>Gets the original file path.</summary>
    public string SourcePath { get; }

    /// <summary>Gets the enhanced image.</summary>
    public EnhancedImage Image { get; }
}

/// <summary>
/// Reports how many images have been processed and which stage the current image is in.
/// </summary>
public sealed class ProcessingProgress
{
    /// <summary>Initializes a new instance of the <see cref="ProcessingProgress"/> class.</summary>
    /// <param name="completed">The number of completed images.</param>
    /// <param name="total">The total number of images.</param>
    /// <param name="stage">The current stage.</param>
    /// <param name="currentSource">The source path being processed.</param>
    public ProcessingProgress(int completed, int total, ProcessingStage stage, string? currentSource)
    {
        Completed = completed;
        Total = total;
        Stage = stage;
        CurrentSource = currentSource;
    }

    /// <summary>Gets the number of completed images.</summary>
    public int Completed { get; }

    /// <summary>Gets the total number of images.</summary>
    public int Total { get; }

    /// <summary>Gets the current processing stage.</summary>
    public ProcessingStage Stage { get; }

    /// <summary>Gets the source path currently being processed.</summary>
    public string? CurrentSource { get; }
}
