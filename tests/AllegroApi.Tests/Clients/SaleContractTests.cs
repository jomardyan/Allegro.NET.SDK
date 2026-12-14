using System.Net;
using System.Text;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Exceptions;
using Classifieds = AllegroApi.Models.Classifieds;
using AllegroApi.Models.Badges;
using AllegroApi.Models.Miscellaneous;
using AllegroApi.Models.Pricing;
using AllegroApi.Models.SaleExtensions;

namespace AllegroApi.Tests.Clients;

public class SaleContractTests : IDisposable
{
    private readonly Handler _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _client;

    public SaleContractTests()
    {
        _http = new HttpClient(_handler);
        _client = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test", MaxRetryAttempts = 0 });
    }

    public void Dispose()
    {
        _client.Dispose();
        _http.Dispose();
    }

    private sealed class Handler : HttpMessageHandler
    {
        public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
        public string Response { get; set; } = "{}";
        public List<string> Requests { get; } = [];
        public string? Accept { get; private set; }
        public JsonElement Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.PathAndQuery}");
            Accept = request.Headers.Accept.Single().MediaType;
            if (request.Content != null)
                Body = JsonSerializer.Deserialize<JsonElement>(await request.Content.ReadAsStringAsync(token));
            return new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(Response, Encoding.UTF8, "application/json")
            };
        }
    }

    [Fact]
    public async Task QuotesRepeatTheFilterAndReadRealFeeDetails()
    {
        _handler.Response = """
            {"count":1,"quotes":[{"offer":{"id":"a"},"enabled":true,"fee":{"amount":"1.55","currency":"PLN"},
              "nextDate":"2026-03-15T12:00:00Z","name":"Display","type":"LISTING"}]}
            """;
        var result = await _client.Pricing.GetOfferQuotesAsync(["a", "b&c", "d"]);

        Assert.Equal("GET /pricing/offer-quotes?offer.id=a&offer.id=b%26c&offer.id=d", Assert.Single(_handler.Requests));
        Assert.Equal(1, result!.Count);
        var quote = Assert.Single(result.OfferQuotes!);
        Assert.Equal("a", quote.OfferId);
        Assert.Equal("1.55", quote.Fee!.Amount);
        Assert.True(quote.Enabled);
        Assert.Equal(15, quote.NextDate!.Value.Day);
    }

    [Fact]
    public async Task InvalidQuotesNeverReachTransport()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Pricing.GetOfferQuotesAsync(["a", " "]));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Pricing.GetOfferQuotesAsync([]));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Pricing.GetOfferQuotesAsync(Enumerable.Repeat("x", 21).ToList()));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task AlleDiscountSubmissionPreservesPriceAndCommandId()
    {
        _handler.Response = """{"id":"c","output":{"status":"NEW","createdAt":"2026-01-02T00:00:00Z"}}""";
        var command = await _client.AllegroPrices.SubmitOffersAsync(new AlleDiscountSubmitOffersRequest
        {
            CampaignId = "summer",
            OfferIds = ["A"],
            CommandId = "c1b3f63d-d293-4333-911d-a0c1053e2c81",
            ProposedPrice = new SubsidyMoney { Amount = "19.99", Currency = "PLN" }
        });

        Assert.Equal("POST /sale/alle-discount/submit-offer-commands", Assert.Single(_handler.Requests));
        var input = _handler.Body.GetProperty("input");
        Assert.Equal("c1b3f63d-d293-4333-911d-a0c1053e2c81", _handler.Body.GetProperty("commandId").GetString());
        Assert.Equal("summer", input.GetProperty("campaign").GetProperty("id").GetString());
        Assert.Equal("A", input.GetProperty("offer").GetProperty("id").GetString());
        Assert.Equal("19.99", input.GetProperty("proposedPrice").GetProperty("amount").GetString());
        Assert.Equal("NEW", command.Status);
        _handler.Response = """{"id":"c","output":{"status":"SUCCESSFUL","newOfferParticipation":{"participationId":"p"}}}""";
        var status = await _client.AllegroPrices.GetSubmitCommandStatusAsync(command.Id);
        Assert.Equal("p", status.Output!.NewOfferParticipation!.ParticipationId);
    }

    [Fact]
    public async Task AlleDiscountWithdrawalUsesParticipationAndReadsCommandErrors()
    {
        _handler.Response = """{"submittedOffers":[{"offer":{"id":"A"},"participationId":"p"}],"count":1,"totalCount":5}""";
        var page = await _client.AllegroPrices.GetSubmittedOffersAsync("summer");
        Assert.Equal("A", Assert.Single(page.Offers));
        Assert.Equal(5, page.TotalCount);
        _handler.Response = """{"id":"c","output":{"status":"NEW"}}""";
        await _client.AllegroPrices.WithdrawOffersAsync(new AlleDiscountWithdrawOffersRequest
        {
            ParticipationId = Assert.Single(page.SubmittedOffers).ParticipationId
        });
        Assert.Equal("POST /sale/alle-discount/withdraw-offer-commands", _handler.Requests.Last());
        Assert.Equal("p", _handler.Body.GetProperty("input").GetProperty("participationId").GetString());
        Assert.False(_handler.Body.TryGetProperty("offerIds", out _));
        _handler.Response = """{"id":"c","output":{"status":"FAILED","errors":[{"code":"ALREADY_WITHDRAWN"}]}}""";
        var result = await _client.AllegroPrices.GetWithdrawCommandStatusAsync("c");
        Assert.Equal("FAILED", result.Status);
        Assert.Equal("ALREADY_WITHDRAWN", Assert.Single(result.Output!.Errors!).Code);
    }

    [Fact]
    public async Task IncompleteCampaignCommandsCannotUseTheWrongOfferOrPrice()
    {
        var submit = new AlleDiscountSubmitOffersRequest { CampaignId = "summer", OfferIds = ["A"] };
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AllegroPrices.SubmitOffersAsync(submit));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AllegroPrices.SubmitOffersAsync(submit with
        {
            OfferIds = ["A", "B"], ProposedPrice = new SubsidyMoney { Amount = "5", Currency = "PLN" }
        }));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.AllegroPrices.WithdrawOffersAsync(
            new AlleDiscountWithdrawOffersRequest { CampaignId = "summer", OfferIds = ["A"] }));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task CampaignsUseNestedMarketplaceAndEligibleOfferPrices()
    {
        _handler.Response = """
            {"alleDiscountCampaigns":[{"id":"a","marketplace":{"id":"allegro-pl"}},{"id":"b","marketplace":{"id":"allegro-sk"}}]}
            """;
        var campaigns = await _client.AllegroPrices.GetCampaignsAsync("allegro-sk");
        Assert.Equal("GET /sale/alle-discount/campaigns", Assert.Single(_handler.Requests));
        Assert.Equal("b", Assert.Single(campaigns.Campaigns).Id);

        _handler.Response = """
            {"eligibleOffers":[{"id":"x","alleDiscount":{"campaignConditions":{"meetsConditions":true},
              "requiredMerchantPrice":{"amount":"12.50","currency":"EUR"}}}],"count":1,"totalCount":2}
            """;
        var eligible = await _client.AllegroPrices.GetEligibleOffersAsync("b");
        Assert.Equal("x", Assert.Single(eligible.Offers));
        Assert.Equal("12.50", Assert.Single(eligible.EligibleOffers).AlleDiscount!.RequiredMerchantPrice!.Amount);
    }

    [Fact]
    public async Task BundlePublicationIsAnArrayPerMarketplace()
    {
        _handler.Response = """
            {"publication":[{"marketplace":{"id":"allegro-pl"},"status":"ACTIVE"},{"marketplace":{"id":"allegro-sk"},"status":"SUSPENDED"}]}
            """;
        var bundle = await _client.SaleExtensions.GetBundleAsync("b");
        Assert.Equal("ACTIVE", bundle.Publication!.Status);
        Assert.Equal("allegro-sk", bundle.Publications![1].Marketplace!.Id);
        _handler.Response = """{"bundles":[{"offers":[{"id":"a","requiredQuantity":3}]}],"nextPage":{"id":"next"}}""";
        var list = await _client.SaleExtensions.GetBundlesAsync();
        Assert.Equal(3, Assert.Single(Assert.Single(list.Bundles!).Offers!).Quantity);
        Assert.Equal("next", list.NextPage!.Id);
    }

    [Fact]
    public async Task TagAssignmentUsesAnArrayEvenForOneTag()
    {
        await _client.SaleExtensions.AssignTagToOfferAsync("A", new AssignTagRequest { TagId = "T" });
        Assert.Equal("T", _handler.Body.GetProperty("tags")[0].GetProperty("id").GetString());
        Assert.False(_handler.Body.TryGetProperty("tagId", out _));
    }

    [Fact]
    public async Task LoyaltyListRequestsEachMandatoryPromotionTypeAndSupportsPaging()
    {
        _handler.Response = """{"promotions":[{"id":"p","status":"ACTIVE"}],"totalCount":2}""";
        var result = await _client.SaleExtensions.GetLoyaltyPromotionsAsync();
        Assert.Equal(4, _handler.Requests.Distinct().Count());
        Assert.All(_handler.Requests, path => Assert.Contains("promotionType=", path));
        Assert.Equal(8, result.TotalCount);
        Assert.Contains(result.Promotions!, p => p.Type == "WHOLESALE_PRICE_LIST" && p.Status == "ACTIVE");
        await _client.SaleExtensions.GetLoyaltyPromotionsByTypeAsync("MULTIPACK", "A", 5, 10);
        Assert.Contains("promotionType=MULTIPACK&limit=5&offset=10&offer.id=A", _handler.Requests.Last());
    }

    [Fact]
    public async Task SmartReportUsesClassificationAndNumericalConditions()
    {
        _handler.Response = """
            {"classification":{"fulfilled":true,"lastChanged":"2026-01-02T00:00:00Z"},
             "conditions":[{"code":"x","value":2.5,"threshold":1,"required":true,"fulfilled":true}],"excludedDeliveryMethods":[{"id":"m"}]}
            """;
        var result = await _client.Account.GetSmartClassificationAsync("allegro-pl");
        Assert.True(result.Smart);
        Assert.Equal("2026-01-02T00:00:00Z", result.SmartSince);
        Assert.True(Assert.Single(result.Criteria!).Met);
        Assert.Equal(2.5m, result.Criteria![0].Value);
        Assert.Equal("m", Assert.Single(result.ExcludedDeliveryMethods!).Id);
    }

    [Fact]
    public async Task BidUsesStringMaximumAndSeparatesHighBidderFromSubmissionSuccess()
    {
        _handler.Response = """
            {"maxAmount":{"amount":"12.50","currency":"EUR"},"minimalPriceMet":false,"highBidder":false,
             "auction":{"currentPrice":{"amount":"13.00","currency":"EUR"}}}
            """;
        var result = await _client.Miscellaneous.PlaceBidAsync("A", new PlaceBidRequest { Amount = 12.50m, Currency = "EUR" });
        var max = _handler.Body.GetProperty("maxAmount");
        Assert.Equal("12.50", max.GetProperty("amount").GetString());
        Assert.Equal("EUR", max.GetProperty("currency").GetString());
        Assert.False(_handler.Body.TryGetProperty("amount", out _));
        Assert.True(result.Success);
        Assert.False(result.HighBidder);
        Assert.Equal("13.00", result.Auction!.CurrentPrice!.Amount);
    }

    [Fact]
    public async Task CompatibilitySuggestionsUseDottedKeysAndReadObjectItems()
    {
        _handler.Response = """
            {"type":"MANUAL","items":[{"type":"ID","id":"a","text":"Model A","additionalInfo":[{"value":"extra"}]},{"type":"TEXT","text":"B"}]}
            """;
        var result = await _client.Miscellaneous.GetCompatibilityListSuggestionsAsync(offerId: "a");
        Assert.Contains("offer.id=a", Assert.Single(_handler.Requests));
        Assert.Equal(new[] { "Model A", "B" }, result.Items);
        Assert.Equal("extra", result.ItemDetails![0].AdditionalInfo![0].Value);
        await _client.Miscellaneous.GetCompatibilityListSuggestionsAsync(productId: "b");
        Assert.Contains("product.id=b", _handler.Requests.Last());
        await _client.Miscellaneous.GetCompatibleProductsAsync("CAR", groupId: "c");
        Assert.Contains("group.id=c", _handler.Requests.Last());
    }

    [Fact]
    public async Task MissingProductTypeAndOutOfBoundsPaginationAreRejectedBeforeSending()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.Miscellaneous.GetCompatibleProductsAsync());
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Miscellaneous.GetCompatibleProductGroupsAsync(" "));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.Miscellaneous.GetCompatibleProductsAsync("CAR", limit: 201));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.Miscellaneous.SearchFundraisingCampaignsAsync("abc", 101));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.AllegroPrices.GetEligibleOffersAsync("c", 201));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.AllegroPrices.GetSubmittedOffersAsync("c", offset: -1));
        Assert.Empty(_handler.Requests);
        await _client.Miscellaneous.GetCompatibleProductGroupsAsync("CAR", limit: 200);
        Assert.Contains("type=CAR", Assert.Single(_handler.Requests));
    }

    [Fact]
    public async Task AllegroPricesSupportsSubstatusAndFinalPrice()
    {
        _handler.Response = """
            {"offers":[{"id":"a","discount":{"opportunity":true},"actualPriceReduction":{
              "sellerMaxDeclaredPercentage":"5","finalPriceForTheBuyer":{"amount":"4.75","currency":"PLN"}}}]}
            """;
        var result = await _client.AllegroPrices.QueryOffersAsync(new OfferStatusQueryRequestDto
        {
            Offer = new OfferStatusFilterDto { Substatus = "DISCOUNT_OPPORTUNITY" }
        });
        Assert.Equal("DISCOUNT_OPPORTUNITY", _handler.Body.GetProperty("offer").GetProperty("substatus").GetString());
        var offer = Assert.Single(result.Offers!);
        Assert.True(offer.Discount!.Opportunity);
        Assert.Equal("4.75", offer.ActualPriceReduction!.FinalPriceForTheBuyer!.Amount);
    }

    [Fact]
    public async Task BetaEndpointsUseTheirRequiredMediaType()
    {
        await _client.Miscellaneous.SearchFundraisingCampaignsAsync("charity");
        Assert.Equal("application/vnd.allegro.beta.v1+json", _handler.Accept);
        await _client.Miscellaneous.GetCpsConversionsAsync();
        Assert.Equal("application/vnd.allegro.beta.v1+json", _handler.Accept);
        await _client.Miscellaneous.GetCompatibleProductsAsync("CAR");
        Assert.Equal("application/vnd.allegro.public.v1+json", _handler.Accept);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ClassifiedExtraPackagesPreserveRepublishFlag(bool republish)
    {
        _handler.Response = string.Empty;
        await _client.Classifieds.AssignClassifiedPackagesAsync("offer", new Classifieds.ClassifiedPackages
        {
            BasePackage = new Classifieds.ClassifiedPackage { Id = "base" },
            ExtraPackages = [new Classifieds.ClassifiedPackage { Id = "extra", Republish = republish }]
        });
        Assert.False(_handler.Body.GetProperty("basePackage").TryGetProperty("republish", out _));
        Assert.Equal(republish, _handler.Body.GetProperty("extraPackages")[0].GetProperty("republish").GetBoolean());
    }

    [Fact]
    public async Task CurrentBidEscapesOfferIdAndReadsCurrentAndMaximumPrices()
    {
        _handler.Response = """
            {"maxAmount":{"amount":"42.30","currency":"PLN"},"highBidder":true,
             "auction":{"currentPrice":{"amount":"38.25","currency":"PLN"}}}
            """;
        var bid = await _client.Miscellaneous.GetBidAsync("A/B?#");

        Assert.Equal("GET /bidding/offers/A%2FB%3F%23/bid", Assert.Single(_handler.Requests));
        Assert.Equal(JsonValueKind.Undefined, _handler.Body.ValueKind);
        Assert.True(bid.HighBidder);
        Assert.Null(bid.MinimalPriceMet);
        Assert.Equal("42.30", bid.MaxAmount!.Amount);
        Assert.Equal("38.25", bid.Auction!.CurrentPrice!.Amount);
    }

    [Fact]
    public async Task MissingBidPropagatesNotFound()
    {
        _handler.StatusCode = HttpStatusCode.NotFound;
        _handler.Response = """{"errors":[{"code":"NOT_FOUND","message":"Bid not found"}]}""";
        await Assert.ThrowsAsync<AllegroNotFoundException>(() => _client.Miscellaneous.GetBidAsync("A"));
    }

    [Fact]
    public async Task AssignedTagsAreScopedToOneOfferAndPreserveHiddenFlag()
    {
        _handler.Response = """{"tags":[{"id":"T","name":"Sale","hidden":true}]}""";

        var tags = await _client.SaleExtensions.GetAssignedOfferTagsAsync("A/B?x=1");

        Assert.Equal("GET /sale/offers/A%2FB%3Fx%3D1/tags", Assert.Single(_handler.Requests));
        var tag = Assert.Single(tags.Tags!);
        Assert.Equal("T", tag.Id);
        Assert.Equal("Sale", tag.Name);
        Assert.True(tag.Hidden);
    }

    [Fact]
    public async Task AssignedBadgesSendMarketplaceWithoutUnrequestedFilters()
    {
        _handler.Response = """{"badges":[]}""";
        var page = await _client.Badges.GetBadgesAsync("allegro-pl");

        Assert.Equal("GET /sale/badges?marketplace.id=allegro-pl", Assert.Single(_handler.Requests));
        Assert.Empty(page.Badges);
    }

    [Fact]
    public async Task AssignedBadgesPreservePricesAndRejectionReasons()
    {
        _handler.Response = """
            {"badges":[
              {"offer":{"id":"a&b"},"campaign":{"id":"C","name":"Summer"},
               "publication":{"type":"UNTIL","to":"2026-03-15T12:00:00Z"},
               "prices":{"market":{"amount":"5.00","currency":"EUR"},"bargain":{"amount":"4.90","currency":"EUR"},
                         "subsidy":{"targetPrice":{"amount":"4.50","currency":"EUR"},"sellerPrice":{"amount":"4.70","currency":"EUR"}}},
               "campaignStock":{"quantity":12},"process":{"status":"ACTIVE","rejectionReasons":[]}},
              {"offer":{"id":"a&b"},"campaign":{"id":"D"},"publication":null,"process":{"status":"DECLINED",
               "rejectionReasons":[{"code":"BB1","messages":[{"text":"Price too high"}]}]}}
            ]}
            """;
        var page = await _client.Badges.GetBadgesAsync("allegro-sk", "a&b", offset: 10, limit: 1000);

        Assert.Equal("GET /sale/badges?marketplace.id=allegro-sk&offer.id=a%26b&offset=10&limit=1000", Assert.Single(_handler.Requests));
        var active = page.Badges[0];
        Assert.Equal("a&b", active.Offer.Id);
        Assert.Equal("Summer", active.Campaign.Name);
        Assert.Equal(15, active.Publication!.To!.Value.Day);
        Assert.Equal("5.00", active.Prices!.Market!.Amount);
        Assert.Equal("4.90", active.Prices.Bargain!.Amount);
        Assert.Equal("4.50", active.Prices.Subsidy!.TargetPrice!.Amount);
        Assert.Equal("4.70", active.Prices.Subsidy.SellerPrice!.Amount);
        Assert.Equal(12, active.CampaignStock!.Quantity);
        var declined = page.Badges[1];
        Assert.Equal("DECLINED", declined.Process.Status);
        Assert.Null(declined.Publication);
        var reason = Assert.Single(declined.Process.RejectionReasons!);
        Assert.Equal("BB1", reason.Code);
        Assert.Equal("Price too high", Assert.Single(reason.Messages!).Text);
    }

    private static SellerCreateRebateRequestDto Multipack() => new()
    {
        Benefits =
        [
            new SellerRebateBenefit
            {
                Specification = JsonSerializer.SerializeToElement(new
                {
                    type = "UNIT_PERCENTAGE_DISCOUNT",
                    configuration = new { percentage = 20 },
                    trigger = new { forEachQuantity = 2, discountedNumber = 1 }
                })
            }
        ],
        OfferCriteria = [new SellerRebateOfferCriterion { Type = "CONTAINS_OFFERS", Offers = [new OfferId { Id = "123" }] }]
    };

    [Fact]
    public async Task CreateLoyaltyPromotionPostsTheBenefitAndOfferCriteria()
    {
        _handler.StatusCode = HttpStatusCode.Created;
        _handler.Response = """
            {"id":"p","status":"ACTIVE","createdAt":"2026-03-15T12:00:00Z","benefits":[
              {"specification":{"type":"UNIT_PERCENTAGE_DISCOUNT","configuration":{"percentage":20},
               "trigger":{"forEachQuantity":2,"discountedNumber":1}}}],
             "offerCriteria":[{"type":"CONTAINS_OFFERS","offers":[{"id":"123"}]}]}
            """;

        var promotion = await _client.SaleExtensions.CreateLoyaltyPromotionAsync(Multipack());

        Assert.Equal("POST /sale/loyalty/promotions", Assert.Single(_handler.Requests));
        var spec = _handler.Body.GetProperty("benefits")[0].GetProperty("specification");
        Assert.Equal("UNIT_PERCENTAGE_DISCOUNT", spec.GetProperty("type").GetString());
        Assert.Equal(20, spec.GetProperty("configuration").GetProperty("percentage").GetInt32());
        Assert.Equal("123", _handler.Body.GetProperty("offerCriteria")[0].GetProperty("offers")[0].GetProperty("id").GetString());
        Assert.Equal("p", promotion.Id);
        Assert.Equal("ACTIVE", promotion.Status);
        Assert.Equal("CONTAINS_OFFERS", Assert.Single(promotion.OfferCriteria!).Type);
        Assert.Equal(2, Assert.Single(promotion.Benefits!).Specification!.Value.GetProperty("trigger").GetProperty("forEachQuantity").GetInt32());
    }

    [Fact]
    public async Task InvalidSaleRequestsAreRejectedBeforeSending()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Badges.GetBadgesAsync(" "));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.Badges.GetBadgesAsync("allegro-pl", offset: -1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.Badges.GetBadgesAsync("allegro-pl", limit: 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.Badges.GetBadgesAsync("allegro-pl", limit: 1001));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Miscellaneous.GetBidAsync(".."));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SaleExtensions.GetAssignedOfferTagsAsync(""));
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.SaleExtensions.CreateLoyaltyPromotionAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SaleExtensions.CreateLoyaltyPromotionAsync(Multipack() with { Benefits = [] }));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SaleExtensions.CreateLoyaltyPromotionAsync(Multipack() with { OfferCriteria = null }));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task CancelledSaleRequestsNeverReachTheServer()
    {
        var token = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.Badges.GetBadgesAsync("allegro-pl", cancellationToken: token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.Miscellaneous.GetBidAsync("123", token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.SaleExtensions.GetAssignedOfferTagsAsync("123", token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.SaleExtensions.CreateLoyaltyPromotionAsync(Multipack(), token));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task CampaignStockRoundTrips()
    {
        _handler.Response = """{"campaignStock":{"quantity":5}}""";
        var result = await _client.Badges.CreateBadgeApplicationAsync(new BadgeApplicationRequest
        {
            DeclaredStock = new BadgeStock(5)
        });
        Assert.Equal(5, _handler.Body.GetProperty("declaredStock").GetProperty("quantity").GetDecimal());
        Assert.Equal(5, result.CampaignStock!.Quantity);
    }
}
