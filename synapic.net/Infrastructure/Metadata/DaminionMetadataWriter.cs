using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Daminion;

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
                Console.WriteLine("Failed to authenticate with Daminion");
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
                Console.WriteLine($"[DAMINION] Updated metadata for item {item.DaminionItemId}");
                if (!string.IsNullOrEmpty(category))
                    Console.WriteLine($"  Category: {category}");
                if (keywords.Count > 0)
                    Console.WriteLine($"  Keywords: {string.Join(", ", keywords)}");
                if (!string.IsNullOrEmpty(description))
                    Console.WriteLine($"  Description: {description.Substring(0, Math.Min(50, description.Length))}...");
            }

            return success;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to update Daminion metadata: {ex.Message}");
            return false;
        }
    }
}
