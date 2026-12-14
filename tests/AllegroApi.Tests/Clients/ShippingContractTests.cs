using System.Net;
using System.Text;
using System.Text.Json;
using AllegroApi.Configuration;

namespace AllegroApi.Tests.Clients;

public sealed class ShippingContractTests : IDisposable
{
    private const string Public = "application/vnd.allegro.public.v1+json";
    private readonly Handler _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public ShippingContractTests()
    {
        _http = new HttpClient(_handler);
        _api = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test-token", MaxRetryAttempts = 0 });
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
    }

    private sealed class Handler : HttpMessageHandler
    {
        public string Json { get; set; } = "{}";
        public string? ETag { get; set; }
        public string? IfMatch { get; private set; }
        public string? Accept { get; private set; }
        public JsonElement Body { get; private set; }
        public byte[]? Bytes { get; set; }
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.PathAndQuery}");
            Accept = request.Headers.Accept.Single().MediaType;
            IfMatch = request.Headers.NonValidated.TryGetValues("If-Match", out var tags) ? tags.Single() : null;
            Body = default;
            if (request.Content != null)
            {
                Assert.Equal(Public, request.Content.Headers.ContentType!.MediaType);
                Body = JsonSerializer.Deserialize<JsonElement>(await request.Content.ReadAsStringAsync(token));
            }

            var response = new HttpResponseMessage(Bytes is { Length: 0 } ? HttpStatusCode.NoContent : HttpStatusCode.OK)
            {
                Content = Bytes == null ? new StringContent(Json, Encoding.UTF8, Public) : new ByteArrayContent(Bytes)
            };
            if (ETag != null)
                response.Headers.TryAddWithoutValidation("ETag", ETag);
            return response;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LabelAndProtocol_ReturnRawBytesOrEmptyFor204(bool pending)
    {
        _handler.Bytes = pending ? [] : [0x25, 0x50, 0x44, 0x46, 0xff, 0x00, 0xe9];
        var bytes = await _api.ShipmentManagement.GetShipmentLabelsAsync(new()
        {
            ShipmentIds = ["s"], PageSize = "A4", CutLine = false, SummaryReport = new("LAST", ["ORDER_ID"])
        });
        Assert.Equal(_handler.Bytes, bytes);
        Assert.Equal("application/octet-stream", _handler.Accept);
        Assert.Equal("POST /shipment-management/label", _handler.Requests.Last());
        Assert.False(_handler.Body.GetProperty("cutLine").GetBoolean());
        Assert.Equal("ORDER_ID", _handler.Body.GetProperty("summaryReport").GetProperty("fields")[0].GetString());

        bytes = await _api.ShipmentManagement.GetShipmentProtocolAsync(new() { ShipmentIds = ["s"] });
        Assert.Equal(_handler.Bytes, bytes);
        Assert.Equal("application/octet-stream", _handler.Accept);
        Assert.Equal("POST /shipment-management/protocol", _handler.Requests.Last());
        Assert.Equal("s", _handler.Body.GetProperty("shipmentIds")[0].GetString());
    }

