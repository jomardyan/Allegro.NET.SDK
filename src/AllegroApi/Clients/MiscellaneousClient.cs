using AllegroApi.Http;
using AllegroApi.Models.Miscellaneous;

namespace AllegroApi.Clients;

/// <summary>
/// Client for miscellaneous API endpoints (charity, bidding, affiliate, deposits, compatibility).
/// </summary>
public class MiscellaneousClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the MiscellaneousClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public MiscellaneousClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    #region Charity

    /// <summary>
    /// Legacy method for <c>/charity/campaigns</c>, which is absent from the current Allegro REST API specification.
    /// Use SearchFundraisingCampaignsAsync for campaign searches.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of charity campaigns.</returns>
    public System.Threading.Tasks.Task<CharityCampaignsList> GetCharityCampaignsAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<CharityCampaignsList>(
            "/charity/campaigns",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Searches for fundraising campaigns by name or organization prefix.
    /// Rate limit: 100 requests per 60 seconds.
    /// </summary>
    /// <param name="phrase">Fundraising campaign name or organization name prefix to search for.</param>
    /// <param name="limit">Maximum number of returned results (1-100, default: 20).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of matching fundraising campaigns.</returns>
    /// <exception cref="AllegroBadRequestException">Invalid or missing query parameters.</exception>
    /// <exception cref="AllegroAuthenticationException">Unauthorized.</exception>
    /// <exception cref="AllegroAuthorizationException">Forbidden.</exception>
    public System.Threading.Tasks.Task<FundraisingCampaigns> SearchFundraisingCampaignsAsync(
        string phrase,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phrase);
        if (limit is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        var queryParams = new Dictionary<string, string>
        {
            ["phrase"] = phrase,
            ["limit"] = limit.ToString()
        };
        return _httpClient.SendBetaAsync<FundraisingCampaigns>(
            HttpMethod.Get, "/charity/fundraising-campaigns", cancellationToken, queryParams);
    }

    #endregion

    #region Bidding

    /// <summary>
    /// Legacy method for <c>/sale/offers/bidding</c>, which is absent from the current Allegro REST API specification.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of bidding offers.</returns>
    public System.Threading.Tasks.Task<BiddingOffersList> GetBiddingOffersAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<BiddingOffersList>(
            "/sale/offers/bidding",
            null,
            cancellationToken);
    }

    #endregion

    #region Affiliate

    /// <summary>
    /// Legacy method for <c>/affiliate/program</c>, which is absent from the current Allegro REST API specification.
    /// Use GetCpsConversionsAsync for affiliate conversions.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Affiliate program details.</returns>
    public System.Threading.Tasks.Task<AffiliateProgramInfo> GetAffiliateProgramInfoAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<AffiliateProgramInfo>(
            "/affiliate/program",
            null,
            cancellationToken);
    }

    #endregion

    #region Deposits

    /// <summary>
    /// Legacy method for <c>/payments/deposit</c>, which is absent from the current Allegro REST API specification.
    /// Use GetDepositTypesAsync for available deposit types.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Deposit information.</returns>
    public System.Threading.Tasks.Task<DepositInfo> GetDepositInfoAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<DepositInfo>(
            "/payments/deposit",
            null,
            cancellationToken);
    }

    #endregion

    #region Product Compatibility

    /// <summary>
    /// Legacy method for <c>/sale/products/{productId}/compatibility</c>, which is absent from the current Allegro REST API specification.
    /// Use GetCompatibilityListSuggestionsAsync for compatibility suggestions.
    /// </summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Product compatibility details.</returns>
    public System.Threading.Tasks.Task<ProductCompatibility> GetProductCompatibilityAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(productId);
        return _httpClient.GetAsync<ProductCompatibility>(
            $"/sale/products/{AllegroHttpClient.PathSegment(productId)}/compatibility",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets list of categories where compatibility list is supported.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of categories that support compatibility lists.</returns>
    public System.Threading.Tasks.Task<CompatibilityListSupportedCategoriesDto> GetCompatibilityListSupportedCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<CompatibilityListSupportedCategoriesDto>(
            "/sale/compatibility-list/supported-categories",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets suggested compatibility list for given offer or product.
    /// </summary>
    /// <param name="offerId">Offer identifier (optional).</param>
    /// <param name="productId">Product identifier (optional).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Suggested compatibility list.</returns>
    public System.Threading.Tasks.Task<CompatibilityList> GetCompatibilityListSuggestionsAsync(
        string? offerId = null,
        string? productId = null,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string>();
        if (!string.IsNullOrEmpty(offerId))
            queryParams["offer.id"] = offerId;
        if (!string.IsNullOrEmpty(productId))
            queryParams["product.id"] = productId;

        return _httpClient.GetAsync<CompatibilityList>(
            "/sale/compatibility-list-suggestions",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    private static Dictionary<string, string> BuildCompatibilityQuery(string? type, int offset, int limit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        if (limit is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(limit));

        return new Dictionary<string, string>
        {
            ["type"] = type,
            ["offset"] = offset.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["limit"] = limit.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
    }

    /// <summary>
    /// Gets list of compatible product groups.
    /// </summary>
    /// <param name="type">Required itemsType from a supported category with inputType ID.</param>
    /// <param name="offset">Number of elements to skip (default: 0).</param>
    /// <param name="limit">Number of elements to return (default: 60, max: 200).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of compatible product groups.</returns>
    public System.Threading.Tasks.Task<CompatibleProductsGroupsDto> GetCompatibleProductGroupsAsync(
        string? type = null,
        int offset = 0,
        int limit = 60,
        CancellationToken cancellationToken = default)
    {
        var queryParams = BuildCompatibilityQuery(type, offset, limit);

        return _httpClient.GetAsync<CompatibleProductsGroupsDto>(
            "/sale/compatible-products/groups",
            queryParams,
            cancellationToken);
    }

    /// <summary>
    /// Gets list of compatible products.
    /// </summary>
    /// <param name="type">Required itemsType from a supported category with inputType ID.</param>
    /// <param name="groupId">Group identifier (optional).</param>
    /// <param name="phrase">Search phrase (optional).</param>
    /// <param name="offset">Number of elements to skip (default: 0).</param>
    /// <param name="limit">Number of elements to return (default: 60, max: 200).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of compatible products.</returns>
    public System.Threading.Tasks.Task<CompatibleProductsListDto> GetCompatibleProductsAsync(
        string? type = null,
        string? groupId = null,
        string? phrase = null,
        int offset = 0,
        int limit = 60,
        CancellationToken cancellationToken = default)
    {
        var queryParams = BuildCompatibilityQuery(type, offset, limit);
        if (!string.IsNullOrEmpty(groupId))
            queryParams["group.id"] = groupId;
        if (!string.IsNullOrEmpty(phrase))
            queryParams["phrase"] = phrase;

        return _httpClient.GetAsync<CompatibleProductsListDto>(
            "/sale/compatible-products",
            queryParams,
            cancellationToken);
    }

    #endregion

    #region Offer Events

    /// <summary>
    /// Gets events about the seller's offers from the last 24 hours.
    /// Use SellerOfferEvent.CampaignParticipationChanged to track campaign participation.
    /// Rate limit: 900 requests per 60 seconds.
    /// </summary>
    /// <param name="from">Event identifier to start from (optional).</param>
    /// <param name="limit">Number of events to return (max: 1000, default: 100).</param>
    /// <param name="type">Filter by event type (optional).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of offer events.</returns>
    public System.Threading.Tasks.Task<SellerOfferEventsResponse> GetOfferEventsAsync(
        string? from = null,
        int? limit = null,
        string? type = null,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string>();
        if (!string.IsNullOrEmpty(from))
            queryParams["from"] = from;
        if (limit.HasValue)
            queryParams["limit"] = limit.Value.ToString();
        if (!string.IsNullOrEmpty(type))
            queryParams["type"] = type;

        return _httpClient.GetAsync<SellerOfferEventsResponse>(
            "/sale/offer-events",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    #endregion

    #region Deposits

    /// <summary>
    /// Gets deposit types available when creating an offer.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of available deposit types.</returns>
    public System.Threading.Tasks.Task<DepositTypeResponse> GetDepositTypesAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<DepositTypeResponse>(
            "/deposit/types",
            null,
            cancellationToken);
    }

    #endregion

    #region CPS Conversions

    /// <summary>
    /// Lists CPS (Cost Per Sale) conversions for specific filters.
    /// Rate limit: Standard API limits apply.
    /// </summary>
    /// <param name="orderCreatedAtGte">Minimum order creation date (optional).</param>
    /// <param name="orderCreatedAtLte">Maximum order creation date (optional).</param>
    /// <param name="lastModifiedAtGte">Minimum last modification date (optional).</param>
    /// <param name="lastModifiedAtLte">Maximum last modification date (optional).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of CPS conversions.</returns>
    public System.Threading.Tasks.Task<CpsConversionResponse> GetCpsConversionsAsync(
        DateTime? orderCreatedAtGte = null,
        DateTime? orderCreatedAtLte = null,
        DateTime? lastModifiedAtGte = null,
        DateTime? lastModifiedAtLte = null,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string>();
        if (orderCreatedAtGte.HasValue)
            queryParams["orderCreatedAt.gte"] = orderCreatedAtGte.Value.ToString("o");
        if (orderCreatedAtLte.HasValue)
            queryParams["orderCreatedAt.lte"] = orderCreatedAtLte.Value.ToString("o");
        if (lastModifiedAtGte.HasValue)
            queryParams["lastModifiedAt.gte"] = lastModifiedAtGte.Value.ToString("o");
        if (lastModifiedAtLte.HasValue)
            queryParams["lastModifiedAt.lte"] = lastModifiedAtLte.Value.ToString("o");

        return _httpClient.SendBetaAsync<CpsConversionResponse>(
            HttpMethod.Get, "/affiliate/conversions/cps", cancellationToken, queryParams);
    }

    #endregion

    #region Bidding

    /// <summary>
    /// Gets the authenticated user's current bid and the auction price.
    /// </summary>
    /// <param name="offerId">Auction offer identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task<PlaceBidResponse> GetBidAsync(
        string offerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(offerId);
        return _httpClient.GetAsync<PlaceBidResponse>(
            $"/bidding/offers/{AllegroHttpClient.PathSegment(offerId)}/bid", null, cancellationToken);
    }

    /// <summary>
    /// Places a bid in an auction.
    /// </summary>
    /// <param name="offerId">Offer identifier.</param>
    /// <param name="request">Bid details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Bid placement result.</returns>
    public System.Threading.Tasks.Task<PlaceBidResponse> PlaceBidAsync(
        string offerId,
        PlaceBidRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Currency);
        return _httpClient.PutAsync<PlaceBidRequest, PlaceBidResponse>(
            $"/bidding/offers/{AllegroHttpClient.PathSegment(offerId)}/bid",
            request,
            null,
            cancellationToken);
    }

    #endregion
}
