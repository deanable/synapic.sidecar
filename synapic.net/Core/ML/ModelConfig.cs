using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace synapic.net.Core.ML
{
    public class ModelConfig
    {
        [JsonPropertyName("model_id")]
        public string ModelId { get; set; } = "";

        [JsonPropertyName("image_mean")]
        public List<float> ImageMean { get; set; } = new List<float>();

        [JsonPropertyName("image_std")]
        public List<float> ImageStd { get; set; } = new List<float>();

        [JsonPropertyName("input_size")]
        public List<int> InputSize { get; set; } = new List<int>(); // [channels, height, width]
        
        [JsonPropertyName("task")]
        public string Task { get; set; } = "classification";
    }
}
