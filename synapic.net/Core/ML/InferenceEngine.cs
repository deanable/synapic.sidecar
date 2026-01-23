using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TorchSharp;
using static TorchSharp.torch;

namespace synapic.net.Core.ML
{
    public class InferenceEngine : IDisposable
    {
        private jit.ScriptModule? _model;
        private Dictionary<int, string>? _labels;
        private ModelConfig? _config;
        private readonly string _modelDir;

        public InferenceEngine(string modelDir)
        {
            _modelDir = modelDir;
        }

        public void Load()
        {
            var modelPath = Path.Combine(_modelDir, "model.pt");
            var labelsPath = Path.Combine(_modelDir, "labels.json");
            var configPath = Path.Combine(_modelDir, "config.json");

            if (!File.Exists(modelPath)) throw new FileNotFoundException($"Files missing in {_modelDir}");

            // Load Model
            _model = torch.jit.load(modelPath);
            _model.eval();

            // Load Config
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                _config = JsonSerializer.Deserialize<ModelConfig>(json);
            }

            // Load Labels
            if (File.Exists(labelsPath))
            {
                var json = File.ReadAllText(labelsPath);
                var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                _labels = raw?.ToDictionary(k => int.Parse(k.Key), v => v.Value) ?? new Dictionary<int, string>();
            }
        }

        public List<Prediction> Predict(string imagePath, int topK = 5)
        {
            if (_model == null) throw new InvalidOperationException("Model not loaded");

            // Use config stats or default to ImageNet
            float[] mean = _config?.ImageMean?.ToArray() ?? new[] { 0.485f, 0.456f, 0.406f };
            float[] std = _config?.ImageStd?.ToArray() ?? new[] { 0.229f, 0.224f, 0.225f };
            int h = _config?.InputSize.Count > 1 ? _config.InputSize[1] : 224;
            int w = _config?.InputSize.Count > 2 ? _config.InputSize[2] : 224;

            using var input = ImagePreprocessor.Preprocess(imagePath, h, w, mean, std);
            
            using var output = (torch.Tensor)_model.forward(input);
            var probs = torch.nn.functional.softmax(output, dim: 1);
            var top = probs.topk(topK, dim: 1);

            var indices = top.indexes[0];
            var scores = top.values[0];

            var list = new List<Prediction>();
            for (int i = 0; i < topK; i++)
            {
                int idx = (int)indices[i].ToInt64();
                float score = (float)scores[i].ToDouble();
                string label = _labels != null && _labels.ContainsKey(idx) ? _labels[idx] : idx.ToString();
                list.Add(new Prediction { Label = label, Confidence = score });
            }
            return list;
        }

        public void Dispose()
        {
            _model?.Dispose();
        }
    }
}
