using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Reads, analyses, enhances and encodes one radiograph without mutating the source bytes.
/// </summary>
public sealed class EnhancementPipeline
{
    private readonly RadiographAnalyzer _analyzer;
    private readonly MagickStatisticsReader _statisticsReader;

    /// <summary>Initializes a new instance of the <see cref="EnhancementPipeline"/> class.</summary>
    public EnhancementPipeline()
        : this(new RadiographAnalyzer(), new MagickStatisticsReader())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EnhancementPipeline"/> class.</summary>
    /// <param name="analyzer">The analyser used when no operator is chosen.</param>
    /// <param name="statisticsReader">The reader used to measure the source image.</param>
    public EnhancementPipeline(RadiographAnalyzer analyzer, MagickStatisticsReader statisticsReader)
    {
        _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
        _statisticsReader = statisticsReader ?? throw new ArgumentNullException(nameof(statisticsReader));
    }

    /// <summary>
    /// Processes one radiograph.
    /// </summary>
    /// <param name="source">The source stream. Its bytes are read but never modified.</param>
    /// <param name="choice">The chosen operator, or <c>null</c> for automatic analysis.</param>
    /// <param name="progress">An optional stage reporter.</param>
    /// <param name="token">A token that cancels the operation.</param>
    /// <returns>The enhanced image and its encoded forms.</returns>
    public async Task<EnhancedImage> ProcessAsync(
        Stream source,
        EnhancementKind? choice,
        IProgress<ProcessingStage>? progress,
        CancellationToken token)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        token.ThrowIfCancellationRequested();
        progress?.Report(ProcessingStage.Loading);

        var bytes = await ReadAllBytesAsync(source, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();

        using var original = new MagickImage(bytes);
        var sourceDepth = (int)original.Depth;

        token.ThrowIfCancellationRequested();
        progress?.Report(ProcessingStage.Analyzing);

        EnhancementKind kind;
        if (choice.HasValue)
        {
            kind = choice.Value;
        }
        else
        {
            var statistics = _statisticsReader.Read(original);
            kind = _analyzer.Recommend(statistics).Kind;
        }

        token.ThrowIfCancellationRequested();
        progress?.Report(ProcessingStage.Enhancing);

        var enhanced = new MagickImage(original);
        try
        {
            EnhancementCatalog.ForKind(kind).Apply(enhanced, token);
            token.ThrowIfCancellationRequested();

            progress?.Report(ProcessingStage.Encoding);
            var png = enhanced.ToByteArray(MagickFormat.Png);
            token.ThrowIfCancellationRequested();

            enhanced.Quality = 95;
            var jpeg = enhanced.ToByteArray(MagickFormat.Jpeg);
            token.ThrowIfCancellationRequested();

            progress?.Report(ProcessingStage.Writing);
            return new EnhancedImage(enhanced, png, jpeg, sourceDepth);
        }
        catch
        {
            enhanced.Dispose();
            throw;
        }
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream source, CancellationToken token)
    {
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, 81920, token).ConfigureAwait(false);
        return buffer.ToArray();
    }
}
