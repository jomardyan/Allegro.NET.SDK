using System.Text.Json.Serialization;

namespace AllegroApi.Models.ShipmentManagement;

/// <summary>
/// Response containing available delivery services.
/// </summary>
public record DeliveryServicesDto
{
    /// <summary>
    /// List of available delivery services.
    /// </summary>
    [JsonPropertyName("services")]
    public List<DeliveryServiceDto>? DeliveryServices { get; init; }
}

/// <summary>
/// Represents a single delivery service.
/// </summary>
public record DeliveryServiceDto
{
    /// <summary>
    /// Delivery service identifier.
    /// </summary>
    [JsonIgnore]
    public string? Id
    {
        get => ServiceId?.DeliveryMethodId;
        init => ServiceId = value == null ? null : new DeliveryServiceId(value, null);
    }

    [JsonPropertyName("id")]
    public DeliveryServiceId? ServiceId { get; init; }

    public string? Owner { get; init; }
    public List<string>? Marketplaces { get; init; }
    public List<string>? PackageTypes { get; init; }
    public List<DeliveryAdditionalServiceDto>? AdditionalServices { get; init; }
    public List<DeliveryAdditionalPropertyDto>? AdditionalProperties { get; init; }
    public DeliveryLimit? Insurance { get; init; }
    public CashOnDeliveryLimit? CashOnDelivery { get; init; }
    public Dictionary<string, string>? Features { get; init; }

    /// <summary>
    /// Delivery service name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Carrier providing the service.
    /// </summary>
    [JsonPropertyName("carrierId")]
    public string? Carrier { get; init; }

    /// <summary>
    /// Service type (e.g., "PARCEL").
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }
}

public record DeliveryServiceId(string DeliveryMethodId, string? CredentialsId);

public record DeliveryLimit(decimal? Limit, string? Currency);

public record CashOnDeliveryLimit(decimal? Limit, string? Currency, string? PaymentType, bool? ForceRequireIban);
