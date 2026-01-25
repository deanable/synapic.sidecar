using System;
using Microsoft.Win32;
using synapic.net.Application.Configuration;
using synapic.net.Domain.Enums;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.UI.Services;

/// <summary>
/// Registry-based configuration persistence service
/// Stores all configuration in HKEY_CURRENT_USER\Software\Synapic.NET
/// </summary>
public static class RegistryConfigService
{
    private const string RegistryPath = @"Software\Synapic.NET";
    private const string DataSourceKey = "DataSource";
    private const string EngineKey = "Engine";

    /// <summary>
    /// Load configuration from Windows Registry
    /// </summary>
    public static SessionConfig Load()
    {
        var config = new SessionConfig();
        var logger = LoggerFactory.GetLogger();

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
            if (key == null)
            {
                logger.LogInfo("No saved configuration found in registry");
                return config;
            }

            // Load DataSource configuration
            using (var dsKey = key.OpenSubKey(DataSourceKey))
            {
                if (dsKey != null)
                {
                    config.DataSource.Type = (DataSourceType)GetInt(dsKey, nameof(config.DataSource.Type), (int)DataSourceType.Local);
                    config.DataSource.LocalPath = GetString(dsKey, nameof(config.DataSource.LocalPath));
                    config.DataSource.LocalRecursive = GetBool(dsKey, nameof(config.DataSource.LocalRecursive));
                    
                    // Daminion settings
                    config.DataSource.DaminionUrl = GetString(dsKey, nameof(config.DataSource.DaminionUrl));
                    config.DataSource.DaminionUser = GetString(dsKey, nameof(config.DataSource.DaminionUser));
                    config.DataSource.DaminionPassword = GetString(dsKey, nameof(config.DataSource.DaminionPassword));
                    config.DataSource.DaminionScope = (DaminionScope)GetInt(dsKey, nameof(config.DataSource.DaminionScope), (int)DaminionScope.All);
                    config.DataSource.DaminionCatalogId = GetString(dsKey, nameof(config.DataSource.DaminionCatalogId));
                    config.DataSource.CurrentCollectionId = GetString(dsKey, nameof(config.DataSource.CurrentCollectionId));
                    config.DataSource.DaminionSavedSearch = GetString(dsKey, nameof(config.DataSource.DaminionSavedSearch));
                    config.DataSource.DaminionSavedSearchId = GetString(dsKey, nameof(config.DataSource.DaminionSavedSearchId));
                    config.DataSource.DaminionCollectionId = GetString(dsKey, nameof(config.DataSource.DaminionCollectionId));
                    config.DataSource.DaminionUntaggedKeywords = GetBool(dsKey, nameof(config.DataSource.DaminionUntaggedKeywords));
                    config.DataSource.DaminionUntaggedCategories = GetBool(dsKey, nameof(config.DataSource.DaminionUntaggedCategories));
                    config.DataSource.DaminionUntaggedDescription = GetBool(dsKey, nameof(config.DataSource.DaminionUntaggedDescription));
                    config.DataSource.DaminionSearchTerm = GetString(dsKey, nameof(config.DataSource.DaminionSearchTerm));
                    config.DataSource.StatusFilter = (ItemStatusFilter)GetInt(dsKey, nameof(config.DataSource.StatusFilter), (int)ItemStatusFilter.All);
                    config.DataSource.MaxItems = GetInt(dsKey, nameof(config.DataSource.MaxItems), 100);
                }
            }

            // Load Engine configuration
            using (var engKey = key.OpenSubKey(EngineKey))
            {
                if (engKey != null)
                {
                    config.Engine.Provider = (InferenceProvider)GetInt(engKey, nameof(config.Engine.Provider), (int)InferenceProvider.Local);
                    config.Engine.ModelId = GetString(engKey, nameof(config.Engine.ModelId));
                    config.Engine.ApiKey = GetString(engKey, nameof(config.Engine.ApiKey));
                    config.Engine.SystemPrompt = GetString(engKey, nameof(config.Engine.SystemPrompt));
                    config.Engine.Task = (ModelTask)GetInt(engKey, nameof(config.Engine.Task), (int)ModelTask.ImageToText);
                    config.Engine.ConfidenceThreshold = GetInt(engKey, nameof(config.Engine.ConfidenceThreshold), 50);
                    config.Engine.Device = GetString(engKey, nameof(config.Engine.Device), "cpu");
                    config.Engine.ModelsPath = GetString(engKey, nameof(config.Engine.ModelsPath));
                }
            }

            logger.LogInfo("Configuration loaded successfully from registry");
        }
        catch (Exception ex)
        {
            logger.LogError("Failed to load configuration from registry", ex);
        }

