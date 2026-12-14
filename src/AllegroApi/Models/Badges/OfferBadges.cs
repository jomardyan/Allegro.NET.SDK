using System.Text.Json.Serialization;

namespace AllegroApi.Models.Badges;

/// <summary>A page of badges assigned to the seller's offers.</summary>
public record BadgesList
{
    [JsonPropertyName("badges")]
    public List<Badge> Badges { get; init; } = new();
}

/// <summary>One offer's participation in a badge campaign.</summary>
public record Badge
{
    [JsonPropertyName("offer")]
    public BadgeApplicationOffer Offer { get; init; } = new();

    [JsonPropertyName("campaign")]
    public OfferBadgeCampaign Campaign { get; init; } = new();

    [JsonPropertyName("publication")]
    public PublicationTimePolicy? Publication { get; init; }

    [JsonPropertyName("prices")]
    public BadgePrices? Prices { get; init; }

    [JsonPropertyName("process")]
    public BadgeProcess Process { get; init; } = new();

    [JsonPropertyName("campaignStock")]
    public BadgeStock? CampaignStock { get; init; }
}

/// <summary>The campaign that issued an offer's badge.</summary>
public record OfferBadgeCampaign
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}

/// <summary>Prices associated with an assigned badge.</summary>
public record BadgePrices
{
    [JsonPropertyName("market")]
    public BadgePrice? Market { get; init; }

    [JsonPropertyName("bargain")]
    public BadgePrice? Bargain { get; init; }

    [JsonPropertyName("subsidy")]
    public BadgeSubsidyPrices? Subsidy { get; init; }
}

/// <summary>Target and seller prices used in price reconciliation.</summary>
public record BadgeSubsidyPrices
{
    [JsonPropertyName("targetPrice")]
    public BadgePrice? TargetPrice { get; init; }

    [JsonPropertyName("sellerPrice")]
    public BadgePrice? SellerPrice { get; init; }
}

/// <summary>The badge's publication workflow and any reasons for rejection.</summary>
public record BadgeProcess
{
    /// <summary>IN_VERIFICATION, WAITING_FOR_PUBLICATION, ACTIVE, FINISHED, or DECLINED.</summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("rejectionReasons")]
    public List<BadgeApplicationRejectionReason>? RejectionReasons { get; init; }
}
