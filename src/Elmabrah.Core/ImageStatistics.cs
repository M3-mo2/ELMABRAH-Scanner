using System;
using System.Collections.Generic;

namespace Elmabrah.Core;

/// <summary>
/// An immutable, Magick-independent implementation of <see cref="IImageStatistics"/>.
/// </summary>
public sealed class ImageStatistics : IImageStatistics
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ImageStatistics"/> class.
    /// </summary>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="height">The image height in pixels.</param>
    /// <param name="depth">The source bit depth.</param>
    /// <param name="mean">The mean normalised intensity.</param>
    /// <param name="stdDev">The standard deviation of the normalised intensity.</param>
    /// <param name="min">The minimum normalised intensity.</param>
    /// <param name="max">The maximum normalised intensity.</param>
    /// <param name="histogram">The normalised histogram buckets.</param>
    /// <param name="clippedHighlightFraction">The fraction of pixels clipped at white.</param>
    /// <param name="clippedShadowFraction">The fraction of pixels clipped at black.</param>
    public ImageStatistics(
        int width,
        int height,
        int depth,
        double mean,
        double stdDev,
        double min,
        double max,
        IReadOnlyList<double> histogram,
        double clippedHighlightFraction = 0,
        double clippedShadowFraction = 0)
    {
        Width = width;
        Height = height;
        Depth = depth;
        Mean = mean;
        StdDev = stdDev;
        Min = min;
        Max = max;
        Histogram = histogram ?? Array.Empty<double>();
        ClippedHighlightFraction = clippedHighlightFraction;
        ClippedShadowFraction = clippedShadowFraction;
    }

    /// <inheritdoc />
    public int Width { get; }

    /// <inheritdoc />
    public int Height { get; }

    /// <inheritdoc />
    public int Depth { get; }

    /// <inheritdoc />
    public double Mean { get; }

    /// <inheritdoc />
    public double StdDev { get; }

    /// <inheritdoc />
    public double Min { get; }

    /// <inheritdoc />
    public double Max { get; }

    /// <inheritdoc />
    public IReadOnlyList<double> Histogram { get; }

    /// <inheritdoc />
    public double ClippedHighlightFraction { get; }

    /// <inheritdoc />
    public double ClippedShadowFraction { get; }

    /// <summary>Gets the standard deviation, using the long property name.</summary>
    public double StandardDeviation => StdDev;

    /// <summary>Gets the minimum intensity, using the long property name.</summary>
    public double MinValue => Min;

    /// <summary>Gets the maximum intensity, using the long property name.</summary>
    public double MaxValue => Max;

    /// <summary>Gets the histogram, using the longer property name.</summary>
    public IReadOnlyList<double> NormalizedHistogram => Histogram;
}
