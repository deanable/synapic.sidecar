using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Core.ML;
using synapic.net.Domain.Enums;
using synapic.net.Domain.Models;

namespace synapic.net.Infrastructure.Inference;

/// <summary>
/// Local inference engine using TorchSharp with .pt models
/// Wraps the existing Core.ML.InferenceEngine
/// </summary>
public class LocalTorchSharpEngine : IInferenceEngine
{
    private InferenceEngine? _engine;
    private string? _modelDir;
    private bool _disposed;

    public bool IsInitialized => _engine != null;

    public async Task InitializeAsync(EngineConfig config, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.ModelId))
            throw new ArgumentException("Model ID is required", nameof(config));

        // Model ID for local inference is the folder name in the models directory
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        _modelDir = Path.Combine(baseDir, "models", config.ModelId);

        if (!Directory.Exists(_modelDir))
            throw new DirectoryNotFoundException($"Model directory not found: {_modelDir}");

        // Load model on thread pool to avoid blocking
        await Task.Run(() =>
        {
            _engine = new InferenceEngine(_modelDir);
            _engine.Load();
        }, cancellationToken);
    }

    public async Task<InferenceResult> InferAsync(
        string imagePath,
        EngineConfig config,
        CancellationToken cancellationToken = default)
    {
        if (_engine == null)
            throw new InvalidOperationException("Engine not initialized. Call InitializeAsync first.");

        if (!File.Exists(imagePath))
            throw new FileNotFoundException($"Image not found: {imagePath}");

        var stopwatch = Stopwatch.StartNew();

        // Run inference on thread pool
        var predictions = await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _engine.Predict(imagePath, topK: 5);
        }, cancellationToken);

        stopwatch.Stop();

        // Convert predictions to expected format for TagExtractor
        // For image classification, we need List<Dictionary<string, object>>
        var rawOutput = predictions.Select(p => new Dictionary<string, object>
        {
            ["label"] = p.Label,
            ["score"] = p.Confidence
        }).ToList();

        return new InferenceResult
        {
            RawOutput = rawOutput,
            Task = config.Task,
            ModelId = config.ModelId,
            InferenceTimeMs = stopwatch.ElapsedMilliseconds
        };
    }

    public void Dispose()
    {
        if (_disposed) return;

        _engine?.Dispose();
        _engine = null;
        _disposed = true;
    }
}
