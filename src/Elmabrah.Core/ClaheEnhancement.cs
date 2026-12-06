using System;
using System.Threading;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Enhances local contrast with contrast limited adaptive histogram equalisation.
/// </summary>
public sealed class ClaheEnhancement : IEnhancement
{
    /// <inheritdoc />
    public EnhancementKind Kind => EnhancementKind.Clahe;

    /// <inheritdoc />
    public string Id => "clahe";

    /// <inheritdoc />
    public string ArabicName => "توازن الأنسجة";

    /// <inheritdoc />
    public string ArabicDescription => "يعزّز التباين المحلي في الأنسجة الكثيفة مع الحفاظ على النطاق العام للصورة.";

    /// <inheritdoc />
    public void Apply(MagickImage target, CancellationToken token)
    {
        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        token.ThrowIfCancellationRequested();
        target.Clahe(new Percentage(40), new Percentage(40), 128, 2.0);
    }
}
