using System;
using System.IO;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Writes enhanced images to sibling files without ever overwriting an existing file.
/// </summary>
public sealed class ExportWriter
{
    /// <summary>
    /// Writes the enhanced image as a lossless PNG next to the source.
    /// </summary>
    /// <param name="image">The enhanced image.</param>
    /// <param name="sourcePath">The original file path.</param>
    /// <returns>The path that was written.</returns>
    public string Write(EnhancedImage image, string sourcePath)
    {
        return Write(image, sourcePath, ExportPlan.Png);
    }

    /// <summary>
    /// Writes the enhanced image next to the source using the supplied format plan.
    /// </summary>
    /// <param name="image">The enhanced image.</param>
    /// <param name="sourcePath">The original file path.</param>
    /// <param name="format">The export format.</param>
    /// <returns>The path that was written.</returns>
    public string Write(EnhancedImage image, string sourcePath, ExportFormat format)
    {
        return Write(image, sourcePath, new ExportPlan(format));
    }

    /// <summary>
    /// Writes the enhanced image next to the source using the supplied plan.
    /// </summary>
    /// <param name="image">The enhanced image.</param>
    /// <param name="sourcePath">The original file path.</param>
    /// <param name="plan">The export plan.</param>
    /// <returns>The path that was written.</returns>
    public string Write(EnhancedImage image, string sourcePath, ExportPlan plan)
    {
        if (image is null)
        {
            throw new ArgumentNullException(nameof(image));
        }

        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        var data = Encode(image, plan.Format);

        for (var attempt = 0; attempt < 1024; attempt++)
        {
            var path = plan.ResolveOutputPath(sourcePath);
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
    }

    private static byte[] Encode(EnhancedImage image, ExportFormat format)
    {
        switch (format)
        {
            case ExportFormat.Jpeg:
                return image.Jpeg;
            case ExportFormat.Tiff:
                return image.Image.ToByteArray(MagickFormat.Tiff);
            default:
                return image.Png;
        }
    }
}
