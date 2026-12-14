using System.Text.Json.Serialization;
using System.Globalization;

namespace AllegroApi.Models.Offers;

/// <summary>
/// Response from offer search
/// </summary>
public class OffersSearchResultDto
{
    [JsonPropertyName("offers")]
    public List<OfferListingDto> Offers { get; set; } = new();

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }
}

public class OfferListingDto
{
    [JsonPropertyName("isFulfillment")]
    public bool? IsFulfillment { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public Category? Category { get; set; }

    [JsonPropertyName("primaryImage")]
    public Image? PrimaryImage { get; set; }

    [JsonPropertyName("sellingMode")]
    public SellingMode? SellingMode { get; set; }

    [JsonPropertyName("stock")]
    public Stock? Stock { get; set; }

    [JsonPropertyName("publication")]
    public Publication? Publication { get; set; }

    [JsonPropertyName("delivery")]
    public Delivery? Delivery { get; set; }

    [JsonPropertyName("external")]
    public External? External { get; set; }
}

/// <summary>
/// Query parameters for searching offers
/// </summary>
public class OfferSearchParams
{
    public List<string>? OfferIds { get; set; }
    public string? Name { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? PriceAutomationRuleId { get; set; }
    public bool? PriceAutomationRuleIdEmpty { get; set; }
    public List<string>? PublicationStatus { get; set; }
    public string? PublicationMarketplace { get; set; }
    public List<string>? SellingModeFormat { get; set; }
    public List<string>? ExternalIds { get; set; }
    public string? DeliveryShippingRatesId { get; set; }
    public bool? DeliveryShippingRatesIdEmpty { get; set; }
    public string? Sort { get; set; }
    public int? Limit { get; set; }
    public int? Offset { get; set; }
    public string? CategoryId { get; set; }
    public bool? ProductIdEmpty { get; set; }
    public bool? ProductizationRequired { get; set; }
    public bool? B2bBuyableOnlyByBusiness { get; set; }
    public string? FundraisingCampaignId { get; set; }
    public bool? FundraisingCampaignIdEmpty { get; set; }
    public string? ReturnPolicyId { get; set; }

    public bool? IsFulfillment { get; set; }

    /// <summary>Dictionary view for existing callers. Use ToQueryPairs for repeated filters.</summary>
    public Dictionary<string, string> ToQueryParams() =>
        ToQueryPairs().GroupBy(pair => pair.Key)
            .ToDictionary(group => group.Key, group => string.Join(",", group.Select(pair => pair.Value)));

    /// <summary>Preserves each occurrence of a multi-value filter for the query string.</summary>
    public IEnumerable<KeyValuePair<string, string>> ToQueryPairs()
    {

        if (OfferIds != null)
            foreach (var id in OfferIds)
                yield return new("offer.id", id);

        if (!string.IsNullOrEmpty(Name))
            yield return new("name", Name);

        if (MinPrice.HasValue)
            yield return new("sellingMode.price.amount.gte", MinPrice.Value.ToString("F2", CultureInfo.InvariantCulture));

        if (MaxPrice.HasValue)
            yield return new("sellingMode.price.amount.lte", MaxPrice.Value.ToString("F2", CultureInfo.InvariantCulture));

        if (!string.IsNullOrEmpty(PriceAutomationRuleId))
            yield return new("sellingMode.priceAutomation.rule.id", PriceAutomationRuleId);

        if (PriceAutomationRuleIdEmpty.HasValue)
            yield return new("sellingMode.priceAutomation.rule.id.empty", PriceAutomationRuleIdEmpty.Value.ToString().ToLowerInvariant());

        if (PublicationStatus != null)
            foreach (var status in PublicationStatus)
                yield return new("publication.status", status);

        if (!string.IsNullOrEmpty(PublicationMarketplace))
            yield return new("publication.marketplace", PublicationMarketplace);

        if (SellingModeFormat != null)
            foreach (var format in SellingModeFormat)
                yield return new("sellingMode.format", format);

        if (ExternalIds != null)
            foreach (var id in ExternalIds)
                yield return new("external.id", id);

        if (!string.IsNullOrEmpty(DeliveryShippingRatesId))
            yield return new("delivery.shippingRates.id", DeliveryShippingRatesId);

        if (DeliveryShippingRatesIdEmpty.HasValue)
            yield return new("delivery.shippingRates.id.empty", DeliveryShippingRatesIdEmpty.Value.ToString().ToLowerInvariant());

        if (!string.IsNullOrEmpty(Sort))
            yield return new("sort", Sort);

        if (Limit.HasValue)
            yield return new("limit", Limit.Value.ToString());

        if (Offset.HasValue)
            yield return new("offset", Offset.Value.ToString());

        if (!string.IsNullOrEmpty(CategoryId))
            yield return new("category.id", CategoryId);

        if (ProductIdEmpty.HasValue)
            yield return new("product.id.empty", ProductIdEmpty.Value.ToString().ToLowerInvariant());

        if (ProductizationRequired.HasValue)
            yield return new("productizationRequired", ProductizationRequired.Value.ToString().ToLowerInvariant());

        if (B2bBuyableOnlyByBusiness.HasValue)
            yield return new("b2b.buyableOnlyByBusiness", B2bBuyableOnlyByBusiness.Value.ToString().ToLowerInvariant());

        if (!string.IsNullOrEmpty(FundraisingCampaignId))
            yield return new("fundraisingCampaign.id", FundraisingCampaignId);

        if (FundraisingCampaignIdEmpty.HasValue)
            yield return new("fundraisingCampaign.id.empty", FundraisingCampaignIdEmpty.Value.ToString().ToLowerInvariant());

        if (!string.IsNullOrEmpty(ReturnPolicyId))
            yield return new("afterSalesServices.returnPolicy.id", ReturnPolicyId);

        if (IsFulfillment.HasValue)
            yield return new("isFulfillment", IsFulfillment.Value.ToString().ToLowerInvariant());
    }
}
