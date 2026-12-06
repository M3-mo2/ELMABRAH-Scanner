namespace Elmabrah.Core;

/// <summary>
/// The file formats offered for exporting an enhanced radiograph.
/// </summary>
public enum ExportFormat
{
    /// <summary>Lossless PNG, the default export format.</summary>
    Png,

    /// <summary>JPEG at quality ninety-five.</summary>
    Jpeg,

    /// <summary>TIFF for archival storage.</summary>
    Tiff
}
