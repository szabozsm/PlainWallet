using System.Net.Http.Json;
using System.Text.Json;

namespace PlainWallet.Services;

public sealed record JsonStorageResourceIds(string UserId, string ItemId);

public sealed class JsonStorageClient
{
    private const string BaseUrl = "https://api.jsonstorage.net/v1/json";
    private static readonly HttpClient HttpClient = new();

    public async Task<JsonStorageResourceIds> CreateAsync(object record, string apiKey)
    {
        WifiOnlySyncGuard.EnsureAllowed();
        var uri = AddApiKey(new Uri(BaseUrl), apiKey, required: true);
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(record)
        };
        using var response = await HttpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        await using var responseStream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(responseStream);
        if (!document.RootElement.TryGetProperty("uri", out var uriElement) ||
            uriElement.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(uriElement.GetString()))
        {
            throw new InvalidDataException("JsonStorage.net did not return a resource URI.");
        }

        return ParseResourceUri(uriElement.GetString()!);
    }

    public async Task UpdateAsync(object record, string userId, string itemId, string apiKey)
    {
        WifiOnlySyncGuard.EnsureAllowed();
        var uri = AddApiKey(CreateResourceUri(userId, itemId), apiKey, required: true);
        using var request = new HttpRequestMessage(HttpMethod.Put, uri)
        {
            Content = JsonContent.Create(record)
        };
        using var response = await HttpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> GetAsync(string userId, string itemId, string apiKey)
    {
        WifiOnlySyncGuard.EnsureAllowed();
        var uri = AddApiKey(CreateResourceUri(userId, itemId), apiKey, required: false);
        using var response = await HttpClient.GetAsync(uri);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public static JsonStorageResourceIds ParseResourceUri(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            var relativePath = value.StartsWith("/", StringComparison.Ordinal)
                ? value
                : $"/{value.TrimStart('/')}";
            uri = new Uri($"https://api.jsonstorage.net{relativePath}");
        }

        var expectedBase = new Uri(BaseUrl);
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(uri.Host, expectedBase.Host, StringComparison.OrdinalIgnoreCase) ||
            uri.Port != expectedBase.Port ||
            segments.Length != 4 ||
            !string.Equals(segments[0], "v1", StringComparison.Ordinal) ||
            !string.Equals(segments[1], "json", StringComparison.Ordinal))
        {
            throw new InvalidDataException("The JsonStorage.net resource URI is invalid.");
        }

        var userId = Uri.UnescapeDataString(segments[2]);
        var itemId = Uri.UnescapeDataString(segments[3]);
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(itemId) ||
            userId.Contains('/') ||
            itemId.Contains('/'))
        {
            throw new InvalidDataException("The JsonStorage.net resource URI is invalid.");
        }

        return new JsonStorageResourceIds(userId, itemId);
    }

    private static Uri CreateResourceUri(string userId, string itemId)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(itemId))
            throw new InvalidOperationException("Enter the JsonStorage.net user ID and item ID before syncing.");

        return new Uri($"{BaseUrl}/{Uri.EscapeDataString(userId)}/{Uri.EscapeDataString(itemId)}");
    }

    private static Uri AddApiKey(Uri uri, string apiKey, bool required)
    {
        if (required && string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Enter a JsonStorage.net API key before syncing.");

        var builder = new UriBuilder(uri)
        {
            Query = string.IsNullOrWhiteSpace(apiKey)
                ? string.Empty
                : $"apiKey={Uri.EscapeDataString(apiKey)}"
        };
        return builder.Uri;
    }

}
