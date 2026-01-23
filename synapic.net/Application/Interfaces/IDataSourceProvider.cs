using synapic.net.Domain.Models;
using synapic.net.Application.Configuration;

namespace synapic.net.Application.Interfaces;

/// <summary>
/// Interface for data source providers (local filesystem or Daminion)
/// </summary>
public interface IDataSourceProvider
{
    /// <summary>
    /// Fetch items from the configured data source
    /// </summary>
    /// <param name="config">Data source configuration</param>
    /// <param name="progress">Progress reporter for item count</param>
    /// <param name="cancellationToken">Cancellation token for abort</param>
    /// <returns>List of media items to process</returns>
    Task<List<MediaItem>> FetchItemsAsync(
        DataSourceConfig config,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get count of items that match the current configuration
    /// </summary>
    /// <param name="config">Data source configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Item count</returns>
    Task<int> GetItemCountAsync(
        DataSourceConfig config,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Test connection to the data source
    /// </summary>
    /// <param name="config">Data source configuration</param>
    /// <returns>True if connection succeeded</returns>
    Task<bool> TestConnectionAsync(DataSourceConfig config);
}
