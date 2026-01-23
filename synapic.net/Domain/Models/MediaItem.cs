namespace synapic.net.Domain.Models;

/// <summary>
/// Represents a single media item (image) to be processed
/// </summary>
public class MediaItem
{
    /// <summary>
    /// Unique identifier for the item
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// Full path to the image file (for local images)
    /// </summary>
    public string? FilePath { get; set; }
    
    /// <summary>
    /// File name without path
    /// </summary>
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>
    /// Path to downloaded thumbnail (for Daminion items)
    /// </summary>
    public string? ThumbnailPath { get; set; }
    
    /// <summary>
    /// Whether this is a local file (true) or Daminion item (false)
    /// </summary>
    public bool IsLocal { get; set; }
    
    /// <summary>
    /// Daminion item ID (if applicable)
    /// </summary>
    public int? DaminionItemId { get; set; }
    
    /// <summary>
    /// Additional metadata from source system
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}
