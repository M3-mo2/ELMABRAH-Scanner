namespace Elmabrah.Core;

/// <summary>
/// Identifies one of the three radiograph enhancement operators.
/// </summary>
public enum EnhancementKind
{
    /// <summary>Local contrast equalisation, best for dense tissue.</summary>
    Clahe,

    /// <summary>Histogram normalisation with a one percent tail trim.</summary>
    Normalize,

    /// <summary>Mid-tone lift followed by a histogram stretch.</summary>
    Detail
}
