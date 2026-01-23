using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TorchSharp;
using static TorchSharp.torch;

namespace synapic.net.Core.ML
{
    public class BlipEngine : IDisposable
    {
        private jit.ScriptModule? _visionModel;
        private jit.ScriptModule? _textDecoder;
        private BasicTokenizer? _tokenizer;
        private ModelConfig? _config;
        private readonly string _modelDir;

        // BERT/BLIP specific tokens
        private const long BOS_TOKEN_ID = 30522;
        private const long SEP_TOKEN_ID = 102; // EOS

        public BlipEngine(string modelDir)
        {
            _modelDir = modelDir;
        }

        public void Load()
        {
            var visionPath = Path.Combine(_modelDir, "vision_model.pt");
            var decoderPath = Path.Combine(_modelDir, "text_decoder.pt");
            var configPath = Path.Combine(_modelDir, "config.json");
            var vocabPath = Path.Combine(_modelDir, "vocab.txt");

            if (!File.Exists(visionPath) || !File.Exists(decoderPath)) 
                throw new FileNotFoundException($"BLIP models missing in {_modelDir}");

            _visionModel = torch.jit.load(visionPath);
            _visionModel.eval();

            _textDecoder = torch.jit.load(decoderPath);
            _textDecoder.eval();

            if (File.Exists(configPath))
            {
                _config = JsonSerializer.Deserialize<ModelConfig>(File.ReadAllText(configPath));
            }
            
            if (File.Exists(vocabPath))
            {
                _tokenizer = new BasicTokenizer(vocabPath);
            }
        }

        public string GenerateCaption(string imagePath, int maxLen = 20)
        {
            if (_visionModel == null || _textDecoder == null) throw new InvalidOperationException("Model not loaded");

            // BLIP Defaults
            float[] mean = _config?.ImageMean?.ToArray() ?? new[] { 0.48145466f, 0.4578275f, 0.40821073f };
            float[] std = _config?.ImageStd?.ToArray() ?? new[] { 0.26862954f, 0.26130258f, 0.27577711f };
            int h = _config?.InputSize.Count > 1 ? _config.InputSize[1] : 384; 
            int w = _config?.InputSize.Count > 2 ? _config.InputSize[2] : 384; 

            // 1. Vision Enocder
            using var pixelValues = ImagePreprocessor.Preprocess(imagePath, h, w, mean, std);
            using var imageEmbeds = (torch.Tensor)_visionModel.forward(pixelValues); 

            // 2. Generation Loop
            var currentIds = new List<long> { BOS_TOKEN_ID };
            
            for (int i = 0; i < maxLen; i++)
            {
                using var inputIds = torch.tensor(currentIds.ToArray()).unsqueeze(0); 
                
                // Decoder forward
                using var logits = (torch.Tensor)_textDecoder.forward(inputIds, imageEmbeds);
                
                // Get last token predictions
                using var lastLogits = logits[.., -1, ..]; 
                using var nextToken = lastLogits.argmax(dim: -1);
                
                long tokenId = nextToken.item<long>();
                
                if (tokenId == SEP_TOKEN_ID) break;
                
                currentIds.Add(tokenId);
            }

            return _tokenizer != null ? _tokenizer.Decode(currentIds) : "Tokenizer not loaded. IDs: " + string.Join(" ", currentIds);
        }

        public void Dispose()
        {
            _visionModel?.Dispose();
            _textDecoder?.Dispose();
        }
    }
}
