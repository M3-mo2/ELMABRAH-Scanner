using System;
using System.Threading;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Lifts the mid-tones and then stretches the histogram to reveal fine detail.
/// </summary>
public sealed class DetailEnhancement : IEnhancement
{
    /// <inheritdoc />
    public EnhancementKind Kind => EnhancementKind.Detail;

    /// <inheritdoc />
    public string Id => "detail";

    /// <inheritdoc />
    public string ArabicName => "إبراز التفاصيل";

    /// <inheritdoc />
    public string ArabicDescription => "يرفع الدرجات المتوسطة ثم يمدّد التباين لإبراز التفاصيل الدقيقة في الصورة.";

    /// <inheritdoc />
    public void Apply(MagickImage target, CancellationToken token)
    {
        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        token.ThrowIfCancellationRequested();
        target.GammaCorrect(1.3);
        target.ContrastStretch(new Percentage(1), new Percentage(1));
    }
}
