using System.Text.Json.Serialization;

namespace AllegroApi.Models.AfterSales;

/// <summary>
/// List of return policies.
/// </summary>
public record ReturnPoliciesList
{
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    /// <summary>
    /// Collection of return policies.
    /// </summary>
    [JsonPropertyName("returnPolicies")]
    public List<ReturnPolicyResponse>? ReturnPolicies { get; init; }
}

/// <summary>
/// Return policy details.
/// </summary>
public record ReturnPolicyResponse
{
    [JsonPropertyName("seller")]
    public AfterSalesSeller? Seller { get; init; }

    /// <summary>Applies to One Fulfillment. Can only be specified at creation.</summary>
    public bool? IsFulfillment { get; init; }
    public ReturnAvailability? Availability { get; init; }
    public string? WithdrawalPeriod { get; init; }
    public ReturnCost? ReturnCost { get; init; }
    public ReturnAddress? Address { get; init; }
    public ReturnContact? Contact { get; init; }
    public ReturnOptions? Options { get; init; }

    /// <summary>
    /// Return policy identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Return policy name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Period in days during which buyer can return the product.
    /// </summary>
    [JsonIgnore]
    public int? ReturnPeriod
    {
        get => PolicyDuration.Read(WithdrawalPeriod, 'D');
        init => WithdrawalPeriod = value.HasValue ? FormattableString.Invariant($"P{value}D") : null;
    }

    /// <summary>
    /// Information about who covers return shipping costs.
    /// </summary>
    [JsonIgnore]
    public string? ShippingCosts
    {
        get => ReturnCost?.CoveredBy;
        init => ReturnCost = value == null ? null : new ReturnCost(value);
    }

    /// <summary>
    /// Legacy description. Allegro accepts restriction details in Availability.RestrictionCause.
    /// </summary>
    [JsonIgnore]
    public string? Description { get; init; }
}

/// <summary>
/// Request for creating or updating a return policy.
/// </summary>
public record ReturnPolicyRequest
{
    /// <summary>Applies to One Fulfillment. Can only be specified at creation.</summary>
    public bool? IsFulfillment { get; init; }
    /// <summary>Required range for creation and updates: FULL, RESTRICTED or DISABLED.</summary>
    public ReturnAvailability? Availability { get; init; }
    public string? WithdrawalPeriod { get; init; }
    public ReturnCost? ReturnCost { get; init; }
    public ReturnAddress? Address { get; init; }
    public ReturnContact? Contact { get; init; }
    public ReturnOptions? Options { get; init; }

    /// <summary>
    /// Return policy name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Period in days during which buyer can return the product.
    /// </summary>
    [JsonIgnore]
    public int? ReturnPeriod
    {
        get => PolicyDuration.Read(WithdrawalPeriod, 'D');
        init => WithdrawalPeriod = value.HasValue ? FormattableString.Invariant($"P{value}D") : null;
    }

    /// <summary>
    /// Information about who covers return shipping costs.
    /// </summary>
    [JsonIgnore]
    public string? ShippingCosts
    {
        get => ReturnCost?.CoveredBy;
        init => ReturnCost = value == null ? null : new ReturnCost(value);
    }

    /// <summary>
    /// Legacy description. Allegro accepts restriction details in Availability.RestrictionCause.
    /// </summary>
    [JsonIgnore]
    public string? Description { get; init; }
}

/// <summary>
/// List of warranties.
/// </summary>
public record WarrantiesList
{
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    /// <summary>
    /// Collection of warranties.
    /// </summary>
    [JsonPropertyName("warranties")]
    public List<WarrantyResponse>? Warranties { get; init; }
}

/// <summary>
/// Warranty details.
/// </summary>
public record WarrantyResponse
{
    /// <summary>MANUFACTURER or SELLER.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("individual")]
    public WarrantyPeriod? Individual { get; init; }

    [JsonPropertyName("corporate")]
    public WarrantyPeriod? Corporate { get; init; }

    [JsonPropertyName("seller")]
    public AfterSalesSeller? Seller { get; init; }

    /// <summary>
    /// Warranty identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Warranty name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Legacy individual warranty period in months.
    /// </summary>
    [JsonIgnore]
    public int? Period
    {
        get => PolicyDuration.Months(Individual?.Period);
        init => Individual = value.HasValue ? new WarrantyPeriod(FormattableString.Invariant($"P{value}M")) : null;
    }

    /// <summary>
    /// Warranty description.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>
    /// Attachment reference for warranty documentation.
    /// </summary>
    [JsonPropertyName("attachment")]
    public WarrantyAttachment? Attachment { get; init; }
}

/// <summary>
/// Request for creating or updating a warranty.
/// </summary>
public record WarrantyRequest
{
    /// <summary>MANUFACTURER or SELLER.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("individual")]
    public WarrantyPeriod? Individual { get; init; }

    [JsonPropertyName("corporate")]
    public WarrantyPeriod? Corporate { get; init; }

