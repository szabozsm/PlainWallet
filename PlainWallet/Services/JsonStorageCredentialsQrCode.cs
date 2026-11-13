using System.Text.Json;

namespace PlainWallet.Services;

public sealed record JsonStorageCredentials(string ApiKey, string UserId, string ItemId);

public static class JsonStorageCredentialsQrCode
{
    private const string LegacyPayloadMarker = "PJS1";
    private const string PayloadMarker = "PJS2";

    public static bool HasAllCredentials(string? apiKey, string? userId, string? itemId) =>
        !string.IsNullOrWhiteSpace(apiKey) &&
        !string.IsNullOrWhiteSpace(userId) &&
        !string.IsNullOrWhiteSpace(itemId);

    public static string Encode(string apiKey, string userId, string itemId)
    {
        if (!HasAllCredentials(apiKey, userId, itemId))
            throw new ArgumentException("The JsonStorage.net API key, user ID, and item ID are required.");

        return JsonSerializer.Serialize(new[] { PayloadMarker, apiKey, userId, itemId });
    }

    public static bool TryDecode(string? value, out JsonStorageCredentials? credentials)
    {
        credentials = null;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            using var document = JsonDocument.Parse(value);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array ||
                (root.GetArrayLength() != 3 && root.GetArrayLength() != 4) ||
                root[0].ValueKind != JsonValueKind.String ||
                root[1].ValueKind != JsonValueKind.String)
            {
                return false;
            }

            var apiKey = root[1].GetString();
            JsonStorageResourceIds resourceIds;
            if (root.GetArrayLength() == 3 && root[0].GetString() == LegacyPayloadMarker)
            {
                if (root[2].ValueKind != JsonValueKind.String)
                    return false;

                resourceIds = JsonStorageClient.ParseResourceUri(root[2].GetString()!);
            }
            else if (root.GetArrayLength() == 4 &&
                     root[0].GetString() == PayloadMarker &&
                     root[2].ValueKind == JsonValueKind.String &&
                     root[3].ValueKind == JsonValueKind.String)
            {
                resourceIds = new JsonStorageResourceIds(root[2].GetString()!, root[3].GetString()!);
            }
            else
            {
                return false;
            }

            if (!HasAllCredentials(apiKey, resourceIds.UserId, resourceIds.ItemId))
                return false;

            credentials = new JsonStorageCredentials(apiKey!, resourceIds.UserId, resourceIds.ItemId);
            return true;
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or UriFormatException)
        {
            return false;
        }
    }
}
