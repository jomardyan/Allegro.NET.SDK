using System.Text.Json;
using System.Text.Json.Serialization;

namespace AllegroApi.Models.Orders;

/// <summary>
/// Order information
/// </summary>
public class Order
{
    [JsonPropertyName("codBookedPayments")]
    public List<CodBookedPayment>? CodBookedPayments { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("messageToSeller")]
    public string? MessageToSeller { get; set; }

    [JsonPropertyName("buyer")]
    public Buyer? Buyer { get; set; }

    [JsonPropertyName("payment")]
    public Payment? Payment { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("fulfillment")]
    public Fulfillment? Fulfillment { get; set; }

    [JsonPropertyName("delivery")]
    public OrderDelivery? Delivery { get; set; }

    [JsonPropertyName("invoice")]
    public Invoice? Invoice { get; set; }

    [JsonPropertyName("lineItems")]
    public List<LineItem> LineItems { get; set; } = new();

    [JsonPropertyName("surcharges")]
    public List<Surcharge> Surcharges { get; set; } = new();

    [JsonPropertyName("discounts")]
    public List<Discount> Discounts { get; set; } = new();

    [JsonIgnore]
    public string? Note
    {
        get => NoteDetails?.Text;
        set => NoteDetails = value == null ? null : new OrderNote(value);
    }

    [JsonPropertyName("note")]
    [JsonConverter(typeof(OrderNoteConverter))]
    public OrderNote? NoteDetails { get; set; }

    [JsonPropertyName("marketplace")]
    public OrderMarketplace? Marketplace { get; set; }

    [JsonPropertyName("summary")]
    public OrderSummary? Summary { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Checkout form revision.
    /// </summary>
    [JsonPropertyName("revision")]
    public string? Revision { get; set; }
}

public class Buyer
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("login")]
    public string? Login { get; set; }

    [JsonPropertyName("firstName")]
    public string? FirstName { get; set; }

    [JsonPropertyName("lastName")]
    public string? LastName { get; set; }

    [JsonPropertyName("companyName")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("guest")]
    public bool Guest { get; set; }

    [JsonPropertyName("personalIdentity")]
    public string? PersonalIdentity { get; set; }

    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("preferences")]
    public BuyerPreferences? Preferences { get; set; }

    [JsonPropertyName("address")]
    public Address? Address { get; set; }
}

public class BuyerPreferences
{
    [JsonPropertyName("language")]
    public string? Language { get; set; }
}

public class Address
{
    public InvoiceCompany? Company { get; set; }
    public InvoicePerson? NaturalPerson { get; set; }
    public DateTimeOffset? ModifiedAt { get; set; }

    [JsonPropertyName("firstName")]
    public string? FirstName { get; set; }

    [JsonPropertyName("lastName")]
    public string? LastName { get; set; }

    [JsonPropertyName("street")]
    public string? Street { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("zipCode")]
    public string? ZipCode { get; set; }

    [JsonPropertyName("postCode")]
    public string? PostCode
    {
        get => _postCode ?? ZipCode;
        set => _postCode = value;
    }
    private string? _postCode;

    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; set; }

    [JsonPropertyName("companyName")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; set; }
}

public class Payment
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("provider")]
    public string? Provider { get; set; }

    [JsonPropertyName("finishedAt")]
    public DateTime? FinishedAt { get; set; }

    [JsonPropertyName("paidAmount")]
    public Common.Money? PaidAmount { get; set; }

    [JsonIgnore]
    public Reconciliation? Reconciliation { get; set; }

    /// <summary>Payment reconciliation is a price. Line-item reconciliation has a separate value and type.</summary>
    [JsonPropertyName("reconciliation")]
    public Common.Money? ReconciliationAmount
    {
        get => Reconciliation?.Amount;
        set => Reconciliation = value == null ? null : new Reconciliation { Amount = value };
    }

    /// <summary>
    /// Payment additional features (e.g., "ALLEGRO_PAY").
    /// </summary>
    [JsonPropertyName("features")]
    public List<string>? Features { get; set; }
}

public class Reconciliation
{
    [JsonPropertyName("value")]
    public Common.Money? Amount { get; set; }

