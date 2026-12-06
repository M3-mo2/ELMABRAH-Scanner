namespace Elmabrah.App.Services;

/// <summary>
/// Persists the small amount of user state the application needs between runs.
/// </summary>
public interface IAppSettings
{
    /// <summary>Gets or sets whether the first-run story has been completed.</summary>
    bool OnboardingCompleted { get; set; }

    /// <summary>Writes the current values to the settings file.</summary>
    void Save();

    /// <summary>Discards in-memory changes and reads the settings file again.</summary>
    void Reload();
}
