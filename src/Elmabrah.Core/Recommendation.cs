namespace Elmabrah.Core;

/// <summary>
/// A suggested enhancement together with a confidence value and a formal Arabic reason.
/// </summary>
/// <param name="Kind">The suggested operator kind.</param>
/// <param name="Confidence">A value between zero and one.</param>
/// <param name="ArabicReason">The formal Arabic explanation shown to the user.</param>
public sealed record Recommendation(EnhancementKind Kind, double Confidence, string ArabicReason);
