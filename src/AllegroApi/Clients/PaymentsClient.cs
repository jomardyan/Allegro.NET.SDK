using AllegroApi.Http;
using AllegroApi.Models.Payments;

namespace AllegroApi.Clients;

/// <summary>
/// Client for managing payment operations.
/// </summary>
public class PaymentsClient
{
    private readonly AllegroHttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of the PaymentsClient class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API communication.</param>
    public PaymentsClient(AllegroHttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <summary>
    /// Gets a list of payment operations for an order.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of payment operations.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<PaymentOperationsList> GetPaymentOperationsAsync(
        string orderId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderId);
        return _httpClient.GetAsync<PaymentOperationsList>(
            $"/order/checkout-forms/{AllegroHttpClient.PathSegment(orderId)}/payments",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Gets detailed payment information.
    /// </summary>
    /// <param name="paymentId">The payment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Payment details.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<PaymentDetailsResponse> GetPaymentAsync(
        string paymentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paymentId);
        return _httpClient.GetAsync<PaymentDetailsResponse>(
            $"/payments/{AllegroHttpClient.PathSegment(paymentId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a payment refund.
    /// </summary>
    /// <param name="request">Payment and order references, refund reason and charges to refund.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created refund details.</returns>
    public System.Threading.Tasks.Task<PaymentRefundResponse> CreatePaymentRefundAsync(
        CreatePaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Amount != null)
            throw new ArgumentException("Specify the items or individual charges to refund. Allegro does not accept a standalone amount.", nameof(request));
        ArgumentException.ThrowIfNullOrWhiteSpace(request.PaymentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OrderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.CommandId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Reason);
        return _httpClient.PostAsync<CreatePaymentRefundRequest, PaymentRefundResponse>(
            "/payments/refunds",
            request,
            null,
            cancellationToken);
    }

    /// <summary>Lists refunds and their current status, optionally filtered by order or payment.</summary>
    public Task<PaymentRefundsResponse> GetPaymentRefundsAsync(
        string? id = null,
        string? paymentId = null,
        string? orderId = null,
        DateTimeOffset? occurredAtGte = null,
        DateTimeOffset? occurredAtLte = null,
        IEnumerable<string>? statuses = null,
        int limit = 50,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var query = new List<KeyValuePair<string, string>>
        {
            new("limit", limit.ToString()),
            new("offset", offset.ToString())
        };
        if (!string.IsNullOrEmpty(id))
            query.Add(new("id", id));
        if (!string.IsNullOrEmpty(paymentId))
            query.Add(new("payment.id", paymentId));
        if (!string.IsNullOrEmpty(orderId))
            query.Add(new("order.id", orderId));
        if (occurredAtGte.HasValue)
            query.Add(new("occurredAt.gte", occurredAtGte.Value.UtcDateTime.ToString("O")));
        if (occurredAtLte.HasValue)
            query.Add(new("occurredAt.lte", occurredAtLte.Value.UtcDateTime.ToString("O")));
        if (statuses != null)
        {
            foreach (var status in statuses)
                query.Add(new("status", status));
        }
        return _httpClient.SendJsonAsync<PaymentRefundsResponse>(
            HttpMethod.Get, "/payments/refunds", cancellationToken, query);
    }

    /// <summary>
    /// Gets payment operations history for the seller.
    /// </summary>
    /// <param name="walletType">Wallet type (AVAILABLE, WAITING).</param>
    /// <param name="walletPaymentOperator">Payment operator (PAYU, P24, AF, AF_P24, AF_PAYU).</param>
    /// <param name="paymentId">Filter by payment ID.</param>
    /// <param name="participantLogin">Filter by participant login.</param>
    /// <param name="occurredAtGte">Minimum date of operation occurrence.</param>
    /// <param name="occurredAtLte">Maximum date of operation occurrence.</param>
    /// <param name="groups">Operation groups (INCOME, OUTCOME, REFUND, BLOCKADES).</param>
    /// <param name="marketplaceId">Marketplace identifier (allegro-pl, allegro-cz).</param>
    /// <param name="currency">Currency of operations (e.g., PLN).</param>
    /// <param name="limit">Number of operations to return (1-50, default: 50).</param>
    /// <param name="offset">Index of first operation (default: 0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Payment operations history.</returns>
    public System.Threading.Tasks.Task<PaymentOperationsHistory> GetPaymentOperationsHistoryAsync(
        string? walletType = null,
        string? walletPaymentOperator = null,
        string? paymentId = null,
        string? participantLogin = null,
        DateTime? occurredAtGte = null,
        DateTime? occurredAtLte = null,
        List<string>? groups = null,
        string? marketplaceId = null,
        string? currency = null,
        int limit = 50,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new List<KeyValuePair<string, string>>
        {
            new("limit", limit.ToString()),
            new("offset", offset.ToString())
        };

        if (!string.IsNullOrEmpty(walletType))
            queryParams.Add(new("wallet.type", walletType));
        if (!string.IsNullOrEmpty(walletPaymentOperator))
            queryParams.Add(new("wallet.paymentOperator", walletPaymentOperator));
        if (!string.IsNullOrEmpty(paymentId))
            queryParams.Add(new("payment.id", paymentId));
        if (!string.IsNullOrEmpty(participantLogin))
            queryParams.Add(new("participant.login", participantLogin));
        if (occurredAtGte.HasValue)
            queryParams.Add(new("occurredAt.gte", occurredAtGte.Value.ToString("O")));
        if (occurredAtLte.HasValue)
            queryParams.Add(new("occurredAt.lte", occurredAtLte.Value.ToString("O")));
        if (groups != null)
        {
            foreach (var value in groups)
                queryParams.Add(new("group", value));
        }
        if (!string.IsNullOrEmpty(marketplaceId))
            queryParams.Add(new("marketplaceId", marketplaceId));
        if (!string.IsNullOrEmpty(currency))
            queryParams.Add(new("currency", currency));

        return _httpClient.SendJsonAsync<PaymentOperationsHistory>(
            HttpMethod.Get, "/payments/payment-operations", cancellationToken, queryParams);
    }

    /// <summary>
    /// Gets a specific payment operation by ID.
    /// </summary>
    /// <param name="operationId">Operation identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Payment operation details.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<PaymentOperationHistory> GetPaymentOperationAsync(
        string operationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operationId);
        return _httpClient.GetAsync<PaymentOperationHistory>(
            $"/payments/payment-operations/{AllegroHttpClient.PathSegment(operationId)}",
            null,
            cancellationToken);
    }

    /// <summary>
    /// Creates a refund for a payment operation.
    /// </summary>
    /// <param name="operationId">Operation identifier.</param>
    /// <param name="request">Refund request details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created refund.</returns>
    /// <remarks>Legacy route. This operation is absent from the current public Allegro API specification.</remarks>
    public System.Threading.Tasks.Task<PaymentRefundResponse> RefundPaymentOperationAsync(
        string operationId,
        CreatePaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operationId);
        ArgumentNullException.ThrowIfNull(request);
        return _httpClient.PostAsync<object, PaymentRefundResponse>(
            $"/payments/payment-operations/{AllegroHttpClient.PathSegment(operationId)}/refund",
            new { request.PaymentId, request.Amount, request.Reason },
            null,
            cancellationToken);
    }
}