    [JsonPropertyName("quantity")]
    public int? Quantity { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

public class Fulfillment
{
    public FulfillmentProvider? Provider { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("shipmentSummary")]
    public ShipmentSummary? ShipmentSummary { get; set; }
}

public class ShipmentSummary
{
    /// <summary>NONE, SOME or ALL. Indicates the presence of tracking numbers.</summary>
    [JsonPropertyName("lineItemsSent")]
    [JsonConverter(typeof(ShipmentStatusConverter))]
    public string? LineItemsSentStatus { get; set; }

    /// <summary>For legacy numeric payloads only. Read LineItemsSentStatus for current responses.</summary>
    [JsonIgnore]
    public int LineItemsSent
    {
        get => int.TryParse(LineItemsSentStatus, out var count) ? count : 0;
        set => LineItemsSentStatus = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}

public class OrderDelivery
{
    public DeliveryCancellation? Cancellation { get; set; }

    [JsonPropertyName("address")]
    public Address? Address { get; set; }

    [JsonPropertyName("method")]
    public DeliveryMethod? Method { get; set; }

    [JsonPropertyName("pickupPoint")]
    public PickupPoint? PickupPoint { get; set; }

    [JsonPropertyName("cost")]
    public Common.Money? Cost { get; set; }

    [JsonPropertyName("time")]
    public DeliveryTime? Time { get; set; }

    [JsonPropertyName("smart")]
    public bool Smart { get; set; }

    [JsonPropertyName("calculatedNumberOfPackages")]
    public int? CalculatedNumberOfPackages { get; set; }
}

public class DeliveryMethod
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class PickupPoint
{
    public string? Description { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("address")]
    public Address? Address { get; set; }
}

public class DeliveryTime
{
    [JsonPropertyName("from")]
    public DateTime? From { get; set; }

    [JsonPropertyName("to")]
    public DateTime? To { get; set; }

    [JsonPropertyName("guaranteed")]
    public DeliveryGuaranteed? Guaranteed { get; set; }

    [JsonPropertyName("dispatch")]
    public DeliveryDispatch? Dispatch { get; set; }
}

public class DeliveryGuaranteed
{
    public DateTime? From { get; set; }

    [JsonPropertyName("to")]
    public DateTime? To { get; set; }
}

public class DeliveryDispatch
{
    [JsonPropertyName("from")]
    public DateTime? From { get; set; }

    [JsonPropertyName("to")]
    public DateTime? To { get; set; }
}

public class Invoice
{
    public List<string>? Features { get; set; }

    [JsonPropertyName("required")]
    public bool Required { get; set; }

    [JsonPropertyName("address")]
    public Address? Address { get; set; }

    [JsonPropertyName("dueDate")]
    public DateTime? DueDate { get; set; }

    [JsonPropertyName("naturalPerson")]
    public bool NaturalPerson { get; set; }

    [JsonPropertyName("companyName")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("taxId")]
    public string? TaxId { get; set; }
}

public class LineItem
{
    public LineItemDeposit? Deposit { get; set; }
    public List<LineItemVoucher>? Vouchers { get; set; }

    public LineItemSerialNumbers? SerialNumbers { get; set; }
    public LineItemTax? Tax { get; set; }
    public List<Discount>? Discounts { get; set; }

    [JsonPropertyName("allegroAds")]
    public LineItemAllegroAds? AllegroAds { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("offer")]
    public LineItemOffer? Offer { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("originalPrice")]
    public Common.Money? OriginalPrice { get; set; }

    [JsonPropertyName("price")]
    public Common.Money? Price { get; set; }

    [JsonPropertyName("reconciliation")]
    public Reconciliation? Reconciliation { get; set; }

    [JsonPropertyName("selectedAdditionalServices")]
    public List<AdditionalService>? SelectedAdditionalServices { get; set; }

    [JsonPropertyName("boughtAt")]
    public DateTime? BoughtAt { get; set; }
}

public class LineItemOffer
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("external")]
    public External? External { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }
}

public class External
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }
}

public class AdditionalService
{
    public string? DefinitionId { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("price")]
    public Common.Money? Price { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }
}

public class Surcharge
{
    public string? Provider { get; set; }
    public DateTime? FinishedAt { get; set; }
    public Common.Money? PaidAmount { get; set; }
    public Common.Money? Reconciliation { get; set; }
    public List<string>? Features { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public Common.Money? Amount
    {
        get => PaidAmount ?? _amount;
        set => _amount = value;
    }
    private Common.Money? _amount;
}

public class Discount
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public Common.Money? Amount { get; set; }
}

public class OrderMarketplace
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

public class OrderSummary
{
    [JsonPropertyName("totalToPay")]
    public Common.Money? TotalToPay { get; set; }
}

/// <summary>
/// Response from order search
/// </summary>
public class OrdersSearchResult
{
    [JsonPropertyName("checkoutForms")]
    public List<Order> CheckoutForms { get; set; } = new();

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }
}

