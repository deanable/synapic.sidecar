using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Daminion;

namespace synapic.net.Infrastructure.DataSources;

/// <summary>
/// Data source provider for Daminion DAM
/// </summary>
public class DaminionDataSourceProvider : IDataSourceProvider
{
    public async Task<List<MediaItem>> FetchItemsAsync(
        DataSourceConfig config,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var client = new DaminionClient(
            config.DaminionUrl,
            config.DaminionUser,
            config.DaminionPassword);

        // Authenticate
        if (!await client.AuthenticateAsync())
            throw new InvalidOperationException("Failed to authenticate with Daminion server");

        // Get items from collection
        if (string.IsNullOrEmpty(config.DaminionCollectionId))
            throw new ArgumentException("Collection ID is required");

        if (!int.TryParse(config.DaminionCollectionId, out var collectionId))
            throw new ArgumentException("Invalid collection ID");

        var maxItems = config.MaxItems > 0 ? config.MaxItems : 100;
        var daminionItems = await client.GetItemsAsync(collectionId, maxItems);

        // Convert to MediaItems
        var mediaItems = new List<MediaItem>();
        var tempDir = Path.Combine(Path.GetTempPath(), "synapic_daminion");
        Directory.CreateDirectory(tempDir);

        foreach (var item in daminionItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Download thumbnail for processing
            var thumbnailBytes = await client.GetThumbnailAsync(item.Id);
            string? thumbnailPath = null;

            if (thumbnailBytes != null)
            {
                thumbnailPath = Path.Combine(tempDir, $"{item.Id}.jpg");
                await File.WriteAllBytesAsync(thumbnailPath, thumbnailBytes, cancellationToken);
            }

            mediaItems.Add(new MediaItem
            {
                Id = item.Id.ToString(),
                FilePath = thumbnailPath,  // Use thumbnail for inference
                FileName = item.FileName,
                IsLocal = false,
                DaminionItemId = item.Id,
                Metadata = new Dictionary<string, object>
                {
                    ["OriginalPath"] = item.FilePath ?? ""
                }
            });

            progress?.Report(mediaItems.Count);
        }

        return mediaItems;
    }

    public async Task<int> GetItemCountAsync(
        DataSourceConfig config,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = new DaminionClient(
                config.DaminionUrl,
                config.DaminionUser,
                config.DaminionPassword);

            if (!await client.AuthenticateAsync())
                return 0;

            var collections = await client.GetCollectionsAsync();
            
            if (string.IsNullOrEmpty(config.DaminionCollectionId))
                return collections.Sum(c => c.ItemCount);

            if (int.TryParse(config.DaminionCollectionId, out var collectionId))
            {
                var collection = collections.FirstOrDefault(c => c.Id == collectionId);
                return collection?.ItemCount ?? 0;
            }

            return 0;
        }
        catch
        {
            return 0;
        }
    }

    public async Task<bool> TestConnectionAsync(DataSourceConfig config)
    {
        try
        {
            using var client = new DaminionClient(
                config.DaminionUrl,
                config.DaminionUser,
                config.DaminionPassword);

            return await client.AuthenticateAsync();
        }
        catch
        {
            return false;
        }
    }
}
