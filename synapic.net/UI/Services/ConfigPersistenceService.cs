using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.UI.Services;

/// <summary>
/// Saves and loads application configuration to/from JSON file
/// </summary>
public class ConfigPersistenceService
{
    private static readonly string ConfigDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Synapic.NET");

    private static readonly string ConfigFilePath = Path.Combine(ConfigDirectory, "config.json");

    /// <summary>
    /// Load configuration from disk
    /// </summary>
    public static SessionConfig Load()
    {
        try
        {
            if (!File.Exists(ConfigFilePath))
            {
                return new SessionConfig();
            }

            var json = File.ReadAllText(ConfigFilePath);
            var config = JsonSerializer.Deserialize<SessionConfig>(json);
            return config ?? new SessionConfig();
        }
        catch (Exception ex)
        {
            LoggerFactory.GetLogger().LogError("Failed to load config", ex);
            return new SessionConfig();
        }
    }

    /// <summary>
    /// Save configuration to disk
    /// </summary>
    public static void Save(SessionConfig session)
    {
        try
        {
            // Ensure directory exists
            Directory.CreateDirectory(ConfigDirectory);

            // Don't save runtime statistics, only configuration
            var configToSave = new SessionConfig
            {
                DataSource = session.DataSource,
                Engine = session.Engine
                // Don't save Results, statistics, etc.
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(configToSave, options);
            File.WriteAllText(ConfigFilePath, json);
        }
        catch (Exception ex)
        {
            LoggerFactory.GetLogger().LogError("Failed to save config", ex);
        }
    }
}
