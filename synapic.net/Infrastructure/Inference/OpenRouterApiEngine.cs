using System;
using System.Collections.Generic;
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
/// Inference engine using OpenRouter API for VLM/LLM-based tagging
/// </summary>
public class OpenRouterApiEngine : IInferenceEngine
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
            var base64Image = Convert.ToBase64String(imageBytes);
            var mimeType = GetMimeType(imagePath);

            var prompt = string.IsNullOrEmpty(config.SystemPrompt)
                ? "Analyze the image and return a JSON object with keys: 'description' (detailed caption), 'category' (single broad category), and 'keywords' (list of 5-10 tags). Return ONLY the raw JSON string."
                : config.SystemPrompt;

            var requestBody = new
            {
                model = config.ModelId,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = new object[]
                        {
                            new { type = "text", text = prompt },
                            new { type = "image_url", image_url = new { url = $"data:{mimeType};base64,{base64Image}" } }
                        }
                    }
                },
                max_tokens = 512
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat/completions");
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<JsonElement>(jsonResponse);

            // Extract content from response
            var content = result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();

            stopwatch.Stop();

            return new InferenceResult
            {
                RawOutput = new List<Dictionary<string, object>>
                {
                    new() { ["generated_text"] = content! }
                },
                Task = config.Task,
                ModelId = config.ModelId,
                InferenceTimeMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"OpenRouter API error: {ex.Message}", ex);
        }
    }

    private static string GetMimeType(string filePath)
    {
        var ext = System.IO.Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
    }

    public void Dispose()
    {
        // HttpClient is static, don't dispose
    }
}
