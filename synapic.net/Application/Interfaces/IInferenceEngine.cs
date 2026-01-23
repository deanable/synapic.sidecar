using synapic.net.Domain.Models;
using synapic.net.Application.Configuration;

namespace synapic.net.Application.Interfaces;

/// <summary>
/// Interface for AI inference engines
/// </summary>
public interface IInferenceEngine : IDisposable
{
    /// <summary>
    /// Initialize the engine with the given configuration
    /// </summary>
    /// <param name="config">Engine configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task InitializeAsync(EngineConfig config, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Run inference on a single image
    /// </summary>
    /// <param name="imagePath">Path to the image file</param>
    /// <param name="config">Engine configuration (for task-specific parameters)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Inference result with raw output</returns>
    Task<InferenceResult> InferAsync(
        string imagePath,
        EngineConfig config,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Whether the engine is currently initialized and ready
    /// </summary>
    bool IsInitialized { get; }
}