/// <summary>
/// Query parameters for order search
/// </summary>
public class OrderSearchParams
{
    public string? BuyerLogin { get; set; }
    public string? MarketplaceId { get; set; }
    public string? PaymentId { get; set; }
    public string? SurchargeId { get; set; }
    public string? DeliveryMethodId { get; set; }
    public string? FulfillmentStatus { get; set; }
    public string? FulfillmentProviderId { get; set; }
    public string? LineItemsSent { get; set; }

    public int? Offset { get; set; }
    public int? Limit { get; set; }
    public List<string>? Status { get; set; }
    public DateTime? BoughtAtFrom { get; set; }
    public DateTime? BoughtAtTo { get; set; }
    public DateTime? UpdatedAtFrom { get; set; }
    public DateTime? UpdatedAtTo { get; set; }
    public string? Sort { get; set; }

    public Dictionary<string, string> ToQueryParams()
    {
        var parameters = new Dictionary<string, string>();
        
        if (Offset.HasValue)
            parameters["offset"] = Offset.Value.ToString();
        
        if (Limit.HasValue)
            parameters["limit"] = Limit.Value.ToString();
        
        if (Status is { Count: > 1 })
            throw new ArgumentException("Allegro accepts one checkout form status per request.", nameof(Status));
        if (Status is [var status])
            parameters["status"] = status;

        if (!string.IsNullOrEmpty(BuyerLogin))
            parameters["buyer.login"] = BuyerLogin;
        if (!string.IsNullOrEmpty(MarketplaceId))
            parameters["marketplace.id"] = MarketplaceId;
        if (!string.IsNullOrEmpty(PaymentId))
            parameters["payment.id"] = PaymentId;
        if (!string.IsNullOrEmpty(SurchargeId))
            parameters["surcharges.id"] = SurchargeId;
        if (!string.IsNullOrEmpty(DeliveryMethodId))
            parameters["delivery.method.id"] = DeliveryMethodId;
        if (!string.IsNullOrEmpty(FulfillmentStatus))
            parameters["fulfillment.status"] = FulfillmentStatus;
        if (!string.IsNullOrEmpty(FulfillmentProviderId))
            parameters["fulfillment.provider.id"] = FulfillmentProviderId;
        if (!string.IsNullOrEmpty(LineItemsSent))
            parameters["fulfillment.shipmentSummary.lineItemsSent"] = LineItemsSent;
        
        if (BoughtAtFrom.HasValue)
            parameters["lineItems.boughtAt.gte"] = BoughtAtFrom.Value.ToString("o");
        
        if (BoughtAtTo.HasValue)
            parameters["lineItems.boughtAt.lte"] = BoughtAtTo.Value.ToString("o");
        
        if (UpdatedAtFrom.HasValue)
            parameters["updatedAt.gte"] = UpdatedAtFrom.Value.ToString("o");
        
        if (UpdatedAtTo.HasValue)
            parameters["updatedAt.lte"] = UpdatedAtTo.Value.ToString("o");
        
        if (!string.IsNullOrEmpty(Sort))
            parameters["sort"] = Sort;
        
        return parameters;
    }
}

/// <summary>Cash on delivery payment settled by Allegro.</summary>
public record CodBookedPayment(string PaymentId, string ShipmentId, Common.Money PaidAmount, DateTimeOffset PaidAt);

public record LineItemAllegroAds(bool Attributed);

public record OrderNote(string Text);

internal sealed class OrderNoteConverter : Common.StringOrObjectConverter<OrderNote>
{
    protected override OrderNote FromString(string value) => new(value);
}

public record FulfillmentProvider(string Id);

public record DeliveryCancellation(DateTimeOffset Date);

public record InvoiceCompany(string Name, string? TaxId, string? VatPayerStatus, List<InvoiceCompanyId>? Ids);

public record InvoiceCompanyId(string Type, string Value);

public record InvoicePerson(string FirstName, string LastName);

public record LineItemSerialNumbers(bool Expected, List<LineItemSerialNumber>? Entries);

public record LineItemSerialNumber(string Value, bool? Returned);

public record LineItemDeposit(Common.Money Price);

public record LineItemVoucher(string Code, string Type, string Status, string? ExternalTransactionId, Common.Money Value);

public record LineItemTax(string? Rate, string? Subject, string? Exemption);

internal sealed class ShipmentStatusConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? reader.GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture)
            : reader.GetString();

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
