using System.Text.Json.Serialization;

namespace AllegroApi.Models.Pricing;

/// <summary>
/// Represents Allegro Prices consent response for an offer across marketplaces.
/// </summary>
public record AllegroPricesOfferConsentResponse
{
    /// <summary>
    /// Consent status for the base marketplace (ALLOWED, DENIED, or NOT_AVAILABLE).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Consent statuses for additional marketplaces.
    /// </summary>
    [JsonPropertyName("additionalMarketplaces")]
    public Dictionary<string, MarketplaceConsent>? AdditionalMarketplaces { get; init; }
}

/// <summary>
/// Represents consent status for a specific marketplace.
/// </summary>
public record MarketplaceConsent
{
    /// <summary>
    /// Consent status (ALLOWED, DENIED, or NOT_AVAILABLE).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
}

/// <summary>
/// Request to update Allegro Prices consent for an offer.
/// </summary>
public record AllegroPricesOfferConsentRequest
{
    /// <summary>
    /// Consent status for the base marketplace (ALLOWED or DENIED).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Consent statuses for additional marketplaces.
    /// </summary>
    [JsonPropertyName("additionalMarketplaces")]
    public Dictionary<string, MarketplaceConsent>? AdditionalMarketplaces { get; init; }
}

/// <summary>
/// Represents Allegro Prices account eligibility information.
/// </summary>
public record AllegroPricesAccountEligibility
{
    /// <summary>
    /// Whether the account is eligible for Allegro Prices program.
    /// </summary>
    [JsonPropertyName("eligible")]
    public bool Eligible { get; init; }

    /// <summary>
    /// Reason code if not eligible.
    /// </summary>
    [JsonPropertyName("reasonCode")]
    public string? ReasonCode { get; init; }

    /// <summary>
    /// Human-readable reason message.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// Represents Allegro Prices account consent status.
/// </summary>
public record AllegroPricesAccountConsent
{
    /// <summary>
    /// Global consent status for the account (ALLOWED, DENIED).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Consent statuses per marketplace.
    /// </summary>
    [JsonPropertyName("marketplaces")]
    public Dictionary<string, MarketplaceConsent>? Marketplaces { get; init; }
}

/// <summary>
/// Request to update Allegro Prices account consent.
/// </summary>
public record AllegroPricesAccountConsentRequest
{
    /// <summary>
    /// Global consent status (ALLOWED or DENIED).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Consent statuses per marketplace.
    /// </summary>
    [JsonPropertyName("marketplaces")]
    public Dictionary<string, MarketplaceConsent>? Marketplaces { get; init; }
}

/// <summary>
/// Represents an Alle Discount campaign.
/// </summary>
public record AlleDiscountCampaign
{
    public string? Type { get; init; }
    public AlleDiscountWindow? Visibility { get; init; }
    public AlleDiscountWindow? Application { get; init; }
    public AlleDiscountWindow? Publication { get; init; }
    public SubsidyMarketplace? Marketplace { get; init; }

    /// <summary>
    /// Campaign identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Campaign name.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Campaign description.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>
    /// Campaign start date (ISO 8601).
    /// </summary>
    [JsonPropertyName("startDate")]
    public string? StartDate { get; init; }

    /// <summary>
    /// Campaign end date (ISO 8601).
    /// </summary>
    [JsonPropertyName("endDate")]
    public string? EndDate { get; init; }

    /// <summary>
    /// Campaign status (ACTIVE, INACTIVE, ENDED).
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Marketplace identifier.
    /// </summary>
    [JsonIgnore]
    public string? MarketplaceId
    {
        get => Marketplace?.Id;
        init => Marketplace = value is null ? null : new SubsidyMarketplace { Id = value };
    }
}

public record AlleDiscountWindow(string Type, DateTimeOffset? From, DateTimeOffset? To);

/// <summary>
/// List of Alle Discount campaigns.
/// </summary>
public record AlleDiscountCampaigns
{
    /// <summary>
    /// List of campaigns.
    /// </summary>
    [JsonPropertyName("alleDiscountCampaigns")]
    public List<AlleDiscountCampaign> Campaigns { get; init; } = new();
}

/// <summary>
/// Request to submit offers to Alle Discount campaign.
/// </summary>
public record AlleDiscountSubmitOffersRequest
{
    /// <summary>Optional UUID for tracking this submission.</summary>
    public string? CommandId { get; init; }

    /// <summary>Required price the seller agrees to charge for this offer.</summary>
    public SubsidyMoney? ProposedPrice { get; init; }

    /// <summary>
    /// Campaign identifier.
    /// </summary>
    [JsonPropertyName("campaignId")]
    public string CampaignId { get; init; } = string.Empty;

