using synapic.net.Domain.Models;

namespace synapic.net.Application.Interfaces;

/// <summary>
/// Extracts structured tag data from raw inference results
/// </summary>
public interface ITagExtractor
{
    /// <summary>
    /// Extract category, keywords, and description from inference result
    /// </summary>
    /// <param name="inferenceResult">Raw inference result</param>
    /// <param name="confidenceThreshold">Minimum confidence (0.0-1.0) for including tags</param>
    /// <returns>Structured tag data</returns>
    TagData ExtractTags(InferenceResult inferenceResult, float confidenceThreshold);
}
