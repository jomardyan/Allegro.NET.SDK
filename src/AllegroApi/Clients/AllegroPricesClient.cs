using AllegroApi.Http;
using AllegroApi.Models.Pricing;

namespace AllegroApi.Clients;

/// <summary>
/// Client for Allegro Prices and Alle Discount operations.
/// Manages automated pricing features and discount campaigns.
/// </summary>
public class AllegroPricesClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the AllegroPricesClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public AllegroPricesClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    #region Allegro Prices - Consent Management

    /// <summary>
    /// Gets the current Allegro Prices consent state for an offer across all marketplaces.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Consent status for the offer on each marketplace.</returns>
    [Obsolete("This endpoint was removed from the Allegro API. Use QueryOffersAsync / SubmitOffersToAllegroPricesAsync / ExcludeOffersAsync instead.", true)]
    public System.Threading.Tasks.Task<AllegroPricesOfferConsentResponse> GetOfferConsentAsync(
        string offerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        return _httpClient.GetAsync<AllegroPricesOfferConsentResponse>(
            $"/sale/allegro-prices-offer-consents/{AllegroHttpClient.PathSegment(offerId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates the Allegro Prices consent for an offer on chosen marketplaces.
    /// </summary>
    /// <param name="offerId">The offer identifier.</param>
    /// <param name="request">Consent update request with status per marketplace.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated consent status.</returns>
    [Obsolete("This endpoint was removed from the Allegro API. Use QueryOffersAsync / SubmitOffersToAllegroPricesAsync / ExcludeOffersAsync instead.", true)]
    public System.Threading.Tasks.Task<AllegroPricesOfferConsentResponse> UpdateOfferConsentAsync(
        string offerId,
        AllegroPricesOfferConsentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offerId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PutAsync<AllegroPricesOfferConsentRequest, AllegroPricesOfferConsentResponse>(
            $"/sale/allegro-prices-offer-consents/{AllegroHttpClient.PathSegment(offerId)}",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Checks if the account is eligible for the Allegro Prices program.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Eligibility status with reason if not eligible.</returns>
    [Obsolete("This endpoint was removed from the Allegro API. Use GetAccountParticipationAsync instead.", true)]
    public System.Threading.Tasks.Task<AllegroPricesAccountEligibility> GetAccountEligibilityAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<AllegroPricesAccountEligibility>(
            "/sale/allegro-prices-account-eligibility",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the global Allegro Prices consent status for the account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Account-level consent status per marketplace.</returns>
    [Obsolete("This endpoint was removed from the Allegro API. Use GetAccountParticipationAsync instead.", true)]
    public System.Threading.Tasks.Task<AllegroPricesAccountConsent> GetAccountConsentAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<AllegroPricesAccountConsent>(
            "/sale/allegro-prices-account-consent",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates the global Allegro Prices consent for the account.
    /// </summary>
    /// <param name="request">Consent update request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated account consent status.</returns>
    [Obsolete("This endpoint was removed from the Allegro API. Use UpdateAccountParticipationAsync instead.", true)]
    public System.Threading.Tasks.Task<AllegroPricesAccountConsent> UpdateAccountConsentAsync(
        AllegroPricesAccountConsentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PutAsync<AllegroPricesAccountConsentRequest, AllegroPricesAccountConsent>(
            "/sale/allegro-prices-account-consent",
            request,
            null,
            cancellationToken);
    }

    #endregion

    #region Alle Discount - Campaign Management

    /// <summary>
    /// Gets the list of available Alle Discount campaigns.
    /// </summary>
    /// <param name="marketplaceId">Optional marketplace filter (e.g., "allegro-pl").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of discount campaigns.</returns>
    public async System.Threading.Tasks.Task<AlleDiscountCampaigns> GetCampaignsAsync(
        string? marketplaceId = null,
        CancellationToken cancellationToken = default)
    {
        // The API only accepts a campaignId filter. Apply the SDK's marketplace filter locally.
        var result = await _httpClient.GetAsync<AlleDiscountCampaigns>(
            "/sale/alle-discount/campaigns", null, cancellationToken).ConfigureAwait(false);
        return marketplaceId is null ? result : result with
        {
            Campaigns = result.Campaigns.Where(c => c.MarketplaceId == marketplaceId).ToList()
        };
    }

    /// <summary>
    /// Gets the list of offers eligible for a specific campaign.
    /// </summary>
    /// <param name="campaignId">Campaign identifier.</param>
    /// <param name="limit">Maximum number of results (1-200).</param>
    /// <param name="offset">Offset for pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of eligible offer identifiers.</returns>
    public System.Threading.Tasks.Task<AlleDiscountEligibleOffers> GetEligibleOffersAsync(
        string campaignId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(campaignId);
        if (limit is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(limit));
        if (offset is < 0) throw new ArgumentOutOfRangeException(nameof(offset));

        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue) queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue) queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<AlleDiscountEligibleOffers>(
            $"/sale/alle-discount/{AllegroHttpClient.PathSegment(campaignId)}/eligible-offers",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the list of offers already submitted to a specific campaign.
    /// </summary>
    /// <param name="campaignId">Campaign identifier.</param>
    /// <param name="limit">Maximum number of results (1-200).</param>
    /// <param name="offset">Offset for pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of submitted offer identifiers.</returns>
    public System.Threading.Tasks.Task<AlleDiscountSubmittedOffers> GetSubmittedOffersAsync(
        string campaignId,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(campaignId);
        if (limit is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(limit));
        if (offset is < 0) throw new ArgumentOutOfRangeException(nameof(offset));

        var queryParams = new Dictionary<string, string>();
        if (limit.HasValue) queryParams["limit"] = limit.Value.ToString();
        if (offset.HasValue) queryParams["offset"] = offset.Value.ToString();

        return _httpClient.GetAsync<AlleDiscountSubmittedOffers>(
            $"/sale/alle-discount/{AllegroHttpClient.PathSegment(campaignId)}/submitted-offers",
            queryParams.Count > 0 ? queryParams : null,
            cancellationToken);
    }

    /// <summary>
    /// Submits offers to an Alle Discount campaign. Creates an asynchronous command.
    /// </summary>
    /// <param name="request">Campaign ID, one offer ID, and the proposed price.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command response with command ID for status tracking.</returns>
    public System.Threading.Tasks.Task<AlleDiscountCommandResponse> SubmitOffersAsync(
        AlleDiscountSubmitOffersRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.OfferIds is not { Count: 1 } || string.IsNullOrWhiteSpace(request.OfferIds[0]))
            throw new ArgumentException("Each Alle Discount command requires exactly one offer ID.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.CampaignId))
            throw new ArgumentException("A campaign ID is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.ProposedPrice?.Amount) || string.IsNullOrWhiteSpace(request.ProposedPrice.Currency))
            throw new ArgumentException("A proposed price with an amount and currency is required.", nameof(request));

        var input = new AlleDiscountCommandInput
        {
            Offer = new AlleDiscountReference(request.OfferIds[0]),
            Campaign = new AlleDiscountReference(request.CampaignId),
            ProposedPrice = request.ProposedPrice
        };
        return _httpClient.PostAsync<object, AlleDiscountCommandResponse>(
            "/sale/alle-discount/submit-offer-commands",
            new { request.CommandId, input },
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status of a submit offers command.
    /// </summary>
    /// <param name="commandId">Command identifier returned from SubmitOffersAsync.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command status (NEW, IN_PROGRESS, SUCCESSFUL, FAILED).</returns>
    public System.Threading.Tasks.Task<AlleDiscountCommandResponse> GetSubmitCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<AlleDiscountCommandResponse>(
            $"/sale/alle-discount/submit-offer-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Withdraws offers from an Alle Discount campaign. Creates an asynchronous command.
    /// </summary>
    /// <param name="request">Participation ID from the submitted offers or completed submission command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command response with command ID for status tracking.</returns>
    public System.Threading.Tasks.Task<AlleDiscountCommandResponse> WithdrawOffersAsync(
        AlleDiscountWithdrawOffersRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ParticipationId))
            throw new ArgumentException("An Alle Discount participation ID is required to withdraw an offer.", nameof(request));

        return _httpClient.PostAsync<object, AlleDiscountCommandResponse>(
            "/sale/alle-discount/withdraw-offer-commands",
            new { request.CommandId, input = new { request.ParticipationId } },
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status of a withdraw offers command.
    /// </summary>
    /// <param name="commandId">Command identifier returned from WithdrawOffersAsync.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command status (NEW, IN_PROGRESS, SUCCESSFUL, FAILED).</returns>
    public System.Threading.Tasks.Task<AlleDiscountCommandResponse> GetWithdrawCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<AlleDiscountCommandResponse>(
            $"/sale/alle-discount/withdraw-offer-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    #endregion

    #region Allegro Prices - Account Participation

    /// <summary>
    /// Gets the account participation status in the Allegro Prices program.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Participation status per marketplace.</returns>
    public System.Threading.Tasks.Task<AllegroPricesAccountParticipationResponse> GetAccountParticipationAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<AllegroPricesAccountParticipationResponse>(
            "/sale/allegro-prices/accounts/participations",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates the account participation in the Allegro Prices program.
    /// </summary>
    /// <param name="request">Participation status to set per marketplace.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated participation status per marketplace.</returns>
    public System.Threading.Tasks.Task<AllegroPricesAccountParticipationResponse> UpdateAccountParticipationAsync(
        AllegroPricesAccountParticipationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PatchAsync<AllegroPricesAccountParticipationRequest, AllegroPricesAccountParticipationResponse>(
            "/sale/allegro-prices/accounts/participations",
            request,
            null,
            cancellationToken);
    }

    #endregion

    #region Allegro Prices - Offers Status & Subsidy Commands

    /// <summary>
    /// Queries the Allegro Prices status of offers.
    /// </summary>
    /// <param name="request">Query filters and pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Offers matching the query with their Allegro Prices status.</returns>
    public System.Threading.Tasks.Task<OfferStatusQueryResponseDto> QueryOffersAsync(
        OfferStatusQueryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<OfferStatusQueryRequestDto, OfferStatusQueryResponseDto>(
            "/sale/allegro-prices/offers-queries",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Submits a command to exclude offers from Allegro Prices.
    /// </summary>
    /// <param name="command">Offers to exclude.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command result with identifier and status.</returns>
    public System.Threading.Tasks.Task<SubsidyManageOffersCommandResult> ExcludeOffersAsync(
        SubsidyExcludeOffersCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _httpClient.PostAsync<SubsidyExcludeOffersCommand, SubsidyManageOffersCommandResult>(
            "/sale/allegro-prices/offers/exclusion-commands",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status of an exclude-offers command.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command status with per-offer results.</returns>
    public System.Threading.Tasks.Task<SubsidyExcludeOffersCommandPreview> GetExcludeOffersCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<SubsidyExcludeOffersCommandPreview>(
            $"/sale/allegro-prices/offers/exclusion-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Submits a command to enroll offers into Allegro Prices.
    /// </summary>
    /// <param name="command">Offers to submit.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command result with identifier and status.</returns>
    public System.Threading.Tasks.Task<SubsidyManageOffersCommandResult> SubmitOffersToAllegroPricesAsync(
        SubsidySubmitOffersCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _httpClient.PostAsync<SubsidySubmitOffersCommand, SubsidyManageOffersCommandResult>(
            "/sale/allegro-prices/offers/submit-offer-commands",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the status of a submit-offers command.
    /// </summary>
    /// <param name="commandId">Command identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Command status with per-offer results.</returns>
    public System.Threading.Tasks.Task<SubsidySubmitOffersCommandPreview> GetSubmitOffersCommandStatusAsync(
        string commandId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        return _httpClient.GetAsync<SubsidySubmitOffersCommandPreview>(
            $"/sale/allegro-prices/offers/submit-offer-commands/{AllegroHttpClient.PathSegment(commandId)}",
            null,
            cancellationToken);
    }

    #endregion
}