    /// <summary>
    /// Exactly one offer identifier per submission.
    /// </summary>
    [JsonPropertyName("offerIds")]
    public List<string> OfferIds { get; init; } = new();
}

/// <summary>
/// Request to withdraw offers from Alle Discount campaign.
/// </summary>
public record AlleDiscountWithdrawOffersRequest
{
    /// <summary>Optional UUID for tracking this withdrawal.</summary>
    public string? CommandId { get; init; }

    /// <summary>Required participation ID returned by the submitted offers endpoint.</summary>
    public string? ParticipationId { get; init; }

    /// <summary>
    /// Legacy field. Withdrawal uses ParticipationId.
    /// </summary>
    [JsonPropertyName("campaignId")]
    public string CampaignId { get; init; } = string.Empty;

    /// <summary>
    /// Legacy field. Withdrawal uses ParticipationId.
    /// </summary>
    [JsonPropertyName("offerIds")]
    public List<string> OfferIds { get; init; } = new();
}

/// <summary>
/// Response from submit/withdraw command.
/// </summary>
public record AlleDiscountCommandResponse
{
    /// <summary>
    /// Command identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    public AlleDiscountCommandInput? Input { get; init; }
    public AlleDiscountCommandOutput? Output { get; init; }

    /// <summary>Command status (NEW, IN_PROGRESS, SUCCESSFUL, FAILED).</summary>
    [JsonIgnore]
    public string Status
    {
        get => Output?.Status ?? string.Empty;
        init => Output = (Output ?? new AlleDiscountCommandOutput()) with { Status = value };
    }
}

/// <summary>
/// List of eligible offers for a campaign.
/// </summary>
public record AlleDiscountEligibleOffers
{
    public List<AlleDiscountEligibleOffer> EligibleOffers { get; init; } = new();
    public int TotalCount { get; init; }

    /// <summary>Offer IDs on this page.</summary>
    [JsonIgnore]
    public List<string> Offers
    {
        get => EligibleOffers.Select(item => item.Id).ToList();
        init => EligibleOffers = value.Select(id => new AlleDiscountEligibleOffer(id)).ToList();
    }

    /// <summary>
    /// Number of eligible offers on this page.
    /// </summary>
    [JsonPropertyName("count")]
    public int Count { get; init; }
}

/// <summary>
/// List of submitted offers in a campaign.
/// </summary>
public record AlleDiscountSubmittedOffers
{
    public List<AlleDiscountSubmittedOffer> SubmittedOffers { get; init; } = new();
    public int TotalCount { get; init; }

    /// <summary>Offer IDs on this page.</summary>
    [JsonIgnore]
    public List<string> Offers
    {
        get => SubmittedOffers.Select(item => item.Offer.Id).ToList();
        init => SubmittedOffers = value.Select(id => new AlleDiscountSubmittedOffer(new AlleDiscountReference(id))).ToList();
    }

    /// <summary>
    /// Number of submitted offers on this page.
    /// </summary>
    [JsonPropertyName("count")]
    public int Count { get; init; }
}

public record AlleDiscountReference([property: JsonPropertyName("id")] string Id);
public record AlleDiscountParticipation(string ParticipationId);

public record AlleDiscountCommandInput
{
    [JsonPropertyName("offer")]
    public AlleDiscountReference? Offer { get; init; }

    [JsonPropertyName("campaign")]
    public AlleDiscountReference? Campaign { get; init; }

    [JsonPropertyName("proposedPrice")]
    public SubsidyMoney? ProposedPrice { get; init; }

    [JsonPropertyName("participationId")]
    public string? ParticipationId { get; init; }
}

public record AlleDiscountCommandOutput
{
    public string? Status { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public AlleDiscountParticipation? NewOfferParticipation { get; init; }
    public AlleDiscountParticipation? WithdrawnOfferParticipation { get; init; }
    public List<Common.Error>? Errors { get; init; }
}

public record AlleDiscountEligibleOffer(string Id)
{
    public AlleDiscountReference? Product { get; init; }
    public SubsidyMoney? BasePrice { get; init; }
    public AlleDiscountEligibility? AlleDiscount { get; init; }
}

public record AlleDiscountEligibility(
    AlleDiscountConditions? CampaignConditions,
    SubsidyMoney? RequiredMerchantPrice,
    AlleDiscountMinimumDiscount? MinimumGuaranteedDiscount);

public record AlleDiscountMinimumDiscount(string Percentage);
public record AlleDiscountConditions(bool MeetsConditions, List<Common.Error>? Violations);

public record AlleDiscountSubmittedOffer(AlleDiscountReference Offer)
{
    public string? ParticipationId { get; init; }
    public AlleDiscountReference? Campaign { get; init; }
    public AlleDiscountPrices? Prices { get; init; }
    public AlleDiscountProcess? Process { get; init; }
    public int? PurchaseLimit { get; init; }
}

public record AlleDiscountPrices(
    SubsidyMoney? ProposedPrice, SubsidyMoney? MinimalPriceReduction, SubsidyMoney? MaximumSellingPrice);

public record AlleDiscountProcess(string Status, List<Common.Error>? Errors);
