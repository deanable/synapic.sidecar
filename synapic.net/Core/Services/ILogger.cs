using System;

namespace synapic.net.Core.Services;

/// <summary>
/// Centralized logging interface for the application
/// </summary>
public interface ILogger
{
    /// <summary>
    /// Log an informational message
    /// </summary>
    void LogInfo(string message);

    /// <summary>
    /// Log a warning message
    /// </summary>
    void LogWarning(string message);

    /// <summary>
    /// Log an error message with optional exception
    /// </summary>
    void LogError(string message, Exception? ex = null);

    /// <summary>
    /// Log a debug message
    /// </summary>
    void LogDebug(string message);
}