    /// <summary>
    /// Warranty name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Legacy individual warranty period in months.
    /// </summary>
    [JsonIgnore]
    public int? Period
    {
        get => PolicyDuration.Months(Individual?.Period);
        init => Individual = value.HasValue ? new WarrantyPeriod(FormattableString.Invariant($"P{value}M")) : null;
    }

    /// <summary>
    /// Warranty description.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>
    /// Attachment reference for warranty documentation.
    /// </summary>
    [JsonPropertyName("attachment")]
    public WarrantyAttachment? Attachment { get; init; }
}

/// <summary>
/// Warranty attachment reference.
/// </summary>
public record WarrantyAttachment
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>The download URL returned for a warranty attachment.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    /// <summary>
    /// Attachment identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }
}

/// <summary>
/// List of implied warranties.
/// </summary>
public record ImpliedWarrantiesList
{
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    /// <summary>
    /// Collection of implied warranties.
    /// </summary>
    [JsonPropertyName("impliedWarranties")]
    public List<ImpliedWarrantyResponse>? ImpliedWarranties { get; init; }
}

/// <summary>
/// Implied warranty details.
/// </summary>
public record ImpliedWarrantyResponse
{
    [JsonPropertyName("individual")]
    public ImpliedWarrantyPeriod? Individual { get; init; }

    [JsonPropertyName("corporate")]
    public ImpliedWarrantyPeriod? Corporate { get; init; }

    [JsonPropertyName("address")]
    public ReturnAddress? Address { get; init; }

    [JsonPropertyName("seller")]
    public AfterSalesSeller? Seller { get; init; }

    /// <summary>
    /// Implied warranty identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Implied warranty name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Legacy individual implied warranty period in months. Allegro requires whole years.
    /// </summary>
    [JsonIgnore]
    public int? Period
    {
        get => PolicyDuration.Months(Individual?.Period);
        init => Individual = value.HasValue ? ImpliedWarrantyPeriod.FromMonths(value.Value) : null;
    }

    /// <summary>
    /// Implied warranty description.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }
}

/// <summary>
/// Request for creating or updating an implied warranty.
/// </summary>
public record ImpliedWarrantyRequest
{
    [JsonPropertyName("individual")]
    public ImpliedWarrantyPeriod? Individual { get; init; }

    [JsonPropertyName("corporate")]
    public ImpliedWarrantyPeriod? Corporate { get; init; }

    [JsonPropertyName("address")]
    public ReturnAddress? Address { get; init; }

    /// <summary>
    /// Implied warranty name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Legacy individual implied warranty period in months. Allegro requires whole years.
    /// </summary>
    [JsonIgnore]
    public int? Period
    {
        get => PolicyDuration.Months(Individual?.Period);
        init => Individual = value.HasValue ? ImpliedWarrantyPeriod.FromMonths(value.Value) : null;
    }

    /// <summary>
    /// Implied warranty description.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }
}

/// <summary>
/// After-sales service attachment response.
/// </summary>
public record AfterSalesAttachmentResponse
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    /// <summary>
    /// Attachment identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Upload URL for the attachment (returned in Location header).
    /// </summary>
    [JsonPropertyName("uploadUrl")]
    public string? UploadUrl { get; init; }
}

/// <summary>
/// Uploaded after-sales service conditions attachment.
/// </summary>
public record AfterSalesServicesAttachment
{
    /// <summary>
    /// Attachment identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// Attachment file name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Attachment URL.
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }
}

public record ReturnAvailability(string Range, ReturnRestriction? RestrictionCause = null);

public record ReturnRestriction(string Name, string? Description);

public record ReturnCost(string CoveredBy);

public record ReturnAddress(string Name, string Street, string PostCode, string City, string CountryCode);

public record ReturnContact(string? PhoneNumber, string? Email);

public record ReturnOptions(
    bool? CashOnDeliveryNotAllowed = null,
    bool? FreeAccessoriesReturnRequired = null,
    bool? RefundLoweredByReceivedDiscount = null,
    bool? BusinessReturnAllowed = null,
    bool? CollectBySellerOnly = null);

public record AfterSalesSeller(string Id);

/// <summary>ISO 8601 duration (for example P12M) or a lifetime warranty.</summary>
public record WarrantyPeriod(string? Period = null, bool? Lifetime = null);

/// <summary>ISO 8601 duration in whole years (for example P2Y).</summary>
public record ImpliedWarrantyPeriod(string Period)
{
    internal static ImpliedWarrantyPeriod FromMonths(int months)
    {
        if (months < 0 || months % 12 != 0)
            throw new ArgumentOutOfRangeException(nameof(months), "Implied warranty must cover whole years.");
        return new(FormattableString.Invariant($"P{months / 12}Y"));
    }
}

internal static class PolicyDuration
{
    internal static int? Read(string? duration, char unit) =>
        duration is { Length: >= 3 } && duration[0] == 'P' && duration[^1] == unit &&
        int.TryParse(duration.AsSpan(1, duration.Length - 2), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;

    internal static int? Months(string? duration) =>
        Read(duration, 'M') ?? (Read(duration, 'Y') is int years && years <= int.MaxValue / 12 ? years * 12 : null);
}
