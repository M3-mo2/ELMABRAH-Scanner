using System.Collections.Generic;

namespace Elmabrah.Core;

/// <summary>
/// The measurable properties of a radiograph used by the analyser. All intensity values
/// are normalised to the inclusive range zero to one, and the histogram buckets sum to one.
/// </summary>
public interface IImageStatistics
{
    /// <summary>Gets the image width in pixels.</summary>
    int Width { get; }

    /// <summary>Gets the image height in pixels.</summary>
    int Height { get; }

    /// <summary>Gets the source bit depth.</summary>
    int Depth { get; }

    /// <summary>Gets the mean normalised intensity.</summary>
    double Mean { get; }

    /// <summary>Gets the standard deviation of the normalised intensity.</summary>
    double StdDev { get; }

    /// <summary>Gets the minimum normalised intensity.</summary>
    double Min { get; }

    /// <summary>Gets the maximum normalised intensity.</summary>
    double Max { get; }

    /// <summary>Gets the normalised histogram buckets, ordered from black to white.</summary>
    IReadOnlyList<double> Histogram { get; }

    /// <summary>Gets the fraction of pixels clipped at the white end.</summary>
    double ClippedHighlightFraction { get; }

    /// <summary>Gets the fraction of pixels clipped at the black end.</summary>
    double ClippedShadowFraction { get; }
}
