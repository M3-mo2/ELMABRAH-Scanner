using System;

namespace Elmabrah.Core;

/// <summary>
/// Chooses an enhancement operator from measured image statistics. The analyser is pure,
/// deterministic and has no dependency on Magick.NET.
/// </summary>
public sealed class RadiographAnalyzer
{
    /// <summary>
    /// Produces a recommendation for the supplied statistics.
    /// </summary>
    /// <param name="stats">The measured image statistics.</param>
    /// <returns>The recommended operator with a formal Arabic reason.</returns>
    public Recommendation Recommend(IImageStatistics stats)
    {
        if (stats is null)
        {
            throw new ArgumentNullException(nameof(stats));
        }

        var scale = ResolveScale(stats);
        var mean = Clamp01(stats.Mean / scale);
        var stdDev = Clamp01(stats.StdDev / scale);
        var minimum = Clamp01(stats.Min / scale);
        var maximum = Clamp01(stats.Max / scale);
        var range = maximum - minimum;
        var clippedShadows = Clamp01(stats.ClippedShadowFraction);
        var clippedHighlights = Clamp01(stats.ClippedHighlightFraction);

        if (stats.Width < 2 ||
            stats.Height < 2 ||
            range < 0.002 ||
            stdDev < 0.0015)
        {
            return new Recommendation(
                EnhancementKind.Normalize,
                0.2,
                "الصورة شبه خالية من البيانات القابلة للتحليل؛ يُقترح التطبيع التبايني كخيار آمن.");
        }

        if (mean < 0.32 || (clippedShadows > 0.25 && mean < 0.45))
        {
            return new Recommendation(
                EnhancementKind.Detail,
                0.9,
                "تهيمن الدرجات الداكنة على الصورة؛ يُقترح إبراز التفاصيل لرفع الدرجات المتوسطة.");
        }

        if (mean > 0.68 || clippedHighlights > 0.25 || stdDev < 0.10 || range < 0.20)
        {
            return new Recommendation(
                EnhancementKind.Normalize,
                0.85,
                "يبدو التباين منخفضاً أو الصورة باهتة؛ يُقترح التطبيع التبايني لمدّ النطاق الرمادي.");
        }

        return new Recommendation(
            EnhancementKind.Clahe,
            0.95,
            "توزيع الدرجات متوازن؛ يُقترح توازن الأنسجة لتعزيز التباين المحلي.");
    }

    private static double ResolveScale(IImageStatistics stats)
    {
        if (stats.Mean <= 1.0001 &&
            stats.StdDev <= 1.0001 &&
            stats.Min >= -0.0001 &&
            stats.Max <= 1.0001)
        {
            return 1.0;
        }

        var depth = stats.Depth > 0 && stats.Depth <= 16 ? stats.Depth : 8;
        return Math.Pow(2, depth) - 1.0;
    }

    private static double Clamp01(double value)
    {
        if (double.IsNaN(value) || value < 0)
        {
            return 0;
        }

        return value > 1 ? 1 : value;
    }
}
