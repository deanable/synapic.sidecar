using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;

namespace synapic.net.Infrastructure.DataSources;

/// <summary>
/// Data source provider for local filesystem
/// </summary>
public class LocalFileSystemProvider : IDataSourceProvider
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".tif", ".tiff", ".bmp"
    };

    public async Task<List<MediaItem>> FetchItemsAsync(
        DataSourceConfig config,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.LocalPath))
            throw new ArgumentException("Local path is required", nameof(config));

        var directory = new DirectoryInfo(config.LocalPath);
        if (!directory.Exists)
            throw new DirectoryNotFoundException($"Directory not found: {config.LocalPath}");

        // Run directory scan on thread pool to avoid blocking
        return await Task.Run(() =>
        {
            var files = config.LocalRecursive
                ? directory.EnumerateFiles("*.*", SearchOption.AllDirectories)
                : directory.EnumerateFiles("*.*", SearchOption.TopDirectoryOnly);

            var mediaItems = new List<MediaItem>();
            var count = 0;

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!SupportedExtensions.Contains(file.Extension))
                    continue;

                mediaItems.Add(new MediaItem
                {
                    Id = Guid.NewGuid().ToString(),
                    FilePath = file.FullName,
                    FileName = file.Name,
                    IsLocal = true
                });

                count++;
                progress?.Report(count);
            }

            return mediaItems;
        }, cancellationToken);
    }

    public async Task<int> GetItemCountAsync(
        DataSourceConfig config,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.LocalPath))
            return 0;

        var directory = new DirectoryInfo(config.LocalPath);
        if (!directory.Exists)
            return 0;

        return await Task.Run(() =>
        {
            var files = config.LocalRecursive
                ? directory.EnumerateFiles("*.*", SearchOption.AllDirectories)
                : directory.EnumerateFiles("*.*", SearchOption.TopDirectoryOnly);

            return files.Count(f => SupportedExtensions.Contains(f.Extension));
        }, cancellationToken);
    }

    public Task<bool> TestConnectionAsync(DataSourceConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.LocalPath))
            return Task.FromResult(false);

        return Task.FromResult(Directory.Exists(config.LocalPath));
    }
}
