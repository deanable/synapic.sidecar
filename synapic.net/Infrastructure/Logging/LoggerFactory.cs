namespace synapic.net.Infrastructure.Logging;

/// <summary>
/// Factory for creating logger instances
/// </summary>
public static class LoggerFactory
{
    private static Core.Services.ILogger? _instance;
    private static readonly object _lock = new object();

    /// <summary>
    /// Get the singleton logger instance
    /// </summary>
    public static Core.Services.ILogger GetLogger()
    {
        if (_instance == null)
        {
            lock (_lock)
            {
                if (_instance == null)
                {
                    _instance = new FileLogger();
                }
            }
        }
        return _instance;
    }

    /// <summary>
    /// Set a custom logger instance (useful for testing)
    /// </summary>
    public static void SetLogger(Core.Services.ILogger logger)
    {
        lock (_lock)
        {
            _instance = logger;
        }
    }
}
