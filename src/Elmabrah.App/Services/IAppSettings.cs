namespace Elmabrah.App.Services;

/// <summary>
/// Persists the small amount of user state the application needs between runs.
/// </summary>
public interface IAppSettings
{
    /// <summary>Gets or sets whether the first-run story has been completed.</summary>
    bool OnboardingCompleted { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the chosen enhancement operator, or <c>null</c> for the
    /// automatic recommendation.
    /// </summary>
    string? PreferredOperatorId { get; set; }

    /// <summary>Gets or sets the last folder the user exported to.</summary>
    string? LastExportFolder { get; set; }

    /// <summary>Writes the current values to the settings file.</summary>
    void Save();

    /// <summary>Discards in-memory changes and reads the settings file again.</summary>
    void Reload();
}
