using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using synapic.net.Application.Configuration;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Models;

namespace synapic.net.Infrastructure.Inference;

/// <summary>
/// Inference engine using HuggingFace Inference API
/// </summary>
public class HuggingFaceApiEngine : IInferenceEngine
{
    private static readonly HttpClient _httpClient = new();
    private string? _apiKey;

    public bool IsInitialized => !string.IsNullOrEmpty(_apiKey);

    public Task InitializeAsync(EngineConfig config, CancellationToken cancellationToken = default)
    {
        _apiKey = config.ApiKey;
        return Task.CompletedTask;
    }

    public async Task<InferenceResult> InferAsync(
        string imagePath,
        EngineConfig config,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_apiKey))
            throw new InvalidOperationException("API key not configured");

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            // Read image as base64
            var imageBytes = await System.IO.File.ReadAllBytesAsync(imagePath, cancellationToken);

            var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://api-inference.huggingface.co/models/{config.ModelId}");

            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = new ByteArrayContent(imageBytes);
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<object>(jsonResponse);

            stopwatch.Stop();

            return new InferenceResult
            {
                RawOutput = result!,
                Task = config.Task,
                ModelId = config.ModelId,
                InferenceTimeMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch(Exception ex)
        {
            throw new InvalidOperationException($"HuggingFace API error: {ex.Message}", ex);
        }
    }

    public void Dispose()
    {
        // HttpClient is static, don't dispose
    }
}
