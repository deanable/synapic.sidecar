using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Logging;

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
        var logger = LoggerFactory.GetLogger();
        logger.LogInfo($"[BasicMetadataWriter] Would write to {item.FileName}:");
        logger.LogInfo($"  Category: {category}");
        logger.LogInfo($"  Keywords: {string.Join(", ", keywords)}");
        logger.LogInfo($"  Description: {description}");
        return Task.FromResult(true);
    }
}
