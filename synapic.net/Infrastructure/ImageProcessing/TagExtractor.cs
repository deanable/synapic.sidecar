using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using synapic.net.Application.Interfaces;
using synapic.net.Domain.Enums;
using synapic.net.Domain.Models;
using synapic.net.Infrastructure.Logging;

namespace synapic.net.Infrastructure.ImageProcessing;

/// <summary>
/// Extracts structured tags from raw inference results
/// Ported from Python image_processing.extract_tags_from_result
/// </summary>
public class TagExtractor : ITagExtractor
{
    public TagData ExtractTags(InferenceResult inferenceResult, float confidenceThreshold)
    {
        var tagData = new TagData();

        try
        {
            switch (inferenceResult.Task)
            {
                case ModelTask.ImageClassification:
                    ExtractFromClassification(inferenceResult.RawOutput, confidenceThreshold, tagData);
                    break;

                case ModelTask.ZeroShotClassification:
                    ExtractFromZeroShot(inferenceResult.RawOutput, confidenceThreshold, tagData);
                    break;

                case ModelTask.ImageToText:
                case ModelTask.ImageTextToText:
                    ExtractFromCaptioning(inferenceResult.RawOutput, confidenceThreshold, tagData);
                    break;
            }
        }
        catch (Exception ex)
        {
            LoggerFactory.GetLogger().LogError("Error extracting tags", ex);
        }

        // Deduplicate keywords
        if (tagData.Keywords.Count > 0)
        {
            tagData.Keywords = tagData.Keywords.Distinct().Where(k => !string.IsNullOrWhiteSpace(k)).ToList();
        }

        return tagData;
    }

    private void ExtractFromClassification(object rawOutput, float threshold, TagData tagData)
    {
        // Expected format: List of { label, score } dictionaries
        if (rawOutput is List<Dictionary<string, object>> results)
        {
            var sorted = results
                .Where(r => r.ContainsKey("score") && Convert.ToSingle(r["score"]) >= threshold)
                .OrderByDescending(r => Convert.ToSingle(r["score"]))
                .Take(5)
                .ToList();

            foreach (var item in sorted)
            {
                if (item.ContainsKey("label"))
                {
                    var label = item["label"].ToString() ?? "";
                    var keywords = label.Split(',').Select(k => k.Trim()).Where(k => !string.IsNullOrEmpty(k));
                    tagData.Keywords.AddRange(keywords);

                    if (item.ContainsKey("score"))
                    {
                        var score = Convert.ToSingle(item["score"]);
                        foreach (var kw in keywords)
                        {
                            tagData.KeywordScores[kw] = score;
                        }
                    }
                }
            }
        }
    }

    private void ExtractFromZeroShot(object rawOutput, float threshold, TagData tagData)
    {
        // Expected format: List of { label, score } dictionaries OR dict with labels/scores arrays
        List<(string label, float score)> matches = new();

        if (rawOutput is List<Dictionary<string, object>> results)
        {
            foreach (var item in results)
            {
                if (item.ContainsKey("label") && item.ContainsKey("score"))
                {
                    var label = item["label"].ToString() ?? "";
                    var score = Convert.ToSingle(item["score"]);
                    if (score >= threshold)
                    {
                        matches.Add((label, score));
                    }
                }
            }
        }
        else if (rawOutput is Dictionary<string, object> dict)
        {
            if (dict.ContainsKey("labels") && dict.ContainsKey("scores"))
            {
                var labels = dict["labels"] as List<string> ?? new List<string>();
                var scores = dict["scores"] as List<float> ?? new List<float>();

                for (int i = 0; i < Math.Min(labels.Count, scores.Count); i++)
                {
                    if (scores[i] >= threshold)
                    {
                        matches.Add((labels[i], scores[i]));
                    }
                }
            }
        }

        // Use top category only
        if (matches.Count > 0)
        {
            var top = matches.OrderByDescending(m => m.score).First();
            tagData.Category = top.label;
            tagData.CategoryScore = top.score;
        }
    }

