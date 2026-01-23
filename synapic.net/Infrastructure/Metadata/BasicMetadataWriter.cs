using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;

namespace synapic.net.Infrastructure.Metadata;

/// <summary>
/// Basic metadata writer stub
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
        Console.WriteLine($"[BasicMetadataWriter] Would write to {item.FileName}:");
        Console.WriteLine($"  Category: {category}");
        Console.WriteLine($"  Keywords: {string.Join(", ", keywords)}");
        Console.WriteLine($"  Description: {description}");
        return Task.FromResult(true);
    }
}
