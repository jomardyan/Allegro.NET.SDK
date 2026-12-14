namespace AllegroApi.Models.Badges;

/// <summary>A page of selected offers and the total matching the filters.</summary>
public record SelectedOffersResponse(List<SelectedOffer> SelectedOffers, long Count, long TotalCount);

public record SelectedOffer(
    SelectedOfferReference Offer,
    SelectedOfferReference? Product,
    SelectedOfferConditions OfferConditions,
    SelectedOfferPrices? Prices,
    SelectedOfferRestrictions? Restrictions);

public record SelectedOfferReference(string Id);

public record SelectedOfferConditions(bool MeetsConditions, List<SelectedOfferViolation>? Violations);

public record SelectedOfferViolation(string Code, string Message);

public record SelectedOfferPrices(BadgePrice? Base);

public record SelectedOfferRestrictions(BadgePrice? MaxPartnerPrice, CampaignStock? CampaignStock);

public record CampaignStock(int? Min, int? Max);
