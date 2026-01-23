using synapic.net.Domain.Enums;

namespace synapic.net.Domain.Models;

/// <summary>
/// Represents raw output from an inference engine
/// </summary>
public class InferenceResult
{
    /// <summary>
    /// Raw output from the model (format varies by task and provider)
    /// </summary>
    public object RawOutput { get; set; } = null!;
    
    /// <summary>
    /// Task type that was executed
    /// </summary>
    public ModelTask Task { get; set; }
    
    /// <summary>
    /// Model identifier that generated this result
    /// </summary>
    public string ModelId { get; set; } = string.Empty;
    
    /// <summary>
    /// Time taken for inference (milliseconds)
    /// </summary>
    public long InferenceTimeMs { get; set; }
}
