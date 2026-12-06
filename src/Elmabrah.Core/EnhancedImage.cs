using System;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// The result of enhancing one radiograph. The encoded PNG and JPEG bytes are ready for export.
/// </summary>
public sealed class EnhancedImage : IDisposable
{
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="EnhancedImage"/> class.
    /// </summary>
    /// <param name="image">The enhanced Magick image.</param>
    /// <param name="png">The lossless PNG encoding.</param>
    /// <param name="jpeg">The JPEG encoding at quality ninety-five.</param>
    /// <param name="sourceDepth">The bit depth of the original source image.</param>
    public EnhancedImage(MagickImage image, byte[] png, byte[] jpeg, int sourceDepth)
    {
        Image = image ?? throw new ArgumentNullException(nameof(image));
        Png = png ?? throw new ArgumentNullException(nameof(png));
        Jpeg = jpeg ?? throw new ArgumentNullException(nameof(jpeg));
        SourceDepth = sourceDepth;
    }

    /// <summary>Gets the enhanced image.</summary>
    public MagickImage Image { get; }

    /// <summary>Gets the lossless PNG encoding.</summary>
    public byte[] Png { get; }

    /// <summary>Gets the JPEG encoding at quality ninety-five.</summary>
    public byte[] Jpeg { get; }

    /// <summary>Gets the bit depth of the source image.</summary>
    public int SourceDepth { get; }

    /// <summary>Disposes the enhanced image.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Image.Dispose();
    }
}
