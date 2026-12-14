using AllegroApi.Http;
using AllegroApi.Models.Billing;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing billing operations and invoices.
/// </summary>
public class BillingClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the BillingClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public BillingClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <summary>
    /// Gets a list of billing entries sorted by date (newest first).
    /// </summary>
    /// <param name="marketplaceId">Marketplace identifier (e.g., "allegro-pl").</param>
    /// <param name="occurredAtGte">Filter entries from this date.</param>
    /// <param name="occurredAtLte">Filter entries to this date.</param>
    /// <param name="typeIds">List of billing type IDs to filter by.</param>
    /// <param name="offerId">Filter by offer ID.</param>
    /// <param name="orderId">Filter by order ID.</param>
    /// <param name="limit">Maximum number of entries to return (1-100, default: 100).</param>
    /// <param name="offset">Number of entries to skip (default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of billing entries.</returns>
    public System.Threading.Tasks.Task<BillingEntries> GetBillingEntriesAsync(
        string? marketplaceId = null,
        DateTime? occurredAtGte = null,
        DateTime? occurredAtLte = null,
        List<string>? typeIds = null,
        string? offerId = null,
        string? orderId = null,
        int limit = 100,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new List<KeyValuePair<string, string>>
        {
            new("limit", limit.ToString()),
            new("offset", offset.ToString())
        };

        if (!string.IsNullOrEmpty(marketplaceId))
            queryParams.Add(new("marketplaceId", marketplaceId));
        if (occurredAtGte.HasValue)
            queryParams.Add(new("occurredAt.gte", occurredAtGte.Value.ToString("O")));
        if (occurredAtLte.HasValue)
            queryParams.Add(new("occurredAt.lte", occurredAtLte.Value.ToString("O")));
        if (typeIds != null)
        {
            foreach (var value in typeIds)
                queryParams.Add(new("type.id", value));
        }
        if (!string.IsNullOrEmpty(offerId))
            queryParams.Add(new("offer.id", offerId));
        if (!string.IsNullOrEmpty(orderId))
            queryParams.Add(new("order.id", orderId));

        return _httpClient.SendJsonAsync<BillingEntries>(
            HttpMethod.Get, "/billing/billing-entries", cancellationToken, queryParams);
    }

    /// <summary>
    /// Gets a list of available billing types.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of billing types.</returns>
    public async Task<BillingTypesResponse> GetBillingTypesAsync(
        CancellationToken cancellationToken = default)
    {
        // Allegro returns an array here, unlike the billing-entries envelope.
        var types = await _httpClient.GetAsync<List<BillingTypeInfo>>(
            "/billing/billing-types", null, cancellationToken).ConfigureAwait(false);
        return new BillingTypesResponse { BillingTypes = types };
    }

    /// <summary>
    /// Gets a list of invoices.
    /// </summary>
    /// <param name="limit">Maximum number of invoices to return (default: 20).</param>
    /// <param name="offset">Number of invoices to skip (default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of invoices.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<InvoicesList> GetInvoicesAsync(
        int limit = 20,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return _httpClient.GetAsync<InvoicesList>(
            $"/billing/invoices?limit={limit}&offset={offset}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets a specific invoice by ID.
    /// </summary>
    /// <param name="invoiceId">The invoice identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Invoice details.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<Invoice> GetInvoiceAsync(
        string invoiceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(invoiceId);
        return _httpClient.GetAsync<Invoice>(
            $"/billing/invoices/{AllegroHttpClient.PathSegment(invoiceId)}",
            null,
            cancellationToken);
    }
}
