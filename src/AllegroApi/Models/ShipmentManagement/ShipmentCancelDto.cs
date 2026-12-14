using System.Text.Json.Serialization;

namespace AllegroApi.Models.ShipmentManagement;

/// <summary>
/// Command to cancel a shipment.
/// </summary>
public record ShipmentCancelCommandDto
{
    /// <summary>
    /// Command identifier (UUID).
    /// </summary>
    [JsonPropertyName("commandId")]
    public string? Id { get; init; }

    /// <summary>
    /// Shipment identifier to cancel.
    /// </summary>
    [JsonIgnore]
    public string? ShipmentId
    {
        get => Input?.ShipmentId;
        init => Input = new ShipmentCancelRequestDto(value);
    }

    public ShipmentCancelRequestDto? Input { get; init; }
}

/// <summary>
/// Status of shipment cancellation command.
/// </summary>
public record CancelShipmentCommandStatusDto
{
    public string? ShipmentId { get; init; }

    /// <summary>
    /// Command identifier.
    /// </summary>
    [JsonPropertyName("commandId")]
    public string? Id { get; init; }

    /// <summary>
    /// Command status (e.g., "IN_PROGRESS", "SUCCESS", "ERROR").
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>
    /// Error details (if status is ERROR).
    /// </summary>
    [JsonPropertyName("errors")]
    public List<ErrorDto>? Errors { get; init; }
}

/// <summary>
/// Full shipment details.
/// </summary>
public record ShipmentDetailsDto
{
    public string? DeliveryMethodId { get; init; }
    public string? CredentialsId { get; init; }
    public string? Carrier { get; init; }
    public string? ReferenceNumber { get; init; }
    public string? LabelFormat { get; init; }
    public bool? PickupAvailable { get; init; }
    public List<string>? Transport { get; init; }
    public DateTimeOffset? CanceledDate { get; init; }
    public ShipmentMoneyDto? Insurance { get; init; }
    public CashOnDeliveryDto? CashOnDelivery { get; init; }
    public List<string>? AdditionalServices { get; init; }
    public Dictionary<string, string>? AdditionalProperties { get; init; }

    /// <summary>Per-package waybills, including each carrier involved in transportation.</summary>
    [JsonPropertyName("packages")]
    public List<ShipmentPackage>? Packages { get; init; }

    /// <summary>
    /// Shipment identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Tracking number.
    /// </summary>
    [JsonPropertyName("trackingNumber")]
    public string? TrackingNumber { get; init; }

    /// <summary>
    /// Delivery service used.
    /// </summary>
    [JsonPropertyName("deliveryService")]
    public DeliveryServiceDto? DeliveryService { get; init; }

    /// <summary>
    /// Sender information.
    /// </summary>
    [JsonPropertyName("sender")]
    public ShipmentAddressDto? Sender { get; init; }

    /// <summary>
    /// Receiver information.
    /// </summary>
    [JsonPropertyName("receiver")]
    public ShipmentAddressDto? Receiver { get; init; }

    /// <summary>
    /// Parcels in the shipment.
    /// </summary>
    [JsonPropertyName("parcels")]
    public List<ParcelDto>? Parcels { get; init; }

    /// <summary>
    /// Shipment status.
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>
    /// Creation date and time.
    /// </summary>
    [JsonPropertyName("createdDate")]
    public DateTime? CreatedAt { get; init; }
}

public record ShipmentCancelRequestDto(string? ShipmentId);

public record ShipmentPackage(string? Waybill, string? Type, List<TransportingInfo>? TransportingInfo)
{
    public DimensionValue? Length { get; init; }
    public DimensionValue? Width { get; init; }
    public DimensionValue? Height { get; init; }
    public WeightValue? Weight { get; init; }
    public string? TextOnLabel { get; init; }
}

/// <summary>CarrierWaybill may be empty until the carrier assigns a tracking number.</summary>
public record TransportingInfo(string CarrierId, string CarrierWaybill);
