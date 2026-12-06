using System;
using System.Threading;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Stretches the tonal histogram and trims a one percent tail at each end.
/// </summary>
public sealed class NormalizeEnhancement : IEnhancement
{
    /// <inheritdoc />
    public EnhancementKind Kind => EnhancementKind.Normalize;

    /// <inheritdoc />
    public string Id => "normalize";

    /// <inheritdoc />
    public string ArabicName => "التطبيع التبايني";

    /// <inheritdoc />
    public string ArabicDescription => "يمدّد توزيع الدرجات الرمادية لاستعادة التباين ويقلّص الأطراف بنسبة واحد بالمئة.";

    /// <inheritdoc />
    public void Apply(MagickImage target, CancellationToken token)
    {
        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        token.ThrowIfCancellationRequested();
        target.Normalize();
        target.ContrastStretch(new Percentage(1), new Percentage(1));
    }
}
