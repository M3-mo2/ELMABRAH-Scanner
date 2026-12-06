using System;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Adapts a Magick.NET image to the Magick-independent <see cref="IImageStatistics"/> contract.
/// </summary>
public sealed class MagickStatisticsReader
{
    /// <summary>
    /// Reads the statistics of the supplied image.
    /// </summary>
    /// <param name="image">The image to measure.</param>
    /// <returns>The measured statistics.</returns>
    public IImageStatistics Read(MagickImage image)
    {
        if (image is null)
        {
            throw new ArgumentNullException(nameof(image));
        }

        return Read((IMagickImage<ushort>)image);
    }

    /// <summary>
    /// Reads the statistics of the supplied image.
    /// </summary>
    /// <param name="image">The image to measure.</param>
    /// <returns>The measured statistics.</returns>
    public IImageStatistics Read(IMagickImage<ushort> image)
    {
        if (image is null)
        {
            throw new ArgumentNullException(nameof(image));
        }

        var composite = image.Statistics().Composite();
        var maximum = (double)Quantum.Max;

        var mean = Normalize(composite.Mean, maximum);
        var stdDev = Normalize(composite.StandardDeviation, maximum);
        var minimum = Normalize(composite.Minimum, maximum);
        var max = Normalize(composite.Maximum, maximum);

        var histogram = new double[256];
        long totalPixels = 0;
        long clippedShadows = 0;
        long clippedHighlights = 0;

        foreach (var entry in image.Histogram())
        {
            var color = entry.Key;
            var count = (long)entry.Value;
            totalPixels += count;

            var luminance = Luminance(color);
            var bucket = (int)Math.Round(luminance * 255.0, MidpointRounding.AwayFromZero);
            if (bucket < 0)
            {
                bucket = 0;
            }
            else if (bucket > 255)
            {
                bucket = 255;
            }

            histogram[bucket] += count;

            if (IsBlack(color))
            {
                clippedShadows += count;
            }
            else if (IsWhite(color))
            {
                clippedHighlights += count;
            }
        }

        if (totalPixels > 0)
        {
            for (var i = 0; i < histogram.Length; i++)
            {
                histogram[i] /= totalPixels;
            }
        }

        return new ImageStatistics(
            (int)image.Width,
            (int)image.Height,
            (int)image.Depth,
            mean,
            stdDev,
            minimum,
            max,
            histogram,
            totalPixels > 0 ? (double)clippedHighlights / totalPixels : 0,
            totalPixels > 0 ? (double)clippedShadows / totalPixels : 0);
    }

    /// <summary>
    /// Reads the statistics of the supplied image.
    /// </summary>
    /// <param name="image">The image to measure.</param>
    /// <returns>The measured statistics.</returns>
    public IImageStatistics GetStatistics(MagickImage image) => Read(image);

    /// <summary>
    /// Reads the statistics of the supplied image.
    /// </summary>
    /// <param name="image">The image to measure.</param>
    /// <returns>The measured statistics.</returns>
    public IImageStatistics ReadStatistics(MagickImage image) => Read(image);

    private static double Normalize(double value, double maximum)
    {
        if (maximum <= 0)
        {
            return 0;
        }

        var result = value / maximum;
        if (result < 0)
        {
            return 0;
        }

        return result > 1 ? 1 : result;
    }

    private static double Luminance(IMagickColor<ushort> color)
    {
        var maximum = (double)Quantum.Max;
        if (color.IsCmyk)
        {
            return (maximum - color.K) / maximum;
        }

        return ((double)color.R + color.G + color.B) / (3.0 * maximum);
    }

    private static bool IsBlack(IMagickColor<ushort> color)
    {
        if (color.IsCmyk)
        {
            return color.K == Quantum.Max;
        }

        return color.R == 0 && color.G == 0 && color.B == 0;
    }

    private static bool IsWhite(IMagickColor<ushort> color)
    {
        if (color.IsCmyk)
        {
            return color.K == 0;
        }

        return color.R == Quantum.Max && color.G == Quantum.Max && color.B == Quantum.Max;
    }
}