    private void ExtractFromCaptioning(object rawOutput, float threshold, TagData tagData)
    {
        string? generatedText = null;

        // Extract generated_text from various formats
        if (rawOutput is List<Dictionary<string, object>> results && results.Count > 0)
        {
            if (results[0].ContainsKey("generated_text"))
            {
                generatedText = results[0]["generated_text"]?.ToString();
            }
        }
        else if (rawOutput is Dictionary<string, object> dict)
        {
            if (dict.ContainsKey("generated_text"))
            {
                generatedText = dict["generated_text"]?.ToString();
            }
        }
        else if (rawOutput is string str)
        {
            generatedText = str;
        }

        if (string.IsNullOrWhiteSpace(generatedText))
            return;

        // Try to parse as JSON first (for structured VLM outputs)
        if (TryParseJsonOutput(generatedText, tagData))
            return;

        // Fallback: treat as plain description
        tagData.Description = CleanDescription(generatedText);
    }

    private bool TryParseJsonOutput(string text, TagData tagData)
    {
       try
        {
            // Method 1: Try to extract JSON from markdown code blocks
            var jsonMatch = Regex.Match(text, @"```(?:json)?\s*\n?(.*?)\n?```", RegexOptions.Singleline);
            if (jsonMatch.Success)
            {
                var jsonStr = jsonMatch.Groups[1].Value.Trim();
                if (ParseJsonToTagData(jsonStr, tagData))
                    return true;
            }

            // Method 2: Try to find raw JSON object in text
            jsonMatch = Regex.Match(text, @"\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}", RegexOptions.Singleline);
            if (jsonMatch.Success)
            {
                var jsonStr = jsonMatch.Groups[0].Value.Trim();
                if (ParseJsonToTagData(jsonStr, tagData))
                    return true;
            }
        }
        catch
        {
            // JSON parsing failed, will fall back to plain text
        }

        return false;
    }

    private bool ParseJsonToTagData(string jsonStr, TagData tagData)
    {
        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonStr);
            if (data == null) return false;

            if (data.ContainsKey("description"))
            {
                tagData.Description = data["description"].GetString() ?? "";
            }

            if (data.ContainsKey("category"))
            {
                tagData.Category = data["category"].GetString() ?? "";
            }

            if (data.ContainsKey("keywords"))
            {
                var keywordsElement = data["keywords"];
                if (keywordsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var kw in keywordsElement.EnumerateArray())
                    {
                        var kwStr = kw.GetString();
                        if (!string.IsNullOrWhiteSpace(kwStr))
                        {
                            // Handle comma-separated keywords within array elements
                            tagData.Keywords.AddRange(kwStr.Split(',').Select(k => k.Trim()).Where(k => !string.IsNullOrEmpty(k)));
                        }
                    }
                }
                else if (keywordsElement.ValueKind == JsonValueKind.String)
                {
                    var kwStr = keywordsElement.GetString();
                    if (!string.IsNullOrWhiteSpace(kwStr))
                    {
                        tagData.Keywords.AddRange(kwStr.Split(',').Select(k => k.Trim()).Where(k => !string.IsNullOrEmpty(k)));
                    }
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private string CleanDescription(string text)
    {
        // Remove common prefixes
        string[] prefixes = new[]
        {
            "Describe the image.", "Describe this image.", "Caption:", "Description:",
            "The image shows", "This image shows", "An image of", "A picture of",
            "generated_text:", "Output:", "Response:", "```json", "```"
        };

        bool stillCleaning = true;
        while (stillCleaning)
        {
            var original = text;

            foreach (var prefix in prefixes)
            {
                if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring(prefix.Length).Trim();
                }
            }

            // Strip common VLM artifacts
            if (text.StartsWith("s, ", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(3).Trim();
            else if (text.StartsWith("s ", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(2).Trim();

            // Strip leading punctuation
            text = text.TrimStart(':', '.', ',', '-', ' ');

            stillCleaning = (text != original);
        }

        // Capitalize first letter
        if (text.Length > 0 && !char.IsUpper(text[0]))
        {
            text = char.ToUpper(text[0]) + text.Substring(1);
        }

        // If too short, likely an artifact
        if (text.Length <= 1)
            text = "";

        return text;
    }
}
