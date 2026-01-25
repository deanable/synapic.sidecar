using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Daminion;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.Infrastructure.Metadata;

/// <summary>
/// Metadata writer for Daminion DAM items
/// </summary>
public class DaminionMetadataWriter : IMetadataWriter
{
    private readonly string _daminionUrl;
    private readonly string _daminionUser;
    private readonly string _daminionPassword;

    public DaminionMetadataWriter(string url, string user, string password)
    {
        _daminionUrl = url;
        _daminionUser = user;
        _daminionPassword = password;
    }

    public async Task<bool> WriteMetadataAsync(
        MediaItem item,
        string category,
        List<string> keywords,
        string description,
        CancellationToken cancellationToken = default)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        if (item.IsLocal) return false;  // Only works for Daminion items
        if (!item.DaminionItemId.HasValue) return false;

        try
        {
            using var client = new DaminionClient(_daminionUrl, _daminionUser, _daminionPassword);

            // Authenticate
            if (!await client.AuthenticateAsync())
            {
                LoggerFactory.GetLogger().LogError("Failed to authenticate with Daminion");
                return false;
            }

            // Update metadata
            var success = await client.UpdateItemMetadataAsync(
                item.DaminionItemId.Value,
                category,
                keywords,
                description);

            if (success)
            {
                var logger = LoggerFactory.GetLogger();
                logger.LogInfo($"[DAMINION] Updated metadata for item {item.DaminionItemId}");
                if (!string.IsNullOrEmpty(category))
                    logger.LogInfo($"  Category: {category}");
                if (keywords.Count > 0)
                    logger.LogInfo($"  Keywords: {string.Join(", ", keywords)}");
                if (!string.IsNullOrEmpty(description))
                    logger.LogInfo($"  Description: {description.Substring(0, Math.Min(50, description.Length))}...");
            }

            return success;
        }
        catch (Exception ex)
        {
            LoggerFactory.GetLogger().LogError("Failed to update Daminion metadata", ex);
            return false;
        }
    }
}
