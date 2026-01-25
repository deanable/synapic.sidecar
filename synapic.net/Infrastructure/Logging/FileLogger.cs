using System;
using System.IO;

namespace synapic.net.Infrastructure.Logging;

/// <summary>
/// File-based logger implementation
/// Writes timestamped log entries to daily log files
/// </summary>
public class FileLogger : Core.Services.ILogger
{
    private readonly string _logDirectory;
    private readonly object _lockObject = new object();

    public FileLogger(string? logDirectory = null)
    {
        _logDirectory = logDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
        
        // Ensure log directory exists
        if (!Directory.Exists(_logDirectory))
        {
            Directory.CreateDirectory(_logDirectory);
        }
    }

    public void LogInfo(string message)
    {
        WriteLog("INFO", message);
    }

    public void LogWarning(string message)
    {
        WriteLog("WARN", message);
    }

    public void LogError(string message, Exception? ex = null)
    {
        var fullMessage = ex != null ? $"{message}\nException: {ex}" : message;
        WriteLog("ERROR", fullMessage);
    }

    public void LogDebug(string message)
    {
        WriteLog("DEBUG", message);
    }

    private void WriteLog(string level, string message)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logEntry = $"[{timestamp}] [{level}] {message}";
            var logFileName = $"synapic_{DateTime.Now:yyyy-MM-dd}.log";
            var logFilePath = Path.Combine(_logDirectory, logFileName);

            lock (_lockObject)
            {
                File.AppendAllText(logFilePath, logEntry + Environment.NewLine);
            }
        }
        catch
        {
            // Silently fail - logging should never crash the application
        }
    }
}
