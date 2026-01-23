using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Enums;
using synapic.net.Domain.Models;

namespace synapic.net.Application.Services;

/// <summary>
/// Orchestrates the processing pipeline
/// Coordinates data source, inference engine, tag extraction, and metadata writing
/// </summary>
public class ProcessingOrchestrator
{
    private readonly IDataSourceProvider _dataSourceProvider;
    private readonly IInferenceEngine _inferenceEngine;
    private readonly ITagExtractor _tagExtractor;
    private readonly IMetadataWriter _metadataWriter;

    public ProcessingOrchestrator(
        IDataSourceProvider dataSourceProvider,
        IInferenceEngine inferenceEngine,
        ITagExtractor tagExtractor,
        IMetadataWriter metadataWriter)
    {
        _dataSourceProvider = dataSourceProvider ?? throw new ArgumentNullException(nameof(dataSourceProvider));
        _inferenceEngine = inferenceEngine ?? throw new ArgumentNullException(nameof(inferenceEngine));
        _tagExtractor = tagExtractor ?? throw new ArgumentNullException(nameof(tagExtractor));
        _metadataWriter = metadataWriter ?? throw new ArgumentNullException(nameof(metadataWriter));
    }

    /// <summary>
    /// Process a batch of items
    /// </summary>
    public async Task<List<ProcessingResult>> ProcessAsync(
        SessionConfig session,
        Action<string>? onLog = null,
        IProgress<(int current, int total, float percentage)>? onProgress = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ProcessingResult>();

        try
        {
            // Reset statistics
            session.ResetStatistics();
            session.IsProcessing = true;

            onLog?.Invoke("Starting processing job...");

            // Stage 1: Fetch items
            onLog?.Invoke($"Fetching items from {session.DataSource.Type}...");
            var items = await _dataSourceProvider.FetchItemsAsync(
                session.DataSource,
                progress: new Progress<int>(count => onLog?.Invoke($"Found {count} items...")),
                cancellationToken);

            if (items.Count == 0)
            {
                onLog?.Invoke("No items found to process.");
                return results;
            }

            session.TotalItems = items.Count;
            onLog?.Invoke($"Found {items.Count} items to process.");

            // Stage 2: Initialize model (for local inference)
            if (session.Engine.Provider == InferenceProvider.Local)
            {
                onLog?.Invoke($"Loading model: {session.Engine.ModelId}...");
                await _inferenceEngine.InitializeAsync(session.Engine, cancellationToken);
                onLog?.Invoke("Model loaded successfully.");
            }

            // Stage 3: Process each item
            float threshold = session.Engine.ConfidenceThreshold / 100.0f;

            for (int i = 0; i < items.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = items[i];
                var itemStopwatch = Stopwatch.StartNew();

                try
                {
                    onLog?.Invoke($"Processing: {item.FileName}...");

                    // Run inference
                    var inferenceResult = await _inferenceEngine.InferAsync(
                        item.FilePath ?? "",
                        session.Engine,
                        cancellationToken);

                    // Extract tags
                    var tagData = _tagExtractor.ExtractTags(inferenceResult, threshold);

                    // Write metadata
                    var success = await _metadataWriter.WriteMetadataAsync(
                        item,
                        tagData.Category,
                        tagData.Keywords,
                        tagData.Description,
                        cancellationToken);

                    itemStopwatch.Stop();

                    // Create result
                    var result = new ProcessingResult
                    {
                        MediaItem = item,
                        Status = success ? ProcessingStatus.Success : ProcessingStatus.Failed,
                        Category = tagData.Category,
                        Keywords = tagData.Keywords,
                        Description = tagData.Description,
                        ProcessingTimeMs = itemStopwatch.ElapsedMilliseconds,
                        ProcessedAt = DateTime.Now
                    };

                    results.Add(result);
                    session.Results.Add(result);
                    session.ProcessedItems++;

                    var tagsPreview = $"Cat: {tagData.Category}, Kws: {tagData.Keywords.Count}, Desc: {(tagData.Description.Length > 30 ? tagData.Description.Substring(0, 30) + "..." : tagData.Description)}";
                    onLog?.Invoke($"  Result: {tagsPreview}");
                }
                catch (Exception ex)
                {
                    itemStopwatch.Stop();

                    var result = new ProcessingResult
                    {
                        MediaItem = item,
                        Status = ProcessingStatus.Failed,
                        ErrorMessage = ex.Message,
                        ProcessingTimeMs = itemStopwatch.ElapsedMilliseconds,
                        ProcessedAt = DateTime.Now
                    };

                    results.Add(result);
                    session.Results.Add(result);
                    session.FailedItems++;

                    onLog?.Invoke($"  Error: {ex.Message}");
                }

                // Update progress
                float percentage = (i + 1) / (float)items.Count;
                onProgress?.Report((i + 1, items.Count, percentage));
            }

            onLog?.Invoke($"Processing complete. Success: {session.ProcessedItems}, Failed: {session.FailedItems}");
        }
        catch (OperationCanceledException)
        {
            onLog?.Invoke("Processing cancelled by user.");
        }
        catch (Exception ex)
        {
            onLog?.Invoke($"Fatal error: {ex.Message}");
            throw;
        }
        finally
        {
            session.IsProcessing = false;
        }

        return results;
    }
}
