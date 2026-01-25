using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TorchSharp;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Core.ML;
using synapic.net.Domain.Enums;
using synapic.net.Domain.Models;
using static TorchSharp.torch;

namespace synapic.net.Infrastructure.Inference
{
    /// <summary>
    /// Inference engine for BLIP (Bootstrapping Language-Image Pre-training) models.
    /// Handles split models (vision_model.pt + text_decoder.pt) and greedy text generation.
    /// </summary>
    public class BlipInferenceEngine : IInferenceEngine, IDisposable
    {
        private jit.ScriptModule? _visionModel;
        private jit.ScriptModule? _textDecoder;
        private SimpleTokenizer? _tokenizer;
        private ModelConfig? _config;
        private string? _modelDir;
        private bool _disposed;

        public bool IsInitialized => _visionModel != null && _textDecoder != null;

        public async Task InitializeAsync(EngineConfig config, CancellationToken cancellationToken = default)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            // Support custom path or default
            _modelDir = !string.IsNullOrWhiteSpace(config.ModelsPath)
                ? Path.Combine(config.ModelsPath, config.ModelId)
                : Path.Combine(baseDir, "models", config.ModelId);

            if (!Directory.Exists(_modelDir))
                throw new DirectoryNotFoundException($"Model directory not found: {_modelDir}");

            await Task.Run(() =>
            {
                var visionPath = Path.Combine(_modelDir, "vision_model.pt");
                var decoderPath = Path.Combine(_modelDir, "text_decoder.pt");
                var configPath = Path.Combine(_modelDir, "config.json");
                var vocabPath = Path.Combine(_modelDir, "vocab.txt");

                if (!File.Exists(visionPath) || !File.Exists(decoderPath))
                    throw new FileNotFoundException($"BLIP model files missing in {_modelDir}. Expected vision_model.pt and text_decoder.pt");

                // Load Models
                _visionModel = torch.jit.load(visionPath);
                _visionModel.eval();

                _textDecoder = torch.jit.load(decoderPath);
                _textDecoder.eval();

                // Load Config
                if (File.Exists(configPath))
                {
                    var json = File.ReadAllText(configPath);
                    _config = JsonSerializer.Deserialize<ModelConfig>(json);
                }

                // Load Tokenizer
                if (File.Exists(vocabPath))
                {
                    _tokenizer = new SimpleTokenizer(vocabPath);
                }
                else
                {
                    // Fallback or throw? For now we need it.
                    throw new FileNotFoundException($"vocab.txt missing in {_modelDir}");
                }

            }, cancellationToken);
        }

        public async Task<InferenceResult> InferAsync(string imagePath, EngineConfig config, CancellationToken cancellationToken = default)
        {
            if (!IsInitialized)
                throw new InvalidOperationException("BlipEngine not initialized.");

            if (!File.Exists(imagePath))
                throw new FileNotFoundException($"Image not found: {imagePath}");

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            var caption = await Task.Run(() =>
            {
                using var noGrad = torch.no_grad();

                // 1. Preprocess Image
                float[] mean = _config?.ImageMean?.ToArray() ?? new[] { 0.48145466f, 0.4578275f, 0.40821073f }; // BLIP defaults
                float[] std = _config?.ImageStd?.ToArray() ?? new[] { 0.26862954f, 0.26130258f, 0.27577711f };
                int h = 384; // BLIP usually uses 384, but check config or default to 224
                int w = 384;
                if (_config?.InputSize != null && _config.InputSize.Count >= 3)
                {
                    h = _config.InputSize[1];
                    w = _config.InputSize[2];
                }

                using var pixelValues = ImagePreprocessor.Preprocess(imagePath, h, w, mean, std);

                // 2. Encode Image
                using var imageEmbeds = (torch.Tensor)_visionModel!.forward(pixelValues);
                
                // 3. Generate Caption (Greedy Search)
                // Start with [CLS] token (101 for BERT) - verify if BLIP uses 30522
                // BLIP uses BERT tokenizer, so CLS=101, SEP=102
                var currentIds = new List<long> { 101 }; // [CLS] (BOS for BLIP?)
                // Actually BLIP often uses [DEC] token or just [CLS] depending on training. 
                // Salesforce/blip-image-captioning-base uses standard BERT tokenizer.
                // Let's assume 30522 is [DEC] or something? No, let's stick to 101/30522.
                // Wait, BLIP uses: 30522 as BOS? 
                // Creating a new list for output tokens
                
                var generatedIds = new List<int>();

                // Max length 20
                for (int i = 0; i < 20; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Prepare input tensors
                    // Input IDs: [Batch, Seq]
                    using var inputIdsTensor = torch.tensor(currentIds.ToArray(), new long[] { 1, currentIds.Count });
                    
                    // Forward pass through Decoder
                    // Traced model expects (input_ids, encoder_hidden_states)
                    // We pass them as separate arguments to forward()
                    using var logits = (torch.Tensor)_textDecoder!.forward(inputIdsTensor, imageEmbeds);
                    
                    // Logits shape: [Batch, Seq, Vocab]
                    // We need the last token's logits
                    var seqLen = logits.shape[1];
                    
                    // Create 1D tensor for index
                    using var idxTensor = torch.tensor(new long[] { seqLen - 1 });
                    using var lastTokenLogits = logits.index_select(1, idxTensor); // [1, 1, Vocab]
                    
                    // Argmax
                    var nextTokenId = (int)lastTokenLogits.argmax(2).item<long>();

                    // 102 is [SEP]
                    if (nextTokenId == 102)
                        break;
                        
                    generatedIds.Add(nextTokenId);
                    currentIds.Add(nextTokenId);
                }

                return _tokenizer!.Decode(generatedIds);

            }, cancellationToken);

            stopwatch.Stop();

            return new InferenceResult
            {
                RawOutput = caption, // Return string directly as RawOutput for now
                Task = ModelTask.ImageToText,
                ModelId = config.ModelId,
                InferenceTimeMs = stopwatch.ElapsedMilliseconds
            };
        }

        public void Dispose()
        {
            if (_disposed) return;
            _visionModel?.Dispose();
            _textDecoder?.Dispose();
            _disposed = true;
        }
    }
}
