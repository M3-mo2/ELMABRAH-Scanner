using System;
using System.IO;
using Newtonsoft.Json;

namespace Elmabrah.App.Services;

/// <summary>
/// Reads and writes <c>%APPDATA%\Elmabrah\settings.json</c> using Newtonsoft.Json.
/// A missing or unreadable file is treated as a first run rather than an error.
/// </summary>
public sealed class AppSettings : IAppSettings
{
    private readonly object _gate = new object();
    private readonly string _path;
    private SettingsData _data;

    /// <summary>Initializes a new instance of the <see cref="AppSettings"/> class.</summary>
    public AppSettings()
        : this(GetDefaultPath())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AppSettings"/> class at a custom path.</summary>
    /// <param name="path">The settings file path.</param>
    public AppSettings(string path)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _data = Load(path);
    }

    /// <summary>Gets the path of the settings file.</summary>
    public string Path => _path;

    /// <inheritdoc />
    public bool OnboardingCompleted
    {
        get
        {
            lock (_gate)
            {
                return _data.OnboardingCompleted;
            }
        }

        set
        {
            lock (_gate)
            {
                _data.OnboardingCompleted = value;
            }
        }
    }

    /// <inheritdoc />
    public string? PreferredOperatorId
    {
        get
        {
            lock (_gate)
            {
                return _data.PreferredOperatorId;
            }
        }

        set
        {
            lock (_gate)
            {
                _data.PreferredOperatorId = string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }
    }

    /// <inheritdoc />
    public string? LastExportFolder
    {
        get
        {
            lock (_gate)
            {
                return _data.LastExportFolder;
            }
        }

        set
        {
            lock (_gate)
            {
                _data.LastExportFolder = string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }
    }

    /// <inheritdoc />
    public void Save()
    {
        lock (_gate)
        {
            var directory = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonConvert.SerializeObject(_data, Formatting.Indented);
            File.WriteAllText(_path, json);
        }
    }

    /// <inheritdoc />
    public void Reload()
    {
        lock (_gate)
        {
            _data = Load(_path);
        }
    }

    private static string GetDefaultPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return System.IO.Path.Combine(appData, "Elmabrah", "settings.json");
    }

    private static SettingsData Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var data = JsonConvert.DeserializeObject<SettingsData>(json);
                if (data != null)
                {
                    return data;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (JsonException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return new SettingsData();
    }

    private sealed class SettingsData
    {
        [JsonProperty("onboardingCompleted")]
        public bool OnboardingCompleted { get; set; }

        [JsonProperty("preferredOperatorId")]
        public string? PreferredOperatorId { get; set; }

        [JsonProperty("lastExportFolder")]
        public string? LastExportFolder { get; set; }
    }
}
