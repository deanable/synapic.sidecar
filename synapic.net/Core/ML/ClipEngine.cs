using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using TorchSharp;
using static TorchSharp.torch;

namespace synapic.net.Core.ML
{
    public class ClipEngine : IDisposable
    {
        private jit.ScriptModule? _model;
        private ModelConfig? _config;
        private readonly string _modelDir;

        public ClipEngine(string modelDir)
        {
            _modelDir = modelDir;
        }

        public void Load()
        {
            var modelPath = Path.Combine(_modelDir, "model.pt");
            var configPath = Path.Combine(_modelDir, "config.json");

            if (!File.Exists(modelPath)) throw new FileNotFoundException($"Model missing: {modelPath}");

            _model = torch.jit.load(modelPath);
            _model.eval();

            if (File.Exists(configPath))
            {
                _config = JsonSerializer.Deserialize<ModelConfig>(File.ReadAllText(configPath));
            }
        }

        public float[] GetImageEmbedding(string imagePath)
        {
            if (_model == null) throw new InvalidOperationException("Model not loaded");

            // CLIP Defaults (OpenAI)
            float[] mean = _config?.ImageMean?.ToArray() ?? new[] { 0.48145466f, 0.4578275f, 0.40821073f };
            float[] std = _config?.ImageStd?.ToArray() ?? new[] { 0.26862954f, 0.26130258f, 0.27577711f };
            int h = _config?.InputSize.Count > 1 ? _config.InputSize[1] : 224;
            int w = _config?.InputSize.Count > 2 ? _config.InputSize[2] : 224;

            using var input = ImagePreprocessor.Preprocess(imagePath, h, w, mean, std);
            
            // Forward pass
            using var output = (torch.Tensor)_model.forward(input); // [1, 512]
            
            // Normalize embedding (L2 norm)
            using var norm = output.norm(p: 2, dim: -1, keepdim: true);
            using var embedding = output / norm;

            // Return as float array
            var count = (int)embedding.shape[1];
            var result = new float[count];
            System.Runtime.InteropServices.Marshal.Copy(embedding.data_ptr(), result, 0, count);
            
            return result;
        }

        public void Dispose()
        {
            _model?.Dispose();
        }
    }
}
