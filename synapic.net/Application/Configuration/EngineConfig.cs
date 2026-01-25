using synapic.net.Domain.Enums;

namespace synapic.net.Application.Configuration;

/// <summary>
/// Configuration for AI inference engine
/// </summary>
public class EngineConfig
{
    /// <summary>
    /// Inference provider type
    /// </summary>
    public InferenceProvider Provider { get; set; } = InferenceProvider.Local;
    
    /// <summary>
    /// Model identifier (e.g., HuggingFace model ID or local model name)
    /// </summary>
    public string ModelId { get; set; } = string.Empty;
    
    /// <summary>
    /// API key for cloud providers (HuggingFace, OpenRouter)
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
    
    /// <summary>
    /// System prompt for LLM-based models (OpenRouter)
    /// </summary>
    public string SystemPrompt { get; set; } = string.Empty;
    
    /// <summary>
    /// Model task type
    /// </summary>
    public ModelTask Task { get; set; } = ModelTask.ImageToText;
    
    /// <summary>
    /// Confidence threshold (1-100) for filtering tags
    /// Lower = more permissive, Higher = more strict
    /// </summary>
    public int ConfidenceThreshold { get; set; } = 50;
    
    /// <summary>
    /// Device for local inference (cpu or cuda)
    /// </summary>
    public string Device { get; set; } = "cpu";
    
    /// <summary>
    /// Custom path to models folder (if not using default)
    /// </summary>
    public string ModelsPath { get; set; } = string.Empty;
    
    /// <summary>
    /// Candidate labels for zero-shot classification
    /// </summary>
    public List<string> CandidateLabels { get; set; } = new();
}
