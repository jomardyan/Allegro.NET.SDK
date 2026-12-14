using System.Net;
using System.Text;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Models.Messaging;
using AllegroApi.Models.Miscellaneous;
using AllegroApi.Models.Offers;
using AllegroApi.Models.PostPurchaseIssues;
using Task = System.Threading.Tasks.Task;

namespace AllegroApi.Tests.Clients;

public class AllegroNewsTests : IDisposable
{
    private const string Beta = "application/vnd.allegro.beta.v1+json";
    private const string Public = "application/vnd.allegro.public.v1+json";
    private readonly Handler _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public AllegroNewsTests()
    {
        _http = new HttpClient(_handler);
        _api = new AllegroApiClient(_http, new AllegroApiOptions
        {
            AccessToken = "test-token", MaxRetryAttempts = 1, RetryDelayMilliseconds = 0, RetryNonIdempotentRequests = true
        });
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
    }

    private sealed class Handler : HttpMessageHandler
    {
        public Queue<Func<HttpRequestMessage, Task<HttpResponseMessage>>> Responses { get; } = new();

        public void Json(string path, string json, string accept = Public, HttpMethod? method = null,
            Action<JsonElement>? checkBody = null)
        {
            Responses.Enqueue(async request =>
            {
                Assert.Equal(method ?? HttpMethod.Get, request.Method);
                Assert.Equal(path, request.RequestUri!.PathAndQuery);
                Assert.Equal(accept, request.Headers.Accept.Single().MediaType);
                if (checkBody != null)
                {
                    Assert.Equal(accept, request.Content!.Headers.ContentType!.MediaType);
                    using var document = JsonDocument.Parse(await request.Content.ReadAsStringAsync());
                    checkBody(document.RootElement);
                }
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, accept)
                };
            });
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            => Responses.Dequeue()(request);
    }

    [Fact]
    public async Task CampaignOffers_PreserveFalseFilterAndReturnEligibilityDetails()
    {
        _handler.Json("/sale/badge-campaigns/C1/selected-offers?offerId=700&meetsConditions=false&offset=0&limit=1",
            """
            {"count":1,"totalCount":1,"selectedOffers":[{"offer":{"id":"700"},"product":{"id":"p1"},
              "offerConditions":{"meetsConditions":false,"violations":[{"code":"PRICE","message":"Too high"}]},
              "prices":{"base":{"amount":"14.00","currency":"PLN"}}}]}
            """);
        var page = await _api.Badges.GetSelectedOffersAsync("C1", "700", false, 0, 1);
        var offer = Assert.Single(page.SelectedOffers);
        Assert.Equal("PRICE", Assert.Single(offer.OfferConditions.Violations!).Code);
        Assert.Equal("14.00", offer.Prices!.Base!.Amount);
        Assert.Equal("p1", offer.Product!.Id);

        _handler.Json("/sale/badge-campaigns/C1/selected-offers",
            """
            {"count":1,"totalCount":25,"selectedOffers":[{"offer":{"id":"701"},
              "offerConditions":{"meetsConditions":true},"restrictions":{"campaignStock":{"min":2,"max":5},
              "maxPartnerPrice":{"amount":"10.00","currency":"PLN"}}}]}
            """);
        var eligible = await _api.Badges.GetSelectedOffersAsync("C1");
        Assert.Equal(25, eligible.TotalCount);
        Assert.Equal(5, eligible.SelectedOffers[0].Restrictions!.CampaignStock!.Max);
    }

    [Fact]
    public async Task OfferEvents_ReadNestedParticipationAndOfferId()
    {
        _handler.Json("/sale/offer-events?type=OFFER_CAMPAIGN_PARTICIPATION_CHANGED",
            """
            {"offerEvents":[{"type":"OFFER_CAMPAIGN_PARTICIPATION_CHANGED","offer":{"id":"700"},
              "campaignParticipation":{"id":"a1","campaign":{"id":"C1"},"state":"ACTIVE"}}]}
            """);
        var events = await _api.Miscellaneous.GetOfferEventsAsync(type: SellerOfferEvent.CampaignParticipationChanged);
        var item = Assert.Single(events.OfferEvents!);
        Assert.Equal("700", item.OfferId);
        Assert.Equal("C1", item.CampaignParticipation!.Campaign.Id);
        Assert.Equal("ACTIVE", item.CampaignParticipation.State);
    }

    [Fact]
    public async Task CustomerReturns_SynchronizeByUpdateTimeAndReadAutomotiveReasons()
    {
        const string item = """
            {"id":"r1","updatedAt":"2026-11-30T12:00:00Z",
             "items":[{"reason":{"type":"WRONG_TIRE_SIZE","userComment":"Too big"}}]}
            """;
        _handler.Json("/order/customer-returns?orderId=o1&updatedAt.gte=2026-11-30T12%3A00%3A00%2B01%3A00&updatedAt.lte=2026-12-01T00%3A00%3A00Z",
            $$"""{"customerReturns":[{{item}}]}""", Beta);
        var page = await _api.CustomerReturns.GetCustomerReturnsAsync(orderId: "o1",
            updatedAtGte: "2026-11-30T12:00:00+01:00", updatedAtLte: "2026-12-01T00:00:00Z");
        var result = Assert.Single(page.CustomerReturns!);
        Assert.Equal("WRONG_TIRE_SIZE", result.Items![0].Reason);
        Assert.Equal("Too big", result.Items[0].ReasonDetails!.UserComment);

        _handler.Json("/order/customer-returns/r1", item, Beta);
        var detail = await _api.CustomerReturns.GetCustomerReturnByIdAsync("r1");
        Assert.Equal(DateTimeOffset.Parse("2026-11-30T12:00:00Z"), detail.UpdatedAt);
        Assert.Equal(result.UpdatedAt, detail.UpdatedAt);
    }

    [Fact]
    public async Task ReturnPdf_OverridesHeadersOnlyForThisRequest()
    {
        byte[] pdf = [37, 80, 68, 70, 0, 255];
        _handler.Responses.Enqueue(request =>
        {
            Assert.Equal("/order/customer-returns/r1/files", request.RequestUri!.AbsolutePath);
            Assert.Equal("application/pdf", request.Headers.Accept.Single().MediaType);
            Assert.Equal("pl-PL", request.Headers.AcceptLanguage.Single().Value);
            return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(pdf) });
        });
        Assert.Equal(pdf, await _api.CustomerReturns.DownloadCustomerReturnPdfAsync("r1", "pl-PL"));

        _handler.Json("/me", """{"features":["BRAND_PROTECTION_CONDITIONS_ACCEPTED","FUTURE_FEATURE"]}""");
        var account = await _api.Account.GetMeAsync();
        Assert.True(account.BrandProtectionConditionsAccepted);
        Assert.Contains("FUTURE_FEATURE", account.Features!);
        Assert.Empty(_http.DefaultRequestHeaders.AcceptLanguage);
    }

    [Fact]
    public async Task Claim_ReadsFreeReturnFlagAndPostsSmartLabelMessage()
    {
        _handler.Json("/sale/issues?status=CLAIM_SUBMITTED&status=DISPUTE_ONGOING",
            """
            {"issues":[{"currentState":{"returnRequired":false,"isFreeReturnAvailable":true}},
                       {"currentState":{"returnRequired":null,"isFreeReturnAvailable":false}}]}
            """, Beta);
        var page = await _api.PostPurchaseIssues.GetIssuesAsync(statuses: ["CLAIM_SUBMITTED", "DISPUTE_ONGOING"]);
        Assert.True(page.Issues![0].CurrentState!.IsFreeReturnAvailable);
        Assert.False(page.Issues[1].CurrentState!.IsFreeReturnAvailable);

        _handler.Json("/sale/issues/i1/message", """{"id":"m1"}""", Beta, HttpMethod.Post, body =>
        {
            Assert.Equal("RETURN_ALLEGRO_FREE_RETURN", body.GetProperty("type").GetString());
            Assert.Equal("Please return the item.", body.GetProperty("text").GetString());
        });
        var result = await _api.PostPurchaseIssues.AddMessageToIssueAsync("i1",
            new AddIssueMessageRequest { Type = AddIssueMessageRequest.AllegroFreeReturn, Text = "Please return the item." });
        Assert.Equal("m1", result.Id);
    }

    [Fact]
    public async Task Messaging_BetaUsesCursorsAndPreservesPublicOffsetPagination()
    {
        _handler.Json("/messaging/threads?limit=10&page.id=x%2By&read=false&status=OPEN&type=POST_PURCHASE_ISSUE&orderId=o1",
            """
            {"threads":[{"id":"t1","type":"POST_PURCHASE_ISSUE","subType":"PACKAGE_LOST","status":"OPEN",
              "participants":[{"role":"BUYER","login":"buyer"}],"orders":[{"id":"o1","offers":[{"id":"1","quantity":2}]}]}],
              "nextPage":{"id":"more"}}
            """, Beta);
        var page = await _api.Messaging.Beta.GetThreadsAsync(10, "x+y", false, "OPEN", ["POST_PURCHASE_ISSUE"], "o1");
        Assert.Equal("more", page.NextPage!.Id);
        var thread = Assert.Single(page.Threads!);
        Assert.Equal("PACKAGE_LOST", thread.SubType);
        Assert.Equal("BUYER", thread.Participants![0].Role);
        Assert.Equal(2, thread.Orders![0].Offers![0].Quantity);

        _handler.Json("/messaging/threads/t1/messages", """{"author":{"role":"SELLER"}}""", Beta, HttpMethod.Post,
            body => Assert.Equal("a1", body.GetProperty("attachments")[0].GetProperty("id").GetString()));
        var message = await _api.Messaging.Beta.SendMessageAsync("t1", new SendMessageRequest { AttachmentIds = ["a1"] });
        Assert.Equal("SELLER", message.Author!.Role);

        _handler.Json("/messaging/threads?limit=20&offset=1", """{"threads":[]}""");
        Assert.Empty((await _api.Messaging.GetThreadsAsync(offset: 1)).Threads!);
    }

    [Fact]
    public async Task InvoiceUpload_RebuildsPdfAndMetadataForRetries()
    {
        byte[] bytes = [37, 80, 68, 70, 255];
        foreach (var status in new[] { HttpStatusCode.ServiceUnavailable, HttpStatusCode.Created })
        {
            _handler.Responses.Enqueue(async request =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("/order/o1/billing-documents/files", request.RequestUri!.AbsolutePath);
                Assert.Equal(Public, request.Headers.Accept.Single().MediaType);
                var parts = Assert.IsType<MultipartFormDataContent>(request.Content)
                    .ToDictionary(p => p.Headers.ContentDisposition!.Name!.Trim('"'));
                Assert.Equal("application/pdf", parts["file"].Headers.ContentType!.MediaType);
                Assert.Equal(bytes, await parts["file"].ReadAsByteArrayAsync());
                Assert.Equal("INV/2026", await parts["invoiceNumber"].ReadAsStringAsync());
                return new HttpResponseMessage(status) { Content = new StringContent("""{"id":"invoice-id"}""") };
            });
        }
        var result = await _api.Orders.UploadBillingDocumentFileAsync("o1", bytes, "INV/2026");
        Assert.Equal("invoice-id", result.Id);
        Assert.Empty(_handler.Responses);
    }

    [Fact]
    public async Task Order_ReportsAdsAndSettledCashOnDeliveryPayments()
    {
        _handler.Json("/order/checkout-forms/o1",
            """
            {"lineItems":[{"allegroAds":{"attributed":true}}],"codBookedPayments":[{"paymentId":"p1",
              "shipmentId":"s1","paidAmount":{"amount":"149.99","currency":"PLN"},"paidAt":"2026-08-23T10:23:43.123Z"}]}
            """);
        var order = await _api.Orders.GetOrderAsync("o1");
        Assert.True(order.LineItems[0].AllegroAds!.Attributed);
        Assert.Equal("149.99", Assert.Single(order.CodBookedPayments!).PaidAmount.Amount);
    }

    [Fact]
    public async Task Ingredients_ParsesComponentsAndDiagnostics()
    {
        _handler.Json("/ingredients/parse",
            """
            {"products":[{"items":[{"name":"shampoo","ingredients":[{"name":"Aqua"}],
              "warnings":[{"code":"W","message":"Check","context":"water"}]}],"errors":[]}]}
            """, Public, HttpMethod.Post, body =>
            {
                Assert.Equal("5363", body.GetProperty("categoryId").GetString());
                Assert.Equal("water", body.GetProperty("products")[0].GetProperty("ingredients").GetString());
            });
        var parsed = await _api.Products.ParseIngredientsAsync(new("5363", [new("water")]));
        var component = Assert.Single(parsed.Products[0].Items!);
        Assert.Equal("Aqua", component.Ingredients![0].Name);
        Assert.Equal("water", component.Warnings![0].Context);
    }

    [Fact]
    public async Task Offer_PreservesWarehouseLocationCompositionAndAiImageMetadata()
    {
        _handler.Json("/fulfillment/warehouse", """
            {"id":"w1","name":"Warehouse","location":{"street":"Street 1","city":"Poznan","countryCode":"PL"}}
            """);
        var warehouse = await _api.Fulfillment.GetWarehouseAsync();
        _handler.Json("/sale/product-offers",
            """
            {"productSet":[{"quantity":{"value":1},"composition":{"mode":"MANUAL","components":[
              {"ingredients":[{"name":"Aqua"}]}]}}],"aiCoCreatedContent":{"images":[{"url":"https://example.org/i"}]}}
            """, Public, HttpMethod.Post, body =>
            {
                Assert.Equal("Street 1", body.GetProperty("location").GetProperty("street").GetString());
                var product = body.GetProperty("productSet")[0];
                Assert.Equal(1, product.GetProperty("quantity").GetProperty("value").GetInt32());
                Assert.Equal("Aqua", product.GetProperty("composition").GetProperty("components")[0]
                    .GetProperty("ingredients")[0].GetProperty("name").GetString());
                Assert.False(product.GetProperty("composition").TryGetProperty("mode", out _));
            });
        var offer = await _api.Offers.CreateProductOfferAsync(new SaleProductOfferRequestV1
        {
            Location = warehouse.Location,
            ProductSet = [new ProductSet { Composition = new([new(null, [new("Aqua")])]) }]
        });
        Assert.Equal("MANUAL", offer.ProductSet![0].Composition!.Mode);
        Assert.Equal("https://example.org/i", offer.AiCoCreatedContent!.Images![0].Url);
    }

    [Fact]
    public async Task ImageUpload_UsesJsonForUrlAndQueryFlagForBytes()
    {
        _handler.Json("/sale/images", "{}", Public, HttpMethod.Post,
            body => Assert.True(body.GetProperty("isAiCoCreated").GetBoolean()));
        await _api.Images.UploadImageFromUrlAsync("https://example.org/i", isAiCoCreated: true);

        _handler.Responses.Enqueue(async request =>
        {
            Assert.Equal("https://upload.allegro.pl/sale/images?isAiCoCreated=false", request.RequestUri!.AbsoluteUri);
            Assert.Equal(new byte[] { 1, 2 }, await request.Content!.ReadAsByteArrayAsync());
            return new HttpResponseMessage { Content = new StringContent("{}") };
        });
        await _api.Images.UploadImageAsync([1, 2], isAiCoCreated: false);
    }

    [Fact]
    public async Task PublicRatings_ReadLocalizedCommentsAndReviewMetadata()
    {
        _handler.Json("/sale/user-ratings?limit=20&offset=0",
            """
            {"ratings":[{"buyer":{"login":"buyer"},"order":{"id":"o1"},"comment":{"text":"Great","language":"en-US"},
             "recommended":true,"firstNegativeReviewInLast30Days":false,"answer":{"text":"Thanks","language":"en-US"},
             "justifications":[{"text":"Fast","visibleForBuyer":true}],"removal":{"request":{"source":"SELLER"}}}]}
            """);
        var rating = Assert.Single((await _api.Users.GetUserRatingsAsync()).Ratings!);
        Assert.Equal("Great", rating.Comment);
        Assert.Equal("en-US", rating.CommentDetails!.Language);
        Assert.Equal("o1", rating.OrderId);
        Assert.Equal("buyer", rating.Author!.Login);
        Assert.Equal("SELLER", rating.Removal!.Request!.Source);
        Assert.True(rating.Justifications![0].VisibleForBuyer);
    }

    [Fact]
    public async Task BillingAndDeposits_ReadTypeGroupAndBothPricingModes()
    {
        _handler.Json("/billing/billing-entries?limit=100&offset=0",
            """
            {"billingEntries":[{"type":{"id":"A","group":{"id":"B","name":"Fee"}},"asset":"DEBIT","marketplaceId":"allegro-pl"}]}
            """);
        var entry = Assert.Single((await _api.Billing.GetBillingEntriesAsync()).BillingEntriesList!);
        Assert.Equal("Fee", entry.TypeDetails!.Group!.Name);
        Assert.Equal("DEBIT", entry.Asset);
        Assert.Equal("allegro-pl", entry.MarketplaceId);

        _handler.Json("/deposit/types",
            """
            {"deposits":[{"pricingMode":"CUSTOM","currency":"CZK"},{"pricingMode":"FIXED","price":{"amount":"2.00","currency":"PLN"}}]}
            """);
        var deposits = (await _api.Miscellaneous.GetDepositTypesAsync()).Deposits!;
        Assert.Equal("CUSTOM", deposits[0].PricingMode);
        Assert.Equal("CZK", deposits[0].Currency);
        Assert.Equal(2m, deposits[1].Price!.Amount);
    }

    [Fact]
    public async Task Gpsr_GetResponsiblePersonAndDeleteProducerUseDocumentedRoutes()
    {
        _handler.Json("/sale/responsible-persons/id1", """{"id":"id1","personalData":{"name":"Person"}}""");
        Assert.Equal("Person", (await _api.ResponsiblePersons.GetResponsiblePersonAsync("id1")).PersonalData!.Name);
        _handler.Responses.Enqueue(request =>
        {
            Assert.Equal(HttpMethod.Delete, request.Method);
            Assert.Equal("/sale/responsible-producers/id2", request.RequestUri!.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });
        await _api.ResponsibleProducers.DeleteResponsibleProducerAsync("id2");
        Assert.Empty(_handler.Responses);
    }

    [Fact]
    public async Task Shipping_ReadsPhysicalRatesAndPerCarrierWaybills()
    {
        _handler.Json("/sale/shipping-rates/r1",
            """
            {"type":"PHYSICAL","dispatchCountry":"PL","rates":[{"maxQuantityPerPackage":3,
              "firstItemRate":{"amount":"10.99","currency":"PLN"},"shippingTime":{"from":"P1D","to":"P2D"}}]}
            """);
        var rates = await _api.Shipping.GetShippingRatesSetAsync("r1");
        Assert.Equal("PHYSICAL", rates.Type);
        Assert.Equal("PL", rates.DispatchCountry);
        Assert.Equal("10.99", rates.Rates![0].FirstItemRate!.Amount);

        _handler.Json("/shipment-management/shipments/s1",
            """
            {"packages":[{"transportingInfo":[{"carrierId":"INPOST","carrierWaybill":"123"},
                                               {"carrierId":"ALLEGRO","carrierWaybill":""}]}]}
            """);
        var shipment = await _api.ShipmentManagement.GetShipmentDetailsAsync("s1");
        var carriers = shipment.Packages![0].TransportingInfo!;
        Assert.Equal("123", carriers[0].CarrierWaybill);
        Assert.Equal("", carriers[1].CarrierWaybill);
    }

    [Fact]
    public async Task ReturnPolicy_FulfillmentSettingIsCreateOnly()
    {
        var request = new Models.AfterSales.ReturnPolicyRequest { Name = "Policy", IsFulfillment = true };
        const string endpoint = "/after-sales-service-conditions/return-policies";
        _handler.Json(endpoint, """{"id":"r1","isFulfillment":true}""", Public, HttpMethod.Post,
            body => Assert.True(body.GetProperty("isFulfillment").GetBoolean()));
        Assert.True((await _api.AfterSales.CreateReturnPolicyAsync(request)).IsFulfillment);
        _handler.Json(endpoint + "/r1", "{}", Public, HttpMethod.Put,
            body => Assert.False(body.TryGetProperty("isFulfillment", out _)));
        await _api.AfterSales.UpdateReturnPolicyAsync("r1", request);
    }

    [Fact]
    public async Task Product_ParsesAiImagesAlongsideStructuredDescription()
    {
        _handler.Json("/sale/products/p1",
            """
            {"description":{"sections":[{"items":[{"type":"TEXT","content":"Hello"}]}]},
             "tecdocSpecification":{"id":"t1"},"trustedContent":{"paths":["name"]},
             "aiCoCreatedContent":{"images":[{"url":"https://example.org/i"}],"paths":[]}}
            """);
        var product = await _api.Products.GetProductAsync("p1");
        Assert.True(product.AiCoCreatedContent);
        Assert.Equal("https://example.org/i", product.AiContent!.Images![0].Url);
        Assert.Equal("Hello", product.Description);
        Assert.Equal("t1", product.TecdocSpecification);
    }

    [Fact]
    public async Task OlderStringPayloads_RemainReadable()
    {
        _handler.Json("/sale/user-ratings/r1", """{"comment":"Thanks"}""");
        Assert.Equal("Thanks", (await _api.Users.GetUserRatingAsync("r1")).Comment);
        _handler.Json("/order/customer-returns/r1", """{"items":[{"reason":"OTHER"}]}""", Beta);
        var item = await _api.CustomerReturns.GetCustomerReturnByIdAsync("r1");
        Assert.Equal("OTHER", item.Items![0].Reason);
        _handler.Json("/billing/billing-entries?limit=100&offset=0", """{"billingEntries":[{"type":"FEE"}]}""");
        Assert.Equal("FEE", (await _api.Billing.GetBillingEntriesAsync()).BillingEntriesList![0].Type);
    }

    [Fact]
    public async Task ReturnPdf_MapsApiErrorsAndHonorsCancellation()
    {
        _handler.Responses.Enqueue(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("""{"errors":[]}""")
        }));
        await Assert.ThrowsAsync<AllegroApi.Exceptions.AllegroNotFoundException>(() =>
            _api.CustomerReturns.DownloadCustomerReturnPdfAsync("unknown"));

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _api.CustomerReturns.DownloadCustomerReturnPdfAsync("r1", cancellationToken: cts.Token));
    }
}
