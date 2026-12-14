using System.Text.Json.Serialization;

namespace AllegroApi.Models.Images;

public record ImageUploadResponse
{
    [JsonPropertyName("location")]
    public string? Location { get; init; }

    [JsonPropertyName("expiresAt")]
    public DateTime? ExpiresAt { get; init; }
}

public record ImageUploadByUrlRequest
{
    [JsonPropertyName("isAiCoCreated")]
    public bool? IsAiCoCreated { get; init; }

    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;
}

/// <summary>Images generated or substantially modified with AI.</summary>
public record AiCoCreatedContent(List<Products.ImageUrl>? Images);
