using synapic.net.Domain.Enums;

namespace synapic.net.Domain.Models;

/// <summary>
/// Represents the result of processing a single media item
/// </summary>
public class ProcessingResult
{
    /// <summary>
    /// The media item that was processed
    /// </summary>
    public MediaItem MediaItem { get; set; } = null!;
    
    /// <summary>
    /// Processing status
    /// </summary>
    public ProcessingStatus Status { get; set; }
    
    /// <summary>
    /// Extracted category/subject
    /// </summary>
    public string Category { get; set; } = string.Empty;
    
    /// <summary>
    /// Extracted keywords/tags
    /// </summary>
    public List<string> Keywords { get; set; } = new();
    
    /// <summary>
    /// Extracted description/caption
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Error message (if failed)
    /// </summary>
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// Time taken to process this item (milliseconds)
    /// </summary>
    public long ProcessingTimeMs { get; set; }
    
    /// <summary>
    /// Timestamp when processing completed
    /// </summary>
    public DateTime ProcessedAt { get; set; }
}
