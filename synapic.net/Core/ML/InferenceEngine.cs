using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TorchSharp;
using static TorchSharp.torch;

namespace synapic.net.Core.ML
{
    public class Prediction
    {
        public string Label { get; set; } = "";
        public float Confidence { get; set; }
    }

    public class InferenceEngine : IDisposable
    {
        private jit.ScriptModule? _model;
        private Dictionary<int, string>? _labels;
        private readonly string _modelDir;

        public InferenceEngine(string modelDir)
        {
            _modelDir = modelDir;
        }

        public void Load()
        {
            var modelPath = Path.Combine(_modelDir, "model.pt");
            var labelsPath = Path.Combine(_modelDir, "labels.json");

            if (!File.Exists(modelPath))
                throw new FileNotFoundException($"Model file not found at {modelPath}");
            if (!File.Exists(labelsPath))
                throw new FileNotFoundException($"Labels file not found at {labelsPath}");

            // Load Model
            _model = torch.jit.load(modelPath);
            _model.eval();

            // Load Labels
            var jsonString = File.ReadAllText(labelsPath);
            // Dictionary key is string in JSON ("0": "label"), need to parse
            var rawLabels = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonString);
            _labels = rawLabels?.ToDictionary(k => int.Parse(k.Key), v => v.Value) 
                      ?? new Dictionary<int, string>();
        }

        public List<Prediction> Predict(string imagePath, int topK = 5)
        {
            if (_model == null)
                throw new InvalidOperationException("Model not loaded. Call Load() first.");

            // Preprocess
            using var inputTensor = ImagePreprocessor.Preprocess(imagePath);

            // Inference
            using var output = (torch.Tensor)_model.forward(inputTensor);
            
            // Output is typically logits [1, num_classes]
            var logits = output; 
            var probabilities = torch.nn.functional.softmax(logits, dim: 1);

            var topResults = probabilities.topk(topK, dim: 1);
            
            var indices = topResults.indexes[0]; // [topK]
            var scores = topResults.values[0];   // [topK]

            var predictions = new List<Prediction>();
            
            for (int i = 0; i < topK; i++)
            {
                int idx = (int)indices[i].ToInt64();
                float score = (float)scores[i].ToDouble();

                predictions.Add(new Prediction
                {
                    Label = _labels != null && _labels.ContainsKey(idx) ? _labels[idx] : $"Unknown_{idx}",
                    Confidence = score
                });
            }

            return predictions;
        }

        public void Dispose()
        {
            _model?.Dispose();
        }
    }
}
