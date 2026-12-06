using System;
using System.Text.RegularExpressions;

namespace Elmabrah.Core.Tests;

public sealed class AnalyzerTests
{
    private readonly RadiographAnalyzer _analyzer = new RadiographAnalyzer();

    [Fact]
    public void DegenerateImage_RecommendsSafeNormalization()
    {
        var stats = BuildStats(width: 1, height: 1, mean: 0, stdDev: 0, min: 0, max: 0);

        var recommendation = _analyzer.Recommend(stats);

        Assert.Equal(EnhancementKind.Normalize, recommendation.Kind);
        AssertArabicReason(recommendation.ArabicReason);
    }

    [Fact]
    public void DarkImage_RecommendsDetail()
    {
        var stats = BuildStats(mean: 0.12, stdDev: 0.06, min: 0.02, max: 0.34, clippedShadows: 0.2);

        var recommendation = _analyzer.Recommend(stats);

        Assert.Equal(EnhancementKind.Detail, recommendation.Kind);
        AssertArabicReason(recommendation.ArabicReason);
    }

    [Fact]
    public void WashedImage_RecommendsNormalize()
    {
        var stats = BuildStats(mean: 0.5, stdDev: 0.05, min: 0.42, max: 0.58);

        var recommendation = _analyzer.Recommend(stats);

        Assert.Equal(EnhancementKind.Normalize, recommendation.Kind);
        AssertArabicReason(recommendation.ArabicReason);
    }

    [Fact]
    public void BalancedImage_RecommendsClahe()
    {
        var stats = BuildStats(mean: 0.5, stdDev: 0.22, min: 0.05, max: 0.95);

        var recommendation = _analyzer.Recommend(stats);

        Assert.Equal(EnhancementKind.Clahe, recommendation.Kind);
        AssertArabicReason(recommendation.ArabicReason);
    }

    [Fact]
    public void Recommendation_IsDeterministic()
    {
        var stats = BuildStats(mean: 0.5, stdDev: 0.22, min: 0.05, max: 0.95);

        var first = _analyzer.Recommend(stats);
        var second = _analyzer.Recommend(stats);

        Assert.Equal(first, second);
        Assert.InRange(first.Confidence, 0, 1);
    }

    [Fact]
    public void Recommender_AcceptsRawEightBitStatistics()
    {
        var stats = BuildStats(mean: 32, stdDev: 12, min: 5, max: 88, depth: 8);

        var recommendation = _analyzer.Recommend(stats);

        Assert.Equal(EnhancementKind.Detail, recommendation.Kind);
    }

    private static ImageStatistics BuildStats(
        int width = 512,
        int height = 512,
        int depth = 8,
        double mean = 0.5,
        double stdDev = 0.2,
        double min = 0.05,
        double max = 0.95,
        double clippedHighlights = 0,
        double clippedShadows = 0)
    {
        var histogram = new double[256];
        histogram[128] = 1;
        return new ImageStatistics(
            width,
            height,
            depth,
            mean,
            stdDev,
            min,
            max,
            histogram,
            clippedHighlights,
            clippedShadows);
    }

    private static void AssertArabicReason(string reason)
    {
        Assert.False(string.IsNullOrWhiteSpace(reason));
        Assert.Matches(new Regex(@"[\u0600-\u06FF]"), reason);
        Assert.DoesNotMatch(new Regex("[A-Za-z]"), reason);
    }
}
