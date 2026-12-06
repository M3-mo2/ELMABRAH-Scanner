using System;
using System.Collections.Generic;
using System.Linq;
using ImageMagick;

namespace Elmabrah.Core.Tests;

internal static class ImageMetrics
{
    public static double[] Luminance(MagickImage image)
    {
        var width = (int)image.Width;
        var height = (int)image.Height;
        var channels = (int)image.ChannelCount;
        var values = image.GetPixels().ToArray() ?? Array.Empty<ushort>();
        var result = new double[width * height];

        for (var pixel = 0; pixel < result.Length; pixel++)
        {
            double sum = 0;
            for (var channel = 0; channel < channels; channel++)
            {
                sum += values[pixel * channels + channel];
            }

            result[pixel] = sum / channels / 65535.0;
        }

        return result;
    }

    public static double Mean(MagickImage image)
    {
        return Luminance(image).Average();
    }

    public static double Percentile(MagickImage image, double percentile)
    {
        var sorted = Luminance(image).OrderBy(value => value).ToArray();
        var index = (int)Math.Round(percentile * (sorted.Length - 1), MidpointRounding.AwayFromZero);
        return sorted[Math.Max(0, Math.Min(sorted.Length - 1, index))];
    }

    public static double LocalStandardDeviation(MagickImage image, int blockSize = 8)
    {
        var width = (int)image.Width;
        var height = (int)image.Height;
        var values = Luminance(image);
        double total = 0;
        var blocks = 0;

        for (var blockY = 0; blockY < height; blockY += blockSize)
        {
            for (var blockX = 0; blockX < width; blockX += blockSize)
            {
                var current = new List<double>();
                for (var y = blockY; y < Math.Min(height, blockY + blockSize); y++)
                {
                    for (var x = blockX; x < Math.Min(width, blockX + blockSize); x++)
                    {
                        current.Add(values[y * width + x]);
                    }
                }

                var mean = current.Average();
                total += Math.Sqrt(current.Sum(value => (value - mean) * (value - mean)) / current.Count);
                blocks++;
            }
        }

        return blocks == 0 ? 0 : total / blocks;
    }

    public static double ClippedFraction(MagickImage image, double threshold = 0.999)
    {
        return Luminance(image).Count(value => value >= threshold) / (double)((int)image.Width * (int)image.Height);
    }
}
