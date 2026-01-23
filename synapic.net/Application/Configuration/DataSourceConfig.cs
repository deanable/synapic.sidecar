using synapic.net.Domain.Enums;

namespace synapic.net.Application.Configuration;

/// <summary>
/// Configuration for data source (local or Daminion)
/// </summary>
public class DataSourceConfig
{
    /// <summary>
    /// Type of data source
    /// </summary>
    public DataSourceType Type { get; set; } = DataSourceType.Local;
    
    // ========================================================================
    // LOCAL FILESYSTEM CONFIGURATION
    // ========================================================================
    
    /// <summary>
    /// Path to local folder containing images
    /// </summary>
    public string LocalPath { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether to scan subfolders recursively
    /// </summary>
    public bool LocalRecursive { get; set; } = false;
    
    // ========================================================================
    // DAMINION DAM CONFIGURATION
    // ========================================================================
    
    /// <summary>
    /// Daminion server base URL
    /// </summary>
    public string DaminionUrl { get; set; } = string.Empty;
    
    /// <summary>
    /// Daminion username
    /// </summary>
    public string DaminionUser { get; set; } = string.Empty;
    
    /// <summary>
    /// Daminion password
    /// </summary>
    public string DaminionPassword { get; set; } = string.Empty;
    
    /// <summary>
    /// Query scope (all, selection, collection, saved search, search)
    /// </summary>
    public DaminionScope DaminionScope { get; set; } = DaminionScope.All;
    
    /// <summary>
    /// Display name of catalog/collection
    /// </summary>
    public string DaminionCatalogId { get; set; } = string.Empty;
    
    /// <summary>
    /// Internal ID for collection
    /// </summary>
    public string CurrentCollectionId { get; set; } = string.Empty;
    
    /// <summary>
    /// Display name of saved search
    /// </summary>
    public string DaminionSavedSearch { get; set; } = string.Empty;
    
    /// <summary>
    /// Internal ID of saved search
    /// </summary>
    public string DaminionSavedSearchId { get; set; } = string.Empty;
    
    /// <summary>
    /// Internal ID or access code for collection
    /// </summary>
    public string DaminionCollectionId { get; set; } = string.Empty;
    
    /// <summary>
    /// Filter for items missing keywords
    /// </summary>
    public bool DaminionUntaggedKeywords { get; set; } = false;
    
    /// <summary>
    /// Filter for items missing categories
    /// </summary>
    public bool DaminionUntaggedCategories { get; set; } = false;
    
    /// <summary>
    /// Filter for items missing descriptions
    /// </summary>
    public bool DaminionUntaggedDescription { get; set; } = false;
    
    /// <summary>
    /// Free-text search term
    /// </summary>
    public string DaminionSearchTerm { get; set; } = string.Empty;
    
    /// <summary>
    /// Item status filter
    /// </summary>
    public ItemStatusFilter StatusFilter { get; set; } = ItemStatusFilter.All;
    
    /// <summary>
    /// Maximum number of items to process (0 = unlimited)
    /// </summary>
    public int MaxItems { get; set; } = 100;
}
