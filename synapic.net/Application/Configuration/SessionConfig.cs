using synapic.net.Domain.Models;

namespace synapic.net.Application.Configuration;

/// <summary>
/// Main session configuration and runtime state
/// </summary>
public class SessionConfig
{
    /// <summary>
    /// Data source configuration
    /// </summary>
    public DataSourceConfig DataSource { get; set; } = new();
    
    /// <summary>
    /// Engine configuration
    /// </summary>
    public EngineConfig Engine { get; set; } = new();
    
    // ========================================================================
    // RUNTIME STATISTICS
    // ========================================================================
    
    /// <summary>
    /// Whether processing is currently running
    /// </summary>
    public bool IsProcessing { get; set; } = false;
    
    /// <summary>
    /// Total number of items queued for processing
    /// </summary>
    public int TotalItems { get; set; } = 0;
    
    /// <summary>
    /// Number of items successfully processed
    /// </summary>
    public int ProcessedItems { get; set; } = 0;
    
    /// <summary>
    /// Number of items that failed processing
    /// </summary>
    public int FailedItems { get; set; } = 0;
    
    /// <summary>
    /// Processing results
    /// </summary>
    public List<ProcessingResult> Results { get; set; } = new();
    
    /// <summary>
    /// Reset statistics to zero (called before starting new processing job)
    /// </summary>
    public void ResetStatistics()
    {
        TotalItems = 0;
        ProcessedItems = 0;
        FailedItems = 0;
        Results.Clear();
    }
}
