using System.Text.Json.Serialization;

namespace AllegroApi.Models.Payments;

/// <summary>
/// Request to create a payment refund.
/// </summary>
public record CreatePaymentRefundRequest
{
    [JsonPropertyName("payment")]
    public RefundReference? Payment { get; init; }

    [JsonIgnore]
    public string? PaymentId
    {
        get => Payment?.Id;
        init => Payment = value == null ? null : new RefundReference(value);
    }

    [JsonPropertyName("order")]
    public RefundReference? Order { get; init; }

    [JsonIgnore]
    public string? OrderId
    {
        get => Order?.Id;
        init => Order = value == null ? null : new RefundReference(value);
    }

    public List<PaymentRefundLineItem>? LineItems { get; init; }
    public List<PaymentRefundDeposit>? Deposits { get; init; }
    public List<PaymentRefundSurcharge>? Surcharges { get; init; }
    public PaymentRefundValue? Delivery { get; init; }
    public PaymentRefundValue? Overpaid { get; init; }
    public PaymentRefundValue? AdditionalServices { get; init; }
    public string? SellerComment { get; init; }

    /// <summary>Reuse this UUID when retrying the same refund. Use a new UUID for a different refund.</summary>
    public string CommandId { get; init; } = Guid.NewGuid().ToString();

    /// <summary>Legacy field. Specify the items or charges to refund instead.</summary>
    [JsonIgnore]
    public RefundAmount? Amount { get; init; }

    /// <summary>
    /// Refund reason.
    /// </summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; init; }
}

/// <summary>
/// Refund amount information.
/// </summary>
public record RefundAmount
{
    /// <summary>
    /// Amount value.
    /// </summary>
    [JsonPropertyName("amount")]
    public string? Amount { get; init; }

    /// <summary>
    /// Currency code (e.g., PLN).
    /// </summary>
    [JsonPropertyName("currency")]
    public string? Currency { get; init; }
}

/// <summary>
/// Payment refund response.
/// </summary>
public record PaymentRefundResponse
{
    /// <summary>
    /// Refund identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("payment")]
    public RefundReference? Payment { get; init; }

    [JsonPropertyName("paymentId")]
    public string? PaymentId
    {
        get => Payment?.Id ?? _paymentId;
        init => _paymentId = value;
    }
    private readonly string? _paymentId;

    [JsonPropertyName("order")]
    public RefundReference? Order { get; init; }

    [JsonIgnore]
    public string? OrderId
    {
        get => Order?.Id;
        init => Order = value == null ? null : new RefundReference(value);
    }

    public List<PaymentRefundLineItem>? LineItems { get; init; }
    public List<PaymentRefundDeposit>? Deposits { get; init; }
    public List<PaymentRefundSurcharge>? Surcharges { get; init; }
    public PaymentRefundValue? Delivery { get; init; }
    public PaymentRefundValue? Overpaid { get; init; }
    public PaymentRefundValue? AdditionalServices { get; init; }
    public string? SellerComment { get; init; }

    /// <summary>
    /// Refund amount.
    /// </summary>
    [JsonPropertyName("totalValue")]
    public RefundAmount? TotalValue { get; init; }

    [JsonPropertyName("amount")]
    public RefundAmount? Amount
    {
        get => TotalValue ?? _amount;
        init => _amount = value;
    }
    private readonly RefundAmount? _amount;

    /// <summary>
    /// Refund reason.
    /// </summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    /// <summary>
    /// Refund status.
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>
    /// When the refund was created.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime? CreatedAt { get; init; }
}

public record RefundReference(string Id);

/// <summary>Use quantity with QUANTITY, or value with AMOUNT.</summary>
public record PaymentRefundLineItem(string Id, string Type, decimal? Quantity = null, RefundAmount? Value = null);

public record PaymentRefundDeposit(string LineItemId, RefundAmount TotalValue);

public record PaymentRefundSurcharge(string Id, RefundAmount Value);

public record PaymentRefundValue(RefundAmount Value);

public record PaymentRefundsResponse(List<PaymentRefundResponse> Refunds, int Count, int TotalCount);
