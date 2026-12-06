using System;
using System.IO;

namespace Elmabrah.Core;

/// <summary>
/// Chooses the export format and resolves a sibling output path that never overwrites an
/// existing file.
/// </summary>
public sealed class ExportPlan
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExportPlan"/> class.
    /// </summary>
    /// <param name="format">The export format.</param>
    public ExportPlan(ExportFormat format)
    {
        Format = format;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportPlan"/> class for a source file.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    public ExportPlan(string sourcePath)
        : this(ExportFormat.Png)
    {
        SourcePath = sourcePath;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportPlan"/> class for a source file and format.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <param name="format">The export format.</param>
    public ExportPlan(string sourcePath, ExportFormat format)
        : this(format)
    {
        SourcePath = sourcePath;
    }

    /// <summary>Gets a lossless PNG export plan.</summary>
    public static ExportPlan Png => new ExportPlan(ExportFormat.Png);

    /// <summary>Gets a JPEG export plan at quality ninety-five.</summary>
    public static ExportPlan Jpeg => new ExportPlan(ExportFormat.Jpeg);

    /// <summary>Gets a TIFF export plan for archival storage.</summary>
    public static ExportPlan Tiff => new ExportPlan(ExportFormat.Tiff);

    /// <summary>Gets a default lossless PNG export plan.</summary>
    public static ExportPlan Default => Png;

    /// <summary>Gets the selected export format.</summary>
    public ExportFormat Format { get; }

    /// <summary>Gets the source path when the plan was created for a file, otherwise <c>null</c>.</summary>
    public string? SourcePath { get; }

    /// <summary>Gets the resolved output path when a source path was supplied.</summary>
    public string OutputPath =>
        SourcePath is null
            ? throw new InvalidOperationException("The plan was not created for a source file.")
            : ResolveOutputPath(SourcePath);

    /// <summary>Gets the file extension, including the leading dot.</summary>
    public string Extension
    {
        get
        {
            switch (Format)
            {
                case ExportFormat.Jpeg:
                    return ".jpg";
                case ExportFormat.Tiff:
                    return ".tiff";
                default:
                    return ".png";
            }
        }
    }

    /// <summary>
    /// Resolves the sibling output path for the supplied source path. The first free name is
    /// returned, starting with the <c>-enhanced</c> suffix and then <c>-enhanced-2</c>,
    /// <c>-enhanced-3</c>, and so on.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <returns>A path next to the original that does not currently exist.</returns>
    public string GetOutputPath(string sourcePath) => ResolveOutputPath(sourcePath);

    /// <summary>
    /// Resolves the sibling output path for the supplied source path.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <returns>A path next to the original that does not currently exist.</returns>
    public string ResolveOutputPath(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("A source path is required.", nameof(sourcePath));
        }

        var directory = Path.GetDirectoryName(sourcePath) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(sourcePath);

        var candidate = Path.Combine(directory, baseName + "-enhanced" + Extension);
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        for (var index = 2; index < int.MaxValue; index++)
        {
            candidate = Path.Combine(directory, baseName + "-enhanced-" + index + Extension);
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException("No free export file name could be resolved.");
    }

    /// <summary>
    /// Resolves the sibling output path for the supplied source path.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <returns>A path next to the original that does not currently exist.</returns>
    public string CreateOutputPath(string sourcePath) => ResolveOutputPath(sourcePath);

    /// <summary>
    /// Creates a plan for a source file.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <param name="format">The export format.</param>
    /// <returns>The export plan.</returns>
    public static ExportPlan Create(string sourcePath, ExportFormat format = ExportFormat.Png)
    {
        return new ExportPlan(sourcePath, format);
    }

    /// <summary>
    /// Resolves the sibling output path for the supplied source path.
    /// </summary>
    /// <param name="sourcePath">The original file path.</param>
    /// <returns>A path next to the original that does not currently exist.</returns>
    public string ResolvePath(string sourcePath) => ResolveOutputPath(sourcePath);
}
