namespace synapic.net.Domain.Models;

/// <summary>
/// Represents structured tag data extracted from inference results
/// </summary>
public class TagData
{
    /// <summary>
    /// Category/subject tag (single value)
    /// </summary>
    public string Category { get; set; } = string.Empty;
    
    /// <summary>
    /// Keywords/tags (multiple values)
    /// </summary>
    public List<string> Keywords { get; set; } = new();
    
    /// <summary>
    /// Description/caption (long text)
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Confidence scores for keywords (if available)
    /// </summary>
    public Dictionary<string, float> KeywordScores { get; set; } = new();
    
    /// <summary>
    /// Confidence score for category (if available)
    /// </summary>
    public float? CategoryScore { get; set; }
}
