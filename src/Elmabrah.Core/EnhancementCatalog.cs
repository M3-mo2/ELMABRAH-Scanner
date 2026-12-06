using System;
using System.Collections.Generic;

namespace Elmabrah.Core;

/// <summary>
/// Provides the built-in enhancement operators by kind or identifier.
/// </summary>
public static class EnhancementCatalog
{
    private static readonly IEnhancement[] Items =
    {
        new ClaheEnhancement(),
        new NormalizeEnhancement(),
        new DetailEnhancement()
    };

    /// <summary>Gets all built-in operators.</summary>
    public static IReadOnlyList<IEnhancement> All => Items;

    /// <summary>Gets the operator for the supplied kind.</summary>
    /// <param name="kind">The operator kind.</param>
    /// <returns>The matching operator.</returns>
    public static IEnhancement ForKind(EnhancementKind kind)
    {
        switch (kind)
        {
            case EnhancementKind.Clahe:
                return Items[0];
            case EnhancementKind.Normalize:
                return Items[1];
            case EnhancementKind.Detail:
                return Items[2];
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    /// <summary>Gets the operator with the supplied identifier, or <c>null</c> when unknown.</summary>
    /// <param name="id">The lowercase operator identifier.</param>
    /// <returns>The matching operator, or <c>null</c>.</returns>
    public static IEnhancement? ForId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        foreach (var item in Items)
        {
            if (string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        return null;
    }
}
