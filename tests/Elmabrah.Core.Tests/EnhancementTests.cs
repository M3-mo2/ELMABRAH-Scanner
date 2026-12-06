using System;
using System.Security.Cryptography;
using ImageMagick;

namespace Elmabrah.Core.Tests;

public sealed class EnhancementTests
{
    [Fact]
    public void Clahe_RaisesLocalStandardDeviation()
    {
        using var source = TestImages.Normal();
        using var enhanced = new MagickImage(source);

        EnhancementCatalog.ForKind(EnhancementKind.Clahe).Apply(enhanced, default);

        var before = ImageMetrics.LocalStandardDeviation(source);
        var after = ImageMetrics.LocalStandardDeviation(enhanced);
        Assert.True(after > before, $"local standard deviation should rise: {before} -> {after}");
    }

    [Fact]
    public void Normalize_MovesFirstAndNinetyNinthPercentilesTowardTheEnds()
    {
        using var source = TestImages.Washed();
        using var enhanced = new MagickImage(source);

        EnhancementCatalog.ForKind(EnhancementKind.Normalize).Apply(enhanced, default);

        var beforeLow = ImageMetrics.Percentile(source, 0.01);
        var beforeHigh = ImageMetrics.Percentile(source, 0.99);
        var afterLow = ImageMetrics.Percentile(enhanced, 0.01);
        var afterHigh = ImageMetrics.Percentile(enhanced, 0.99);

        Assert.True(afterLow < beforeLow - 0.05, $"1st percentile should fall: {beforeLow} -> {afterLow}");
        Assert.True(afterHigh > beforeHigh + 0.05, $"99th percentile should rise: {beforeHigh} -> {afterHigh}");
    }

    [Fact]
    public void Detail_BrightensMidGreyAndDoesNotClipMoreThanTwoPercent()
    {
        using var source = TestImages.MidTone();
        using var enhanced = new MagickImage(source);

        EnhancementCatalog.ForKind(EnhancementKind.Detail).Apply(enhanced, default);

        var before = ImageMetrics.Mean(source);
        var after = ImageMetrics.Mean(enhanced);
        var clipped = ImageMetrics.ClippedFraction(enhanced);

        Assert.True(after > before, $"mean luminance should rise: {before} -> {after}");
        Assert.True(clipped <= 0.02, $"clipped fraction should stay at or below 2%: {clipped}");
    }

    [Fact]
    public void GammaDirection_BrightensWhenTheExponentIsAboveOne()
    {
        using var midGrey = TestImages.MidTone();
        using var brightened = new MagickImage(midGrey);
        using var darkened = new MagickImage(midGrey);

        var before = ImageMetrics.Mean(midGrey);
        brightened.GammaCorrect(1.3);
        darkened.GammaCorrect(1.0 / 1.3);

        Assert.True(ImageMetrics.Mean(brightened) > before);
        Assert.True(ImageMetrics.Mean(darkened) < before);
    }

    [Theory]
    [InlineData(EnhancementKind.Clahe)]
    [InlineData(EnhancementKind.Normalize)]
    [InlineData(EnhancementKind.Detail)]
    public void SixteenBitSource_StaysSixteenBitAfterEveryOperator(EnhancementKind kind)
    {
        using var source = TestImages.SixteenBit();
        Assert.Equal(16u, source.Depth);

        using var enhanced = new MagickImage(source);
        EnhancementCatalog.ForKind(kind).Apply(enhanced, default);

        Assert.Equal(16u, enhanced.Depth);
    }

    [Theory]
    [InlineData("clahe", EnhancementKind.Clahe)]
    [InlineData("normalize", EnhancementKind.Normalize)]
    [InlineData("detail", EnhancementKind.Detail)]
    public void Catalog_ExposesTheDocumentedIdentifiers(string id, EnhancementKind kind)
    {
        var enhancement = EnhancementCatalog.ForId(id);

        Assert.NotNull(enhancement);
        Assert.Equal(kind, enhancement!.Kind);
        Assert.Equal(id, enhancement.Id);
        Assert.False(string.IsNullOrWhiteSpace(enhancement.ArabicName));
        Assert.False(string.IsNullOrWhiteSpace(enhancement.ArabicDescription));
    }

    [Fact]
    public void Operators_DoNotChangeTheSourceImage()
    {
        using var source = TestImages.Normal();
        var sourceHash = SHA256.HashData(source.ToByteArray(MagickFormat.Png));

        foreach (var enhancement in EnhancementCatalog.All)
        {
            using var target = new MagickImage(source);
            enhancement.Apply(target, default);
        }

        var afterHash = SHA256.HashData(source.ToByteArray(MagickFormat.Png));
        Assert.Equal(sourceHash, afterHash);
    }
}
