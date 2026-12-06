using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using ImageMagick;

namespace Elmabrah.Core.Tests;

public sealed class PipelineTests
{
    [Theory]
    [InlineData(EnhancementKind.Clahe)]
    [InlineData(EnhancementKind.Normalize)]
    [InlineData(EnhancementKind.Detail)]
    public async Task SourceBytes_AreNeverMutated_AndOutputIsDeterministic(EnhancementKind kind)
    {
        using var source = TestImages.Normal();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);
        var sourceHash = SHA256.HashData(sourceBytes);
        var pipeline = new EnhancementPipeline();

        using var first = await pipeline.ProcessAsync(new MemoryStream(sourceBytes), kind, null, CancellationToken.None);
        using var second = await pipeline.ProcessAsync(new MemoryStream(sourceBytes), kind, null, CancellationToken.None);

        Assert.Equal(sourceHash, SHA256.HashData(sourceBytes));
        Assert.Equal(SHA256.HashData(first.Png), SHA256.HashData(second.Png));
    }

    [Fact]
    public async Task Pipeline_ReportsEveryStageInOrder()
    {
        using var source = TestImages.Normal();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);
        var collector = new StageCollector();

        using var result = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            EnhancementKind.Clahe,
            collector,
            CancellationToken.None);

        Assert.Equal(
            new[]
            {
                ProcessingStage.Loading,
                ProcessingStage.Analyzing,
                ProcessingStage.Enhancing,
                ProcessingStage.Encoding,
                ProcessingStage.Writing
            },
            collector.Stages);
        Assert.NotEmpty(result.Png);
        Assert.NotEmpty(result.Jpeg);
    }

    [Fact]
    public async Task Pipeline_PreservesSixteenBitSourceDepth()
    {
        var sourceBytes = TestImages.SixteenBitPgm();

        using var result = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            EnhancementKind.Detail,
            null,
            CancellationToken.None);

        Assert.Equal(16, result.SourceDepth);
        Assert.Equal(16u, result.Image.Depth);

        using var decoded = new MagickImage(result.Png);
        Assert.Equal(16u, decoded.Depth);
    }

    [Fact]
    public async Task Pipeline_AutoChoiceProducesAValidResult()
    {
        using var source = TestImages.Dark();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);

        using var result = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            null,
            null,
            CancellationToken.None);

        Assert.NotEmpty(result.Png);
        Assert.NotEmpty(result.Jpeg);
    }

    [Fact]
    public async Task Pipeline_PreCancelledTokenThrowsAndWritesNothing()
    {
        using var directory = new TempDirectory();
        using var source = TestImages.Normal();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var collector = new StageCollector();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new EnhancementPipeline().ProcessAsync(
                new MemoryStream(sourceBytes),
                EnhancementKind.Clahe,
                collector,
                cancellation.Token));

        Assert.Empty(collector.Stages);
        Assert.Empty(Directory.GetFiles(directory.Path));
    }

    [Fact]
    public async Task DegenerateOnePixelBlackImage_DoesNotThrow()
    {
        using var source = TestImages.OnePixelBlack();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);

        using var result = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            null,
            null,
            CancellationToken.None);

        Assert.NotEmpty(result.Png);
    }

    [Theory]
    [InlineData(EnhancementKind.Clahe)]
    [InlineData(EnhancementKind.Normalize)]
    [InlineData(EnhancementKind.Detail)]
    public void DegenerateOnePixelBlackImage_DoesNotBreakAnyOperator(EnhancementKind kind)
    {
        using var source = TestImages.OnePixelBlack();
        using var target = new MagickImage(source);

        EnhancementCatalog.ForKind(kind).Apply(target, CancellationToken.None);

        Assert.Equal(1u, target.Width);
        Assert.Equal(1u, target.Height);
    }
}