    [Fact]
    public async Task LegacyShipmentInput_MapsToCommandEnvelopeAndUnits()
    {
        _handler.Json = """{"commandId":"cmd","input":{"deliveryMethodId":"method"}}""";
        var command = await _api.ShipmentManagement.CreateShipmentAsync(new()
        {
            Id = "cmd", DeliveryServiceId = "method",
            Sender = new() { FirstName = "Jan", LastName = "K", Street = "Test", BuildingNumber = "1" },
            Parcels = [new() { Weight = 1.25m, Dimensions = new() { Length = 10, Width = 15, Height = 5 } }]
        });
        Assert.Equal("cmd", command.Id);
        Assert.Equal("cmd", _handler.Body.GetProperty("commandId").GetString());
        Assert.False(_handler.Body.TryGetProperty("parcels", out _));
        var input = _handler.Body.GetProperty("input");
        Assert.Equal("method", input.GetProperty("deliveryMethodId").GetString());
        Assert.Equal("Jan K", input.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("Test 1", input.GetProperty("sender").GetProperty("street").GetString());
        var package = input.GetProperty("packages")[0];
        Assert.Equal(1.25m, package.GetProperty("weight").GetProperty("value").GetDecimal());
        Assert.Equal("KILOGRAMS", package.GetProperty("weight").GetProperty("unit").GetString());
        Assert.Equal("CENTIMETER", package.GetProperty("width").GetProperty("unit").GetString());
    }

    [Fact]
    public async Task DeliveryProposal_SuggestedInputCanBePostedWithoutLosingCredentials()
    {
        _handler.Json = """
            {"suggestedInput":{"deliveryMethodId":"dm","credentialsId":"cred","labelFormat":"ZPL",
            "packages":[{"type":"PACKAGE","weight":{"value":"0.5","unit":"KILOGRAMS"}}]}}
            """;
        var api = _api.ShipmentManagement;
        var proposal = await api.GetDeliveryProposalsAsync("order");
        _handler.Json = """{"commandId":"cmd"}""";
        await api.CreateShipmentAsync(new() { Input = proposal.SuggestedInput });
        var input = _handler.Body.GetProperty("input");
        Assert.Equal("cred", input.GetProperty("credentialsId").GetString());
        Assert.Equal(0.5m, input.GetProperty("packages")[0].GetProperty("weight").GetProperty("value").GetDecimal());

        _handler.Json = """{"commandId":"cmd","shipmentId":"s","status":"SUCCESS"}""";
        var status = await api.GetShipmentCreationStatusAsync("cmd");
        Assert.Equal("cmd", status.Id);
        _handler.Json = """{"commandId":"cancel","input":{"shipmentId":"s"}}""";
        var canceled = await api.CancelShipmentAsync(new() { Id = "cancel", ShipmentId = status.ShipmentId });
        Assert.Equal("s", canceled.ShipmentId);
        Assert.Equal("s", _handler.Body.GetProperty("input").GetProperty("shipmentId").GetString());
    }

    [Fact]
    public async Task DeliveryServices_DecodesServiceIdAndLimits()
    {
        _handler.Json = """
            {"services":[{"id":{"deliveryMethodId":"method","credentialsId":"cred"},"carrierId":"carrier",
            "cashOnDelivery":{"limit":1250.50,"currency":"PLN","forceRequireIban":true}}]}
            """;
        var service = Assert.Single((await _api.ShipmentManagement.GetDeliveryServicesAsync()).DeliveryServices!);
        Assert.Equal("method", service.Id);
        Assert.Equal("cred", service.ServiceId!.CredentialsId);
        Assert.Equal("carrier", service.Carrier);
        Assert.Equal(1250.50m, service.CashOnDelivery!.Limit);
    }

    [Fact]
    public async Task Pickup_UsesCalendarDateAndPickupTime()
    {
        _handler.Json = """
            [{"proposals":[{"shipmentId":"s","pickupTimes":[{"date":"2026-03-05","minTime":"09:00","maxTime":"12:00"}]}]}]
            """;
        var proposals = await _api.ShipmentManagement.GetPickupProposalsAsync(
            new() { ShipmentIds = ["s"], ReadyDate = new(2026, 3, 5) });
        Assert.Equal("2026-03-05", _handler.Body.GetProperty("readyDate").GetString());
        var slot = proposals[0].Proposals![0].PickupTimes[0];
        _handler.Json = """{"commandId":"cmd"}""";
        var result = await _api.ShipmentManagement.CreatePickupAsync(new() { Input = new(["s"], slot, null) });
        Assert.Equal("cmd", result.Id);
        Assert.Equal("09:00", _handler.Body.GetProperty("input").GetProperty("pickupTime").GetProperty("minTime").GetString());
    }

    [Fact]
    public async Task NoticeList_RepeatsAllStatusFilters()
    {
        await _api.Fulfillment.GetAdvanceShipNoticesAsync(5, 10, ["DRAFT", "IN_TRANSIT"]);
        Assert.Equal("GET /fulfillment/advance-ship-notices?offset=5&limit=10&status=DRAFT&status=IN_TRANSIT",
            Assert.Single(_handler.Requests));
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("\"123456\"")]
    public async Task NoticeUpdate_PassesVersionInHeaderOnly(string version)
    {
        _handler.ETag = version;
        _handler.Json = """{"id":"asn","volumeInCc":1250.5,"labels":{"fileUrl":"label"}}""";
        var notice = await _api.Fulfillment.GetAdvanceShipNoticeAsync("asn");
        Assert.Equal(1250.5m, notice.VolumeInCc!.Value);
        Assert.Equal("label", notice.Labels!.FileUrl);
        _handler.ETag = "123457";
        var updated = await _api.Fulfillment.UpdateSubmittedAdvanceShipNoticeAsync("asn",
            new() { IfMatch = notice.ETag, DeclaredVolumeInCc = 1450, Items = [new() { Product = new() { Id = "p" }, Quantity = 2 }] });
        Assert.Equal("PUT /fulfillment/advance-ship-notices/asn/submitted", _handler.Requests.Last());
        Assert.Equal(version, _handler.IfMatch);
        Assert.Equal("123457", updated.ETag);
        Assert.False(_handler.Body.TryGetProperty("ifMatch", out _));
        Assert.Equal(1450, _handler.Body.GetProperty("declaredVolumeInCc").GetDecimal());
    }

    [Fact]
    public async Task NoticeLabels_RequireExplicitMediaType()
    {
        _handler.Bytes = [0xff, 0x00, 0x01];
        Assert.Equal(_handler.Bytes, await _api.Fulfillment.GetAdvanceShipNoticeLabelsAsync("id"));
        Assert.Equal("application/pdf", _handler.Accept);
        Assert.Equal(_handler.Bytes, await _api.Fulfillment.GetAdvanceShipNoticeZplLabelsAsync("id"));
        Assert.Equal("x-application/zpl", _handler.Accept);
    }

    [Fact]
    public async Task Stock_DecodesNestedQuantitiesAndFees()
    {
        _handler.Json = """
            {"stock":[{"product":{"id":"p","gtins":["a","b"]},"quantity":{"available":3,"onHold":4,"onOrder":2},
              "sellingStats":{"lastThirtyDaysSum":30,"lastFourteenDaysAverage":1.5},
              "storageFee":{"status":"CHARGED","feeStatusAt":"2026-01-15","details":{"amountGross":12.3,"currency":"PLN"}}}]}
            """;
        var stock = Assert.Single((await _api.Fulfillment.GetFulfillmentStockAsync()).Products);
        Assert.Equal("p", stock.Id);
        Assert.Equal("b", stock.Product!.Gtins![1]);
        Assert.Equal(9, stock.TotalQuantity);
        Assert.Equal(3, stock.Available);
        Assert.Equal(4, stock.Unfulfillable);
        Assert.Equal(30, stock.SalesStats!.LastThirtyDaysSalesSum);
        Assert.Equal(12.3m, stock.StorageFee!.AmountGross);
    }

    [Fact]
    public async Task PointsOfService_UsesSellerCountryAndRoundTripsStructuredHoursAndPayments()
    {
        _handler.Json = """
            {"posList":[{"address":{"zipCode":"01-100","coordinates":{"lat":50.1,"lon":20.2}},
            "openHours":[{"dayOfWeek":"MONDAY","from":"09:00:00.000","to":"14:00:00.000"}],
            "serviceTime":"PT24H","payments":[{"method":"CARD"}],"confirmationType":"CALL_US"}]}
            """;
        var point = Assert.Single((await _api.PointsOfService.GetPointsOfServiceAsync("seller", "PL")).PointsOfService!);
        Assert.Equal("GET /points-of-service?seller.id=seller&countryCode=PL", Assert.Single(_handler.Requests));
        Assert.Equal(50.1m, point.Address!.Coordinates!.Latitude);
        Assert.Equal("01-100", point.Address.PostCode);
        Assert.Equal(1440, point.ServiceTime);
        Assert.Equal("CARD", Assert.Single(point.Payments!));
        Assert.Equal("09:00:00.000", point.OpeningHours!.Monday![0].From);
        _handler.Json = "{}";
        await _api.PointsOfService.UpdatePointOfServiceAsync("pos", point);
        Assert.Equal("pos", _handler.Body.GetProperty("id").GetString());
        Assert.Equal("PT24H", _handler.Body.GetProperty("serviceTime").GetString());
        Assert.Equal("CARD", _handler.Body.GetProperty("payments")[0].GetProperty("method").GetString());
        Assert.Equal("MONDAY", _handler.Body.GetProperty("openHours")[0].GetProperty("dayOfWeek").GetString());
    }

    [Fact]
    public async Task DefaultPointsOfService_UsesCurrentSellerId()
    {
        _handler.Json = """{"id":"1234","posList":[]}""";
        var points = await _api.PointsOfService.GetPointsOfServiceAsync();
        Assert.Empty(points.PointsOfService!);
        Assert.Equal(new[] { "GET /me", "GET /points-of-service?seller.id=1234" }, _handler.Requests);
    }

    [Fact]
    public async Task DraftNotice_PutsCourierAndVersionThenDeletesById()
    {
        _handler.Json = """{"id":"asn","shipping":{"method":"COURIER_BY_SELLER","courier":{"trackingNumbers":["abc"]}}}""";
        var result = await _api.Fulfillment.UpdateAdvanceShipNoticeAsync("asn", new()
        {
            Shipping = new() { Method = "COURIER_BY_SELLER", CarrierName = "Carrier", TrackingNumber = "abc" }
        }, "123456");
        Assert.Equal("abc", result.Shipping!.TrackingNumber);
        Assert.Equal("123456", _handler.IfMatch);
        var courier = _handler.Body.GetProperty("shipping").GetProperty("courier");
        Assert.Equal("Carrier", courier.GetProperty("name").GetString());
        Assert.Equal("abc", courier.GetProperty("trackingNumbers")[0].GetString());

        _handler.Bytes = [];
        await _api.Fulfillment.DeleteAdvanceShipNoticeAsync("asn");
        Assert.Equal(new[] { "PUT /fulfillment/advance-ship-notices/asn", "DELETE /fulfillment/advance-ship-notices/asn" },
            _handler.Requests);
    }

    [Fact]
    public void MissingNoticeVersion_RejectsUpdateWithoutSendingRequest()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = _api.Fulfillment.UpdateSubmittedAdvanceShipNoticeAsync("asn", new());
        });
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task ReceivingState_MapsAllReceivedConditions()
    {
        _handler.Json = """
            {"stage":"COMPLETED","content":[{"product":{"id":"p"},"expected":4,
            "received":[{"quantity":3,"receivedType":"SELLABLE"},{"quantity":1,"receivedType":"DAMAGE"}]}]}
            """;
        var state = await _api.Fulfillment.GetAdvanceShipNoticeReceivingStateAsync("asn");
        var item = Assert.Single(state.Items!);
        Assert.Equal("p", item.ProductId);
        Assert.Equal(4, item.QuantityExpected);
        Assert.Equal(4, item.QuantityReceived);
        Assert.Equal("DAMAGE", item.Received![1].ReceivedType);
    }

    [Fact]
    public async Task Parcel_ItemsRetainAllSerialNumbers()
    {
        _handler.Json = """
            {"orderId":"o","parcels":[{"waybill":"wb","items":[{"serialNumbers":["1","2"],"offerId":"offer"}]}]}
            """;
        var parcel = Assert.Single((await _api.Fulfillment.GetOrderParcelsAsync("o")).Parcels);
        Assert.Equal("wb", parcel.TrackingNumber);
        Assert.Equal("1", parcel.Items![0].SerialNumber);
        Assert.Equal("2", parcel.Items[0].SerialNumbers![1]);
    }

    [Fact]
    public async Task RemovalPreferences_RoundTripOperationAndPostalCode()
    {
        _handler.Json = """
            {"operation":"WITHDRAWAL","address":{"postalCode":"40-123","phone":{"countryCode":"+48","number":"123"}}}
            """;
        var pref = await _api.Fulfillment.GetRemovalPreferencesAsync();
        Assert.Equal("WITHDRAWAL", pref.Type);
        Assert.Equal("40-123", pref.DeliveryAddress!.PostCode);
        await _api.Fulfillment.CreateRemovalPreferencesAsync(pref);
        Assert.Equal("WITHDRAWAL", _handler.Body.GetProperty("operation").GetString());
        Assert.Equal("123", _handler.Body.GetProperty("address").GetProperty("phone").GetProperty("number").GetString());
    }

    [Fact]
    public async Task DeliveryMethods_UsesMarketplaceAndReturnsWeightConstraints()
    {
        _handler.Json = """
            {"deliveryMethods":[{"id":"m","shippingRatesConstraints":{"maxPackageWeight":{"max":"30","unit":"KG"}}}]}
            """;
        var method = Assert.Single((await _api.Shipping.GetDeliveryMethodsAsync("allegro-cz")).DeliveryMethods!);
        Assert.Equal("GET /sale/delivery-methods?marketplace=allegro-cz", Assert.Single(_handler.Requests));
        Assert.Equal("30", method.ShippingRatesConstraints!.MaxPackageWeight!.Max);
    }
}
