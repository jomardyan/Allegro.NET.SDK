using System.Text.Json.Serialization;

namespace AllegroApi.Models.ShipmentManagement;

/// <summary>
/// Request for shipment labels.
/// </summary>
public record LabelRequestDto
{
    /// <summary>
    /// List of shipment identifiers to generate labels for.
    /// </summary>
    [JsonPropertyName("shipmentIds")]
    public List<string>? ShipmentIds { get; init; }

    /// <summary>
    /// Legacy field. Select PDF or ZPL with ShipmentCreateRequestDto.LabelFormat.
    /// </summary>
    [JsonIgnore]
    public string? Format { get; init; }

    /// <summary>PDF page size, A4 or A6.</summary>
    public string? PageSize { get; init; }
    public bool? CutLine { get; init; }
    public LabelSummaryReport? SummaryReport { get; init; }
}

public record LabelSummaryReport(string Placement, List<string> Fields);

/// <summary>
/// Request for shipment protocol containing multiple shipments.
/// </summary>
public record ShipmentIdsDto
{
    /// <summary>
    /// List of shipment identifiers to include in the protocol.
    /// </summary>
    [JsonPropertyName("shipmentIds")]
    public List<string>? ShipmentIds { get; init; }
}
