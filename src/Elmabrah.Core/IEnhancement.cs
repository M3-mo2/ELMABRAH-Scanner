using System.Threading;
using ImageMagick;

namespace Elmabrah.Core;

/// <summary>
/// Describes and applies one radiograph enhancement operator.
/// </summary>
public interface IEnhancement
{
    /// <summary>Gets the operator kind.</summary>
    EnhancementKind Kind { get; }

    /// <summary>Gets the stable lowercase identifier used by the application.</summary>
    string Id { get; }

    /// <summary>Gets the formal Arabic display name.</summary>
    string ArabicName { get; }

    /// <summary>Gets the formal Arabic one-line description.</summary>
    string ArabicDescription { get; }

    /// <summary>
    /// Applies the operator to the supplied target image. The caller is responsible for
    /// supplying a clone; the original source image must never be passed to this method.
    /// </summary>
    /// <param name="target">The image to enhance in place.</param>
    /// <param name="token">A token that cancels the operation.</param>
    void Apply(MagickImage target, CancellationToken token);
}
