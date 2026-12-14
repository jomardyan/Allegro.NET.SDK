using System.Net;
using System.Text;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Models.Orders;
using AllegroApi.Models.Payments;
using AllegroApi.Models.Users;
using RefundAmount = AllegroApi.Models.Payments.RefundAmount;

namespace AllegroApi.Tests.Clients;

// Wire fixtures are independent of the SDK models so incorrect JsonPropertyName attributes fail tests.
public class CommerceContractTests : IDisposable
{
    private readonly CaptureHandler _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public CommerceContractTests()
    {
        _http = new HttpClient(_handler);
        _api = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test", MaxRetryAttempts = 0 });
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public string? Response { get; set; } = "{}";
        public string? Path { get; private set; }
        public HttpMethod? Method { get; private set; }
        public JsonElement Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Method = request.Method;
            Path = request.RequestUri!.PathAndQuery;
            if (request.Content != null)
                Body = JsonSerializer.Deserialize<JsonElement>(await request.Content.ReadAsStringAsync(token));
            return Response == null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(Response, Encoding.UTF8, "application/json")
                };
        }
    }

    [Fact]
    public async Task OrderFilters_UseDocumentedKeysAndEscapeValues()
    {
        var date = new DateTime(2026, 4, 20, 10, 0, 0, DateTimeKind.Utc);
        await _api.Orders.GetOrdersAsync(new OrderSearchParams
        {
            BoughtAtFrom = date, BoughtAtTo = date.AddHours(1), MarketplaceId = "allegro-pl",
            BuyerLogin = "a+b", LineItemsSent = "SOME", Status = ["READY_FOR_PROCESSING"]
        });
        Assert.Contains("buyer.login=a%2Bb", _handler.Path);
        Assert.Contains("lineItems.boughtAt.gte=2026-04-20T10%3A00%3A00.0000000Z", _handler.Path);
        Assert.Contains("lineItems.boughtAt.lte=2026-04-20T11%3A00%3A00.0000000Z", _handler.Path);
        Assert.Contains("marketplace.id=allegro-pl", _handler.Path);
        Assert.Contains("fulfillment.shipmentSummary.lineItemsSent=SOME", _handler.Path);
        Assert.Contains("status=READY_FOR_PROCESSING", _handler.Path);
    }

    [Fact]
    public async Task Order_HandlesDistinctReconciliationFormatsAndShipmentSummary()
    {
        _handler.Response = """
            {
                "fulfillment":{"provider":{"id":"SELLER"},"shipmentSummary":{"lineItemsSent":"ALL"}},
                "payment":{"reconciliation":{"amount":"12.30","currency":"CZK"}},
                "delivery":{"address":{"zipCode":"12345"}},
                "surcharges":[{"paidAmount":{"amount":"1.75","currency":"CZK"}}],
                "lineItems":[{"serialNumbers":{"expected":true,"entries":[{"value":"SN1","returned":false}]},
                  "reconciliation":{"type":"BILLING","quantity":2,"value":{"amount":"3.00","currency":"CZK"}}}]
            }
            """;
        var order = await _api.Orders.GetOrderAsync("order");
        Assert.Equal("ALL", order.Fulfillment?.ShipmentSummary?.LineItemsSentStatus);
        Assert.Equal("SELLER", order.Fulfillment?.Provider?.Id);
        Assert.Equal("12345", order.Delivery?.Address?.PostCode);
        Assert.Equal(1.75m, Assert.Single(order.Surcharges).Amount?.AmountValue);
        Assert.Equal(12.3m, order.Payment?.Reconciliation?.Amount?.AmountValue);
        var item = Assert.Single(order.LineItems);
        Assert.Equal(3m, item.Reconciliation?.Amount?.AmountValue);
        Assert.Equal(2, item.Reconciliation?.Quantity);
        Assert.Equal("SN1", Assert.Single(item.SerialNumbers!.Entries!).Value);
    }

    [Fact]
    public async Task Fulfillment_PutsRevisionInQueryAndHandlesEmptyResponse()
    {
        _handler.Response = null;
        await _api.Orders.UpdateFulfillmentStatusAsync("order", new FulfillmentUpdateRequest
        {
            Status = "SENT", Revision = "a+b"
        });
        Assert.Equal(HttpMethod.Put, _handler.Method);
        Assert.Equal("/order/checkout-forms/order/fulfillment?checkoutForm.revision=a%2Bb", _handler.Path);
        Assert.Equal("SENT", _handler.Body.GetProperty("status").GetString());
        Assert.False(_handler.Body.TryGetProperty("revision", out _));
    }

    [Fact]
    public async Task BillingTypes_ReadsRootArray()
    {
        _handler.Response = """[{"id":"COM","description":"Commission"}]""";
        var type = Assert.Single((await _api.Billing.GetBillingTypesAsync()).BillingTypes!);
        Assert.Equal("COM", type.Id);
        Assert.Equal("Commission", type.Name);
    }

    [Fact]
    public async Task BillingEntries_RepeatsTypeIdsAndReadsNestedFields()
    {
        _handler.Response = """
            {"billingEntries":[{"offer":{"id":"123"},"order":{"id":"456"},"tax":{"percentage":"23.00"},
              "type":{"id":"COM","name":"Fee","group":{"id":"A","name":"Commissions"}}}]}
            """;
        var entries = await _api.Billing.GetBillingEntriesAsync(typeIds: ["COM", "RET"]);
        Assert.Contains("type.id=COM&type.id=RET", _handler.Path);
        var entry = Assert.Single(entries.BillingEntriesList!);
        Assert.Equal("123", entry.OfferId);
        Assert.Equal("456", entry.OrderId);
        Assert.Equal("23.00", entry.Tax?.Percentage);
        Assert.Equal("A", entry.TypeDetails?.Group?.Id);
    }

    [Fact]
    public async Task PaymentHistory_RepeatsGroupsAndReadsTotalsAndBalance()
    {
        _handler.Response = """
            {"totalCount":77,"count":1,"paymentOperations":[{"group":"INCOME",
             "wallet":{"type":"AVAILABLE","balance":{"amount":"8.88","currency":"PLN"}}}]}
            """;
        var result = await _api.Payments.GetPaymentOperationsHistoryAsync(groups: ["INCOME", "REFUND"]);
        Assert.Contains("group=INCOME&group=REFUND", _handler.Path);
        Assert.Equal(77, result.TotalCount);
        var operation = Assert.Single(result.PaymentOperations!);
        Assert.Equal("INCOME", operation.Group);
        Assert.Equal(8.88m, operation.Wallet?.Balance?.AmountValue);
    }

    [Fact]
    public async Task PaymentRefund_UsesNestedIdsItemizationAndStableCommandId()
    {
        _handler.Response = """
            {"id":"r","payment":{"id":"p"},"order":{"id":"o"},"totalValue":{"amount":"9.99","currency":"PLN"}}
            """;
        var request = new CreatePaymentRefundRequest
        {
            OrderId = "o", PaymentId = "p", Reason = "REFUND",
            LineItems = [new("l", "QUANTITY", Quantity: 1)],
            Delivery = new(new RefundAmount { Amount = "1.25", Currency = "PLN" })
        };
        var refund = await _api.Payments.CreatePaymentRefundAsync(request);
        Assert.Equal(HttpMethod.Post, _handler.Method);
        Assert.Equal("/payments/refunds", _handler.Path);
        Assert.Equal(request.CommandId, _handler.Body.GetProperty("commandId").GetString());
        Assert.True(Guid.TryParse(request.CommandId, out _));
        Assert.False(_handler.Body.TryGetProperty("paymentId", out _));
        Assert.Equal("p", _handler.Body.GetProperty("payment").GetProperty("id").GetString());
        Assert.Equal("o", _handler.Body.GetProperty("order").GetProperty("id").GetString());
        Assert.Equal(1, _handler.Body.GetProperty("lineItems")[0].GetProperty("quantity").GetInt32());
        Assert.Equal("1.25", _handler.Body.GetProperty("delivery").GetProperty("value").GetProperty("amount").GetString());
        Assert.Equal("p", refund.PaymentId);
        Assert.Equal("o", refund.OrderId);
        Assert.Equal("9.99", refund.Amount?.Amount);
    }

    [Fact]
    public async Task PaymentRefund_RejectsAmbiguousAmountBeforeSending()
    {
        var request = new CreatePaymentRefundRequest
        {
            PaymentId = "p", OrderId = "o", Reason = "REFUND",
            Amount = new RefundAmount { Amount = "1.25", Currency = "PLN" }
        };
        await Assert.ThrowsAsync<ArgumentException>(() => _api.Payments.CreatePaymentRefundAsync(request));
        Assert.Null(_handler.Method);
    }

    [Fact]
    public async Task LegacyOperationRefund_PreservesTheRequestedAmount()
    {
        _handler.Response = """{"paymentId":"p","amount":{"amount":"4.90","currency":"PLN"}}""";
        var result = await _api.Payments.RefundPaymentOperationAsync("op", new CreatePaymentRefundRequest
        {
            PaymentId = "p", Reason = "REFUND", Amount = new RefundAmount { Amount = "4.90", Currency = "PLN" }
        });
        Assert.Equal("4.90", _handler.Body.GetProperty("amount").GetProperty("amount").GetString());
        Assert.Equal("4.90", result.Amount?.Amount);
        Assert.Equal("p", result.PaymentId);
    }

    [Fact]
    public async Task RefundList_RepeatsStatusAndFiltersByOrderAndPayment()
    {
        _handler.Response = """{"refunds":[{"id":"r"}],"count":1,"totalCount":8}""";
        var result = await _api.Payments.GetPaymentRefundsAsync(orderId: "o", paymentId: "p", statuses: ["SUCCESS", "PARTIAL"]);
        Assert.Contains("order.id=o", _handler.Path);
        Assert.Contains("payment.id=p", _handler.Path);
        Assert.Contains("status=SUCCESS&status=PARTIAL", _handler.Path);
        Assert.Equal(8, result.TotalCount);
        Assert.Equal("r", Assert.Single(result.Refunds).Id);
    }

    [Fact]
    public async Task CommissionClaimList_FiltersByBuyerIdAndReturnsNumericCommission()
    {
        _handler.Response = """
            {"refundClaims":[{"buyer":{"id":"123"},"commission":{"amount":8.71,"currency":"PLN"}}]}
            """;
        var result = await _api.RefundClaims.GetRefundClaimsAsync(buyerId: "123");
        Assert.Equal("/order/refund-claims?buyer.id=123", _handler.Path);
        var claim = Assert.Single(result.RefundClaims!);
        Assert.Equal("123", claim.Buyer?.Id);
        Assert.Equal(8.71m, claim.Commission?.Amount);
    }

    [Fact]
    public async Task CommissionClaim_SendsLineItemObjectAndClaimedQuantity()
    {
        _handler.Response = """{"id":"c"}""";
        var result = await _api.RefundClaims.CreateRefundClaimAsync(new CreateRefundClaimRequest
        {
            LineItemId = "l", Quantity = 2
        });
        Assert.Equal("c", result.Id);
        Assert.Equal("l", _handler.Body.GetProperty("lineItem").GetProperty("id").GetString());
        Assert.Equal(2, _handler.Body.GetProperty("quantity").GetInt32());
        Assert.False(_handler.Body.TryGetProperty("lineItemId", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CommissionClaim_RequiresPositiveQuantity(int? quantity)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _api.RefundClaims.CreateRefundClaimAsync(
            new CreateRefundClaimRequest { LineItemId = "l", Quantity = quantity }));
        Assert.Null(_handler.Method);
    }

    [Fact]
    public async Task RatingAnswer_PutsMessageAndReadsAnswerOnly()
    {
        _handler.Response = """{"message":"Dziękuję","createdAt":"2026-01-02T03:04:05Z"}""";
        var result = await _api.Users.AnswerUserRatingAsync("r", new AnswerRatingRequest { Text = "Dziękuję" });
        Assert.Equal(HttpMethod.Put, _handler.Method);
        Assert.Equal("/sale/user-ratings/r/answer", _handler.Path);
        Assert.Equal("Dziękuję", _handler.Body.GetProperty("message").GetString());
        Assert.Equal("Dziękuję", result.Answer?.Text);
        Assert.Equal("r", result.Id);
    }

    [Fact]
    public async Task RatingSummary_PreservesLocalizedPercentAndStatistics()
    {
        _handler.Response = """
            {"recommendedPercentage":"99,8","recommended":{"unique":1,"total":2},
              "statistics":{"received":{"total":3}},"user":{"createdAt":"2020-03-01"}}
            """;
        var result = await _api.Users.GetUserRatingsSummaryAsync("user");
        Assert.Equal("99,8", result.RecommendedPercentage);
        Assert.Equal(2L, result.Recommended?.Total);
        Assert.Equal(3L, result.Statistics?.Received.Total);
        Assert.Equal(new DateOnly(2020, 3, 1), result.User?.CreatedAt);
    }

    [Fact]
    public async Task Return_PreservesOfferQuantityPriceAndSerialNumbers()
    {
        _handler.Response = """
            {"items":[{"offerId":"o","quantity":1,"serialNumbers":["SN9"],
             "price":{"amount":"12.99","currency":"PLN"}}]}
            """;
        var item = Assert.Single((await _api.CustomerReturns.GetCustomerReturnByIdAsync("r")).Items!);
        Assert.Equal("o", item.OfferId);
        Assert.Equal(1, item.Quantity);
        Assert.Equal("SN9", Assert.Single(item.SerialNumbers!));
        Assert.Equal(12.99m, item.Price?.AmountValue);
    }
}
