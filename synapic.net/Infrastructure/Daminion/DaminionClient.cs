using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace synapic.net.Infrastructure.Daminion;

/// <summary>
/// Daminion DAM API Client - Simplified C# port from Python
/// </summary>
public class DaminionClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _username;
    private readonly string _password;
    private string? _sessionCookie;

    public bool IsAuthenticated => !string.IsNullOrEmpty(_sessionCookie);

    public DaminionClient(string baseUrl, string username, string password)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _username = username;
        _password = password;
        _httpClient = new HttpClient { BaseAddress = new Uri(_baseUrl) };
    }

    public async Task<bool> AuthenticateAsync()
    {
        try
        {
            var loginData = new Dictionary<string, string>
            {
                ["userName"] = _username,
                ["password"] = _password
            };

            var content = new StringContent(
                JsonSerializer.Serialize(loginData),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("/api/login", content);
            
            if (!response.IsSuccessStatusCode)
                return false;

            // Extract session cookie
            if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                foreach (var cookie in cookies)
                {
                    if (cookie.StartsWith("JSESSIONID") || cookie.StartsWith("SESSION"))
                    {
                        _sessionCookie = cookie.Split(';')[0];
                        _httpClient.DefaultRequestHeaders.Add("Cookie", _sessionCookie);
                        return true;
                    }
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<DaminionCollection>> GetCollectionsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/SharedCollections");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var collections = JsonSerializer.Deserialize<List<DaminionCollection>>(json);
            return collections ?? new List<DaminionCollection>();
        }
        catch
        {
            return new List<DaminionCollection>();
        }
    }

    public async Task<List<DaminionItem>> GetItemsAsync(int collectionId, int maxItems = 100)
    {
        try
        {
            var items = new List<DaminionItem>();
            var batchSize = Math.Min(maxItems, 500);
            var currentIndex = 0;

            while (items.Count < maxItems)
            {
                var url = $"/api/SharedCollections/{collectionId}/MediaItems?index={currentIndex}&pageSize={batchSize}";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var batch = JsonSerializer.Deserialize<List<DaminionItem>>(json);

                if (batch == null || batch.Count == 0)
                    break;

                items.AddRange(batch);
                currentIndex += batch.Count;

                if (batch.Count < batchSize)
                    break;
            }

            return items.GetRange(0, Math.Min(items.Count, maxItems));
        }
        catch
        {
            return new List<DaminionItem>();
        }
    }

    public async Task<byte[]?> GetThumbnailAsync(int itemId, int width = 300, int height = 300)
    {
        try
        {
            var url = $"/api/MediaItems/{itemId}/Thumbnail?width={width}&height={height}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync();
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> UpdateItemMetadataAsync(
        int itemId,
        string? category = null,
        List<string>? keywords = null,
        string? description = null)
    {
        try
        {
            var operations = new List<object>();

            // Note: This is a simplified version - actual Daminion API requires
            // tag GUIDs and more complex structure. Adjust based on your Daminion version.

            if (!string.IsNullOrEmpty(category))
            {
                operations.Add(new
                {
                    guid = "category",  // Placeholder - use actual GUID
                    value = category
                });
            }

            if (keywords != null && keywords.Count > 0)
            {
                foreach (var keyword in keywords)
                {
                    operations.Add(new
                    {
                        guid = "keywords",  // Placeholder - use actual GUID
                        value = keyword
                    });
                }
            }

            if (!string.IsNullOrEmpty(description))
            {
                operations.Add(new
                {
                    guid = "description",  // Placeholder - use actual GUID
                    value = description
                });
            }

            var updateData = new
            {
                itemIds = new[] { itemId },
                operations
            };

            var content = new StringContent(
                JsonSerializer.Serialize(updateData),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("/api/ItemData/BatchUpdate", content);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

/// <summary>
/// Daminion collection model
/// </summary>
public class DaminionCollection
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public int ItemCount { get; set; }
}

/// <summary>
/// Daminion media item model
/// </summary>
public class DaminionItem
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public Dictionary<string, object> Properties { get; set; } = new();
}
