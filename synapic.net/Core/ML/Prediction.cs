using System.Text.Json.Serialization;

namespace synapic.net.Core.ML
{
    public class Prediction
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = "";

        [JsonPropertyName("confidence")]
        public float Confidence { get; set; }
    }
}
