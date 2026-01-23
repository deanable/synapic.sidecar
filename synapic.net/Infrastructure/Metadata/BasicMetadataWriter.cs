using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;

namespace synapic.net.Infrastructure.Metadata;

/// <summary>
/// Basic metadata writer for local files using EXIF/IPTC
/// TODO: Implement proper EXIF/IPTC writing with MetadataExtractor or ExifTool
/// For now, this is a stub that logs what would be written
/// </summary>
public class BasicMetadataWriter : IMetadataWriter
{
    public Task<bool> WriteMetadataAsync(
        MediaItem item,
        string category,
        List<string> keywords,
        string description,
        CancellationToken cancellationToken = default)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));

        // Validate file exists
        if (item.IsLocal && !string.IsNullOrEmpty(item.FilePath))
        {
            if (!File.Exists(item.FilePath))
            {
                Console.WriteLine($"File not found: {item.FilePath}");
                return Task.FromResult(false);
            }

            // TODO: Implement actual EXIF/IPTC writing
            // For now, just log what we would write
            Console.WriteLine($"[METADATA] Writing to: {item.FileName}");
            if (!string.IsNullOrEmpty(category))
                Console.WriteLine($"  Category: {category}");
            if (keywords.Any())
                Console.WriteLine($"  Keywords: {string.Join(", ", keywords)}");
            if (!string.IsNullOrEmpty(description))
                Console.WriteLine($"  Description: {description.Substring(0, Math.Min(50, description.Length))}...");

            // Simulate success for testing
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }
}
