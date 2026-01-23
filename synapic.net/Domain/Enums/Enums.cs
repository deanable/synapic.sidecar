namespace synapic.net.Domain.Enums;

/// <summary>
/// Type of data source for retrieving images
/// </summary>
public enum DataSourceType
{
    /// <summary>Local filesystem</summary>
    Local,
    
    /// <summary>Daminion Digital Asset Management system</summary>
    Daminion
}

/// <summary>
/// AI inference provider type
/// </summary>
public enum InferenceProvider
{
    /// <summary>Local inference using TorchSharp with .pt models</summary>
    Local,
    
    /// <summary>HuggingFace Inference API</summary>
    HuggingFace,
    
    /// <summary>OpenRouter API for LLM-based inference</summary>
    OpenRouter
}

/// <summary>
/// Model task type for AI inference
/// </summary>
public enum ModelTask
{
    /// <summary>Standard image classification with pre-trained categories</summary>
    ImageClassification,
    
    /// <summary>Zero-shot classification with custom candidate labels</summary>
    ZeroShotClassification,
    
    /// <summary>Image captioning / description generation</summary>
    ImageToText,
    
    /// <summary>Vision-Language Model with structured input/output</summary>
    ImageTextToText
}

/// <summary>
/// Processing status for individual items
/// </summary>
public enum ProcessingStatus
{
    /// <summary>Item queued for processing</summary>
    Pending,
    
    /// <summary>Currently being processed</summary>
    Processing,
    
    /// <summary>Successfully processed</summary>
    Success,
    
    /// <summary>Processing failed</summary>
    Failed
}

/// <summary>
/// Daminion item status filter
/// </summary>
public enum ItemStatusFilter
{
    /// <summary>All items regardless of status</summary>
    All,
    
    /// <summary>Approved/flagged items only</summary>
    Approved,
    
    /// <summary>Rejected items only</summary>
    Rejected,
    
    /// <summary>Unassigned/unflagged items only</summary>
    Unassigned
}

/// <summary>
/// Daminion query scope
/// </summary>
public enum DaminionScope
{
    /// <summary>All items in catalog</summary>
    All,
    
    /// <summary>User's current selection</summary>
    Selection,
    
    /// <summary>Specific shared collection</summary>
    Collection,
    
    /// <summary>Specific saved search</summary>
    SavedSearch,
    
    /// <summary>Keyword search query</summary>
    Search
}
