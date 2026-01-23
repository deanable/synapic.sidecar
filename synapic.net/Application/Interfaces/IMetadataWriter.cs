using synapic.net.Domain.Models;

namespace synapic.net.Application.Interfaces;

/// <summary>
/// Interface for metadata writers (EXIF/IPTC or Daminion API)
/// </summary>
public interface IMetadataWriter
{
    /// <summary>
    /// Write metadata tags to a media item
    /// </summary>
    /// <param name="item">Media item to update</param>
    /// <param name="category">Category/subject to write</param>
    /// <param name="keywords">Keywords/tags to write</param>
    /// <param name="description">Description/caption to write</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if successful</returns>
    Task<bool> WriteMetadataAsync(
        MediaItem item,
        string category,
        List<string> keywords,
        string description,
        CancellationToken cancellationToken = default);
}
