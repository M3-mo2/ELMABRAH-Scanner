namespace Elmabrah.Core;

/// <summary>
/// The stages reported while an image is processed.
/// </summary>
public enum ProcessingStage
{
    /// <summary>The source bytes are being read.</summary>
    Loading,

    /// <summary>The image is being measured and an operator is being chosen.</summary>
    Analyzing,

    /// <summary>The chosen operator is being applied.</summary>
    Enhancing,

    /// <summary>The enhanced image is being encoded.</summary>
    Encoding,

    /// <summary>The result is being prepared for writing.</summary>
    Writing
}
