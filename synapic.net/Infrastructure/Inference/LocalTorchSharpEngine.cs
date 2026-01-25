using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Core.ML;
using synapic.net.Domain.Enums;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.Infrastructure.Inference;

/// <summary>
/// Local inference engine using TorchSharp with .pt models
/// Wraps the existing Core.ML.InferenceEngine and auto-detects task type from model config
/// </summary>
public class LocalTorchSharpEngine : IInferenceEngine
{
    private InferenceEngine? _legacyEngine;
    private BlipInferenceEngine? _blipEngine;
    private string? _modelDir;
    private bool _disposed;

    public bool IsInitialized => _legacyEngine != null || (_blipEngine != null && _blipEngine.IsInitialized);

    public async Task InitializeAsync(EngineConfig config, CancellationToken cancellationToken = default)
    {
        // 1. Resolve Model Directory
        if (string.IsNullOrWhiteSpace(config.ModelId))
            throw new ArgumentException("Model ID is required", nameof(config));

        var logger = LoggerFactory.GetLogger();

        // Use custom models path if set, otherwise use default
        if (!string.IsNullOrWhiteSpace(config.ModelsPath))
        {
            _modelDir = Path.Combine(config.ModelsPath, config.ModelId);
        }
        else
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _modelDir = Path.Combine(baseDir, "models", config.ModelId);
        }

        if (!Directory.Exists(_modelDir))
            throw new DirectoryNotFoundException($"Model directory not found: {_modelDir}");

        logger.LogInfo($"Loading model from: {_modelDir}");

        // 2. Auto-detect task type
        var detectedTask = DetectTaskType(_modelDir);
        if (detectedTask.HasValue)
        {
            config.Task = detectedTask.Value;
            logger.LogInfo($"Auto-detected task type: {detectedTask.Value}");
        }
        else
        {
            logger.LogWarning($"Could not auto-detect task type, using configured: {config.Task}");
        }

        // 3. Initialize appropriate engine
        if (config.Task == ModelTask.ImageToText)
        {
            logger.LogInfo("Initializing BLIP Engine for Image Captioning...");
            _blipEngine = new BlipInferenceEngine();
            // BlipEngine handles its own loading on thread pool if needed, but we await it here
            await _blipEngine.InitializeAsync(config, cancellationToken);
        }
        else
        {
            logger.LogInfo("Initializing Standard Classification Engine...");
            // Load legacy model on thread pool
            await Task.Run(() =>
            {
                _legacyEngine = new InferenceEngine(_modelDir);
                _legacyEngine.Load();
            }, cancellationToken);
        }

        logger.LogInfo("Model loaded successfully");
    }

    /// <summary>
    /// Auto-detect task type from model config.json
    /// Supports multi-modal models by checking architectures and pipeline tags
    /// </summary>
    private ModelTask? DetectTaskType(string modelDir)
    {
        try
        {
            var configPath = Path.Combine(modelDir, "config.json");
            if (!File.Exists(configPath))
                return null;

            var json = File.ReadAllText(configPath);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Check for pipeline_tag (HuggingFace models)
            if (root.TryGetProperty("pipeline_tag", out var pipelineTag))
            {
                var tag = pipelineTag.GetString()?.ToLowerInvariant();
                return tag switch
                {
                    "image-classification" => ModelTask.ImageClassification,
                    "zero-shot-image-classification" => ModelTask.ZeroShotClassification,
                    "image-to-text" => ModelTask.ImageToText,
                    "image-text-to-text" => ModelTask.ImageTextToText,
                    _ => null
                };
            }

            // Check for model_type or architectures
            if (root.TryGetProperty("model_type", out var modelType))
            {
                var type = modelType.GetString()?.ToLowerInvariant();
                return type switch
                {
                    "vit" or "resnet" or "efficientnet" or "convnext" => ModelTask.ImageClassification,
                    "clip" => ModelTask.ZeroShotClassification,
                    "blip" or "git" or "vit-gpt2" => ModelTask.ImageToText,
                    "llava" or "instructblip" or "blip-2" => ModelTask.ImageTextToText,
                    _ => null
                };
            }

            // Check architectures array (multi-modal models)
            if (root.TryGetProperty("architectures", out var architectures) && architectures.ValueKind == JsonValueKind.Array)
            {
                var archs = architectures.EnumerateArray()
                    .Select(a => a.GetString()?.ToLowerInvariant() ?? "")
                    .ToList();

                // Check for specific architecture patterns
                if (archs.Any(a => a.Contains("classification")))
                    return ModelTask.ImageClassification;
                if (archs.Any(a => a.Contains("clip")))
                    return ModelTask.ZeroShotClassification;
                if (archs.Any(a => a.Contains("blip") && !a.Contains("conditional")))
                    return ModelTask.ImageToText;
                if (archs.Any(a => a.Contains("llava") || a.Contains("instructblip") || a.Contains("conditional")))
                    return ModelTask.ImageTextToText;
            }

            return null;
        }
        catch (Exception ex)
        {
            LoggerFactory.GetLogger().LogError("Failed to auto-detect task type from config", ex);
            return null;
        }
    }

    public async Task<InferenceResult> InferAsync(
        string imagePath,
        EngineConfig config,
        CancellationToken cancellationToken = default)
    {
        if (!IsInitialized)
            throw new InvalidOperationException("Engine not initialized. Call InitializeAsync first.");

        if (_blipEngine != null)
        {
            return await _blipEngine.InferAsync(imagePath, config, cancellationToken);
        }

        if (_legacyEngine != null)
        {
            if (!File.Exists(imagePath))
                throw new FileNotFoundException($"Image not found: {imagePath}");

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Run inference on thread pool
            var predictions = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return _legacyEngine.Predict(imagePath, topK: 5);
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

        throw new InvalidOperationException("No active engine found.");
    }

    public void Dispose()
    {
        if (_disposed) return;

        _legacyEngine?.Dispose();
        _legacyEngine = null;

        _blipEngine?.Dispose();
        _blipEngine = null;

        _disposed = true;
    }
}