        return config;
    }

    /// <summary>
    /// Save configuration to Windows Registry
    /// </summary>
    public static void Save(SessionConfig session)
    {
        var logger = LoggerFactory.GetLogger();

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            if (key == null)
            {
                logger.LogError("Failed to create registry key");
                return;
            }

            // Save DataSource configuration
            using (var dsKey = key.CreateSubKey(DataSourceKey))
            {
                if (dsKey != null)
                {
                    SetInt(dsKey, nameof(session.DataSource.Type), (int)session.DataSource.Type);
                    SetString(dsKey, nameof(session.DataSource.LocalPath), session.DataSource.LocalPath);
                    SetBool(dsKey, nameof(session.DataSource.LocalRecursive), session.DataSource.LocalRecursive);
                    
                    // Daminion settings
                    SetString(dsKey, nameof(session.DataSource.DaminionUrl), session.DataSource.DaminionUrl);
                    SetString(dsKey, nameof(session.DataSource.DaminionUser), session.DataSource.DaminionUser);
                    SetString(dsKey, nameof(session.DataSource.DaminionPassword), session.DataSource.DaminionPassword);
                    SetInt(dsKey, nameof(session.DataSource.DaminionScope), (int)session.DataSource.DaminionScope);
                    SetString(dsKey, nameof(session.DataSource.DaminionCatalogId), session.DataSource.DaminionCatalogId);
                    SetString(dsKey, nameof(session.DataSource.CurrentCollectionId), session.DataSource.CurrentCollectionId);
                    SetString(dsKey, nameof(session.DataSource.DaminionSavedSearch), session.DataSource.DaminionSavedSearch);
                    SetString(dsKey, nameof(session.DataSource.DaminionSavedSearchId), session.DataSource.DaminionSavedSearchId);
                    SetString(dsKey, nameof(session.DataSource.DaminionCollectionId), session.DataSource.DaminionCollectionId);
                    SetBool(dsKey, nameof(session.DataSource.DaminionUntaggedKeywords), session.DataSource.DaminionUntaggedKeywords);
                    SetBool(dsKey, nameof(session.DataSource.DaminionUntaggedCategories), session.DataSource.DaminionUntaggedCategories);
                    SetBool(dsKey, nameof(session.DataSource.DaminionUntaggedDescription), session.DataSource.DaminionUntaggedDescription);
                    SetString(dsKey, nameof(session.DataSource.DaminionSearchTerm), session.DataSource.DaminionSearchTerm);
                    SetInt(dsKey, nameof(session.DataSource.StatusFilter), (int)session.DataSource.StatusFilter);
                    SetInt(dsKey, nameof(session.DataSource.MaxItems), session.DataSource.MaxItems);
                }
            }

            // Save Engine configuration
            using (var engKey = key.CreateSubKey(EngineKey))
            {
                if (engKey != null)
                {
                    SetInt(engKey, nameof(session.Engine.Provider), (int)session.Engine.Provider);
                    SetString(engKey, nameof(session.Engine.ModelId), session.Engine.ModelId);
                    SetString(engKey, nameof(session.Engine.ApiKey), session.Engine.ApiKey);
                    SetString(engKey, nameof(session.Engine.SystemPrompt), session.Engine.SystemPrompt);
                    SetInt(engKey, nameof(session.Engine.Task), (int)session.Engine.Task);
                    SetInt(engKey, nameof(session.Engine.ConfidenceThreshold), session.Engine.ConfidenceThreshold);
                    SetString(engKey, nameof(session.Engine.Device), session.Engine.Device);
                    SetString(engKey, nameof(session.Engine.ModelsPath), session.Engine.ModelsPath);
                }
            }

            logger.LogInfo("Configuration saved successfully to registry");
        }
        catch (Exception ex)
        {
            logger.LogError("Failed to save configuration to registry", ex);
        }
    }

    // Helper methods for registry access
    private static string GetString(RegistryKey key, string name, string defaultValue = "")
    {
        return key.GetValue(name) as string ?? defaultValue;
    }

    private static int GetInt(RegistryKey key, string name, int defaultValue = 0)
    {
        return key.GetValue(name) as int? ?? defaultValue;
    }

    private static bool GetBool(RegistryKey key, string name, bool defaultValue = false)
    {
        return (key.GetValue(name) as int? ?? (defaultValue ? 1 : 0)) == 1;
    }

    private static void SetString(RegistryKey key, string name, string value)
    {
        key.SetValue(name, value ?? string.Empty, RegistryValueKind.String);
    }

    private static void SetInt(RegistryKey key, string name, int value)
    {
        key.SetValue(name, value, RegistryValueKind.DWord);
    }

    private static void SetBool(RegistryKey key, string name, bool value)
    {
        key.SetValue(name, value ? 1 : 0, RegistryValueKind.DWord);
    }
}
