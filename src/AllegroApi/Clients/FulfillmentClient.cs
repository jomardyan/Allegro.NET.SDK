using AllegroApi.Http;
using AllegroApi.Models.Fulfillment;

namespace AllegroApi.Clients;

/// <summary>
/// Provides methods for managing Allegro Fulfillment services.
/// Handles Advance Ship Notices (ASN), stock management, parcels, and warehouse operations.
/// </summary>
public class FulfillmentClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="FulfillmentClient"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for making API requests.</param>
    public FulfillmentClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    #region Advance Ship Notices

    /// <summary>
    /// Gets a list of Advance Ship Notices.
    /// The list is ordered by creation date and can be filtered by status.
    /// </summary>
    /// <param name="offset">The offset of elements in the response (default: 0).</param>
    /// <param name="limit">Maximum number of elements in response (1-200, default: 50).</param>
    /// <param name="statuses">Optional list of statuses to filter by (DRAFT, IN_TRANSIT, UNPACKING, COMPLETED, CANCELLED).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of Advance Ship Notices.</returns>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<AdvanceShipNoticeList> GetAdvanceShipNoticesAsync(
        int offset = 0,
        int limit = 50,
        List<string>? statuses = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<KeyValuePair<string, string>>
        {
            new("offset", offset.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        if (statuses != null)
            query.AddRange(statuses.Select(status => new KeyValuePair<string, string>("status", status)));

        return _httpClient.SendJsonAsync<AdvanceShipNoticeList>(
            HttpMethod.Get, "/fulfillment/advance-ship-notices", cancellationToken, query);
    }

    /// <summary>
    /// Creates a new Advance Ship Notice.
    /// </summary>
    /// <param name="request">The request containing ASN details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created Advance Ship Notice response.</returns>
    /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<AdvanceShipNoticeResponse> CreateAdvanceShipNoticeAsync(
        CreateAdvanceShipNoticeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return SendNoticeAsync(HttpMethod.Post, "/fulfillment/advance-ship-notices", cancellationToken, request);
    }

    /// <summary>
    /// Gets a single Advance Ship Notice by ID.
    /// </summary>
    /// <param name="id">The UUID identifier of the Advance Ship Notice.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The Advance Ship Notice details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when id is null.</exception>
    /// <exception cref="AllegroNotFoundException">Thrown when the ASN is not found.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<AdvanceShipNoticeResponse> GetAdvanceShipNoticeAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return SendNoticeAsync(HttpMethod.Get, $"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}", cancellationToken);
    }

    /// <summary>
    /// Updates a submitted Advance Ship Notice.
    /// Update is allowed only when ASN is in IN_TRANSIT status.
    /// Set request.IfMatch to the ETag returned by GetAdvanceShipNoticeAsync.
    /// </summary>
    /// <param name="id">The UUID identifier of the Advance Ship Notice.</param>
    /// <param name="request">The request containing updated ASN details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated Advance Ship Notice.</returns>
    /// <exception cref="ArgumentNullException">Thrown when required parameters are null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<AdvanceShipNoticeResponse> UpdateSubmittedAdvanceShipNoticeAsync(
        string id,
        UpdateSubmittedAdvanceShipNoticeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(request);

        ArgumentException.ThrowIfNullOrWhiteSpace(request.IfMatch);

        return SendNoticeAsync(HttpMethod.Put, $"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}/submitted",
            cancellationToken, request, request.IfMatch);
    }

    /// <summary>Updates a draft notice using the ETag from the previous read.</summary>
    public Task<AdvanceShipNoticeResponse> UpdateAdvanceShipNoticeAsync(
        string id, CreateAdvanceShipNoticeRequest request, string ifMatch, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(ifMatch);

        return SendNoticeAsync(HttpMethod.Put, $"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}",
            cancellationToken, request, ifMatch);
    }

    private async Task<AdvanceShipNoticeResponse> SendNoticeAsync(
        HttpMethod method, string endpoint, CancellationToken cancellationToken, object? body = null, string? ifMatch = null)
    {
        string? etag = null;
        var notice = await _httpClient.SendJsonAsync<AdvanceShipNoticeResponse>(
            method, endpoint, cancellationToken, body: body, ifMatch: ifMatch, onSuccess: response =>
            {
                // Allegro can return an unquoted numeric version.
                if (response.Headers.NonValidated.TryGetValues("ETag", out var tags))
                    etag = tags.FirstOrDefault();
            }).ConfigureAwait(false);
        return notice with { ETag = etag };
    }

    /// <summary>Deletes a draft notice.</summary>
    public Task DeleteAdvanceShipNoticeAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _httpClient.DeleteAsync($"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}", null, cancellationToken);
    }

    /// <summary>
    /// Cancels an Advance Ship Notice.
    /// Can only cancel ASN in IN_TRANSIT status.
    /// </summary>
    /// <param name="id">The UUID identifier of the Advance Ship Notice to cancel.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentNullException">Thrown when id is null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails or ASN cannot be cancelled.</exception>
    public async System.Threading.Tasks.Task CancelAdvanceShipNoticeAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        await _httpClient.SendJsonAsync<object?>(HttpMethod.Put,
            $"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}/cancel", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets labels for an Advance Ship Notice in PDF format.
    /// Returns the raw binary content.
    /// </summary>
    /// <param name="id">The UUID identifier of the Advance Ship Notice.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The label file as byte array.</returns>
    /// <exception cref="ArgumentNullException">Thrown when id is null.</exception>
    /// <exception cref="AllegroNotFoundException">Thrown when the ASN is not found.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public Task<byte[]> GetAdvanceShipNoticeLabelsAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return _httpClient.GetBinaryAsync($"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}/labels",
            "application/pdf", cancellationToken);
    }

    /// <summary>Downloads the notice labels in the original ZPL encoding.</summary>
    public Task<byte[]> GetAdvanceShipNoticeZplLabelsAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _httpClient.GetBinaryAsync($"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}/labels",
            "x-application/zpl", cancellationToken);
    }

    /// <summary>Gets the result of submitting a notice.</summary>
    public Task<SubmitCommand> GetSubmitCommandAsync(string commandId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandId);
        return _httpClient.GetAsync<SubmitCommand>($"/fulfillment/submit-commands/{AllegroHttpClient.PathSegment(commandId)}", null, cancellationToken);
    }

    /// <summary>
    /// Submits an Advance Ship Notice using a submit command.
    /// After submission, updates are limited to selected properties only.
    /// </summary>
    /// <param name="commandId">The UUID identifier of the command.</param>
    /// <param name="command">The submit command with ASN ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The submit command result with status and possible errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when required parameters are null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<SubmitCommand> SubmitAdvanceShipNoticeAsync(
        string commandId,
        SubmitCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandId);
        ArgumentNullException.ThrowIfNull(command);

        return _httpClient.PutAsync<SubmitCommand, SubmitCommand>(
            $"/fulfillment/submit-commands/{AllegroHttpClient.PathSegment(commandId)}",
            command,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the current receiving state and details of an Advance Ship Notice.
    /// Shows real-time progress and information about received items.
    /// </summary>
    /// <param name="id">The UUID identifier of the Advance Ship Notice.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The receiving state with progress and item details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when id is null.</exception>
    /// <exception cref="AllegroNotFoundException">Thrown when ASN is not found or in DRAFT/IN_TRANSIT state.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<ReceivingState> GetAdvanceShipNoticeReceivingStateAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return _httpClient.GetAsync<ReceivingState>(
            $"/fulfillment/advance-ship-notices/{AllegroHttpClient.PathSegment(id)}/receiving-state",
            null,
            cancellationToken);
    }

    #endregion

    #region Stock Management

    /// <summary>
    /// Gets available stock from Allegro Warehouse.
    /// Supports filtering, sorting, and pagination.
    /// </summary>
    /// <param name="offset">The offset of elements (default: 0).</param>
    /// <param name="limit">Maximum number of elements (1-1000, default: 50).</param>
    /// <param name="phrase">Filter by product name (minimum 3 characters).</param>
    /// <param name="sort">Sort field (available, unfulfillable, name, etc.).</param>
    /// <param name="productId">Filter by product UUID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of stock products.</returns>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<StockProductList> GetFulfillmentStockAsync(
        int offset = 0,
        int limit = 50,
        string? phrase = null,
        string? sort = null,
        string? productId = null,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string>
        {
            ["offset"] = offset.ToString(),
            ["limit"] = limit.ToString()
        };

        if (!string.IsNullOrWhiteSpace(phrase))
        {
            queryParams["phrase"] = phrase;
        }

        if (!string.IsNullOrWhiteSpace(sort))
        {
            queryParams["sort"] = sort;
        }

        if (!string.IsNullOrWhiteSpace(productId))
        {
            queryParams["productId"] = productId;
        }

        return _httpClient.GetAsync<StockProductList>(
            "/fulfillment/stock",
            queryParams,
            cancellationToken);
    }

    #endregion

    #region Fulfillment Orders and Parcels

    /// <summary>
    /// Gets list of shipped parcels for a given order.
    /// Includes detailed information such as expiration dates and serial numbers.
    /// </summary>
    /// <param name="orderId">The UUID of the Allegro order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The fulfillment order with parcels.</returns>
    /// <exception cref="ArgumentNullException">Thrown when orderId is null.</exception>
    /// <exception cref="AllegroNotFoundException">Thrown when the order is not found.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<FulfillmentOrder> GetOrderParcelsAsync(
        string orderId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderId);

        return _httpClient.GetAsync<FulfillmentOrder>(
            $"/fulfillment/orders/{AllegroHttpClient.PathSegment(orderId)}/parcels",
            null,
            cancellationToken);
    }

    #endregion

    #region Available Products

    /// <summary>
    /// Gets list of products that can be added to Advance Ship Notice.
    /// Contains products for which the seller has created offers.
    /// </summary>
    /// <param name="offset">The offset of elements (default: 0).</param>
    /// <param name="limit">Maximum number of elements (1-100, default: 50).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of available products.</returns>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<AvailableProductsList> GetAvailableProductsAsync(
        int offset = 0,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string>
        {
            ["offset"] = offset.ToString(),
            ["limit"] = limit.ToString()
        };

        return _httpClient.GetAsync<AvailableProductsList>(
            "/fulfillment/available-products",
            queryParams,
            cancellationToken);
    }

    #endregion

    #region Tax Identification

    /// <summary>
    /// Adds a tax identification number.
    /// For international sellers only.
    /// </summary>
    /// <param name="request">The tax ID request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails or tax ID is invalid.</exception>
    public async System.Threading.Tasks.Task AddTaxIdAsync(
        TaxIdRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _httpClient.PostAsync<TaxIdRequest, object>(
            "/fulfillment/tax-id",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Updates a tax identification number.
    /// For international sellers only.
    /// </summary>
    /// <param name="request">The tax ID request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails or tax ID is invalid.</exception>
    public async System.Threading.Tasks.Task UpdateTaxIdAsync(
        TaxIdRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _httpClient.PutAsync<TaxIdRequest, object>(
            "/fulfillment/tax-id",
            request,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets tax identification number with verification status.
    /// After adding/updating, status will be NOT_VERIFIED until acceptance.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tax ID with verification status.</returns>
    /// <exception cref="AllegroNotFoundException">Thrown when tax ID is not found.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<TaxIdResponse> GetTaxIdAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<TaxIdResponse>(
            "/fulfillment/tax-id",
            null,
            cancellationToken);
    }

    #endregion

    #region Removal Preferences

    /// <summary>
    /// Gets the current active removal preference.
    /// Removal preference determines how products are removed from the warehouse.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current fulfillment removal preference.</returns>
    /// <exception cref="AllegroNotFoundException">Thrown when removal preferences were never set.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<FulfillmentRemovalPreference> GetRemovalPreferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<FulfillmentRemovalPreference>(
            "/fulfillment/removal/preferences",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new active fulfillment removal preference.
    /// Becomes active immediately for all new system removal orders.
    /// </summary>
    /// <param name="request">The removal preference request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created fulfillment removal preference.</returns>
    /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
    /// <exception cref="AllegroApiException">Thrown when the API request fails.</exception>
    public System.Threading.Tasks.Task<FulfillmentRemovalPreference> CreateRemovalPreferencesAsync(
        FulfillmentRemovalPreference request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _httpClient.PutAsync<FulfillmentRemovalPreference, FulfillmentRemovalPreference>(
            "/fulfillment/removal/preferences",
            request,
            null,
            cancellationToken);
    }

    #endregion

    #region Refund Dispositions

    /// <summary>
    /// Gets the refund dispositions report for Fulfillment by Allegro returns.
    /// </summary>
    /// <param name="createdAtGte">Return entries created at or after this date (ISO 8601).</param>
    /// <param name="createdAtLte">Return entries created at or before this date (ISO 8601).</param>
    /// <param name="limit">Maximum number of entries to return.</param>
    /// <param name="offset">Offset for pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Refund dispositions report.</returns>
    public System.Threading.Tasks.Task<FulfillmentRefundDispositionsResponse> GetRefundDispositionsAsync(
        string? createdAtGte = null,
        string? createdAtLte = null,
        int? limit = null,
        int? offset = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrEmpty(createdAtGte))
            query.Add($"createdAt.gte={Uri.EscapeDataString(createdAtGte)}");
        if (!string.IsNullOrEmpty(createdAtLte))
            query.Add($"createdAt.lte={Uri.EscapeDataString(createdAtLte)}");
        if (limit.HasValue)
            query.Add($"limit={limit.Value}");
        if (offset.HasValue)
            query.Add($"offset={offset.Value}");

        var endpoint = query.Count > 0
            ? $"/fulfillment/returns/refund-dispositions?{string.Join("&", query)}"
            : "/fulfillment/returns/refund-dispositions";

        return _httpClient.GetAsync<FulfillmentRefundDispositionsResponse>(endpoint, null, cancellationToken);
    }

    #endregion

    /// <summary>Gets the seller's assigned warehouse and its offer location.</summary>
    public Task<FulfillmentWarehouse> GetWarehouseAsync(CancellationToken cancellationToken = default) =>
        _httpClient.GetAsync<FulfillmentWarehouse>("/fulfillment/warehouse", null, cancellationToken);
}
