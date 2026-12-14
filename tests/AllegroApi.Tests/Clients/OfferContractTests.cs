using System.Globalization;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Models.BatchOperations;

namespace AllegroApi.Tests.Clients;

public sealed class OfferContractTests : IDisposable
{
    private readonly Capture _capture = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public OfferContractTests()
    {
        _http = new HttpClient(_capture);
        _api = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test", AcceptLanguage = "en-US" });
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
    }

    private sealed class Capture : HttpMessageHandler
    {
        public string Response = "{}";
        public Uri? Location;
        public Uri? Url;
        public HttpMethod? Method;
        public string? Language;
        public string? Accept;
        public string? ContentType;
        public byte[]? Body;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Url = request.RequestUri;
            Method = request.Method;
            Language = request.Headers.AcceptLanguage.Single().Value;
            Accept = request.Headers.Accept.Single().MediaType;
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            Body = request.Content == null ? null : await request.Content.ReadAsByteArrayAsync(token);
            return new HttpResponseMessage { Content = new StringContent(Response), Headers = { Location = Location } };
        }
    }

    [Fact]
    public async Task OfferSearch_PreservesRepeatedFiltersAndDecimalPoint()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pl-PL");
            await _api.Offers.SearchOffersAsync(new()
            {
                OfferIds = ["123", "456"], PublicationStatus = ["ACTIVE", "ENDED"],
                ExternalIds = ["foo+bar", "a&b"], MinPrice = 19.95m, IsFulfillment = false
            });
            var query = _capture.Url!.Query;
            Assert.Contains("offer.id=123&offer.id=456", query);
            Assert.Contains("publication.status=ACTIVE&publication.status=ENDED", query);
            Assert.Contains("external.id=foo%2Bbar&external.id=a%26b", query);
            Assert.Contains("sellingMode.price.amount.gte=19.95", query);
            Assert.Contains("isFulfillment=false", query);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task PartialOffer_ReadsNestedPriceAndScopesLanguageToOneRequest()
    {
        _capture.Response = """{"sellingMode":{"price":{"amount":"9.99","currency":"PLN"}}}""";
        var parts = await _api.Offers.GetPartialProductOfferAsync("123", ["stock", "price"], "pl-PL");
        Assert.Equal("?include=stock&include=price", _capture.Url!.Query);
        Assert.Equal("pl-PL", _capture.Language);
        Assert.Equal("9.99", parts.Price?.Amount);

        _capture.Response = """{"offer":{"id":"123"},"operation":{"id":"2","status":"IN_PROGRESS"}}""";
        var status = await _api.Offers.GetProductOfferProcessingStatusAsync("123", "2");
        Assert.Equal("en-US", _capture.Language);
        Assert.Equal("123", status.Offer?.Id);
        Assert.Equal("IN_PROGRESS", status.Status);
    }

    [Fact]
    public async Task ProductOffer_RoundTripsSafetyDataTaxSettingsAndNumericRanges()
    {
        _capture.Response = """
            {
              "id":"123", "name":"Test", "stock":{"available":2},
              "productSet":[{"product":{"id":"foo"},"safetyInformation":{"type":"TEXT","description":"Details"}}],
              "taxSettings":{"rates":[{"rate":"23.00","countryCode":"PL"}]},
              "parameters":[{"id":"7","rangeValue":{"from":"1.75","to":"2.00"}}]
            }
            """;
        var offer = await _api.Offers.CreateProductOfferAsync(new()
        {
            Name = "Test",
            ProductSet = [new()
            {
                Product = new() { IdType = "GTIN", Id = "5901234123457" },
                SafetyInformation = new("TEXT", "Details"),
                MarketedBeforeGpsrObligation = false
            }],
            Parameters = [new() { Id = "7", RangeValue = new() { From = 1.75m, To = 2m } }]
        });
        using var request = JsonDocument.Parse(_capture.Body!);
        var item = request.RootElement.GetProperty("productSet")[0];
        Assert.Equal("GTIN", item.GetProperty("product").GetProperty("idType").GetString());
        Assert.False(item.GetProperty("marketedBeforeGPSRObligation").GetBoolean());
        Assert.Equal("1.75", request.RootElement.GetProperty("parameters")[0].GetProperty("rangeValue").GetProperty("from").GetString());
        Assert.Equal(1.75m, Assert.Single(offer.Parameters!).RangeValue?.From);
        Assert.Equal("Details", Assert.Single(offer.ProductSet!).SafetyInformation?.Description);
        Assert.Equal(2, offer.Stock?.Available);
        Assert.Equal("23.00", Assert.Single(offer.TaxSettings!.Rates!).Rate);
    }

    [Fact]
    public async Task CategoryQueries_PreserveAllTypesAndCountries()
    {
        await _api.Categories.GetCategoryEventsAsync(types: ["CATEGORY_CREATED", "CATEGORY_RENAMED"]);
        Assert.Equal("?type=CATEGORY_CREATED&type=CATEGORY_RENAMED", _capture.Url!.Query);
        await _api.Categories.GetTaxSettingsForCategoryAsync("123", ["PL", "CZ"]);
        Assert.Equal("?category.id=123&countryCode=PL&countryCode=CZ", _capture.Url.Query);
    }

    [Fact]
    public async Task ProductSearch_UsesGtinModeAndCursor()
    {
        _capture.Response = """{"products":[],"nextPage":{"id":"next"}}""";
        var page = await _api.Products.SearchProductsAsync(new() { Ean = "5901234123457", PageId = "a+b" });
        Assert.Contains("phrase=5901234123457", _capture.Url!.Query);
        Assert.Contains("mode=GTIN", _capture.Url.Query);
        Assert.Contains("page.id=a%2Bb", _capture.Url.Query);
        Assert.Equal("next", page.NextPage?.Id);
    }

    [Fact]
    public async Task MatchingCategories_ParsesHierarchy()
    {
        _capture.Response = """{"matchingCategories":[{"id":"13","parent":{"id":"7"}}]}""";
        var result = await _api.Products.GetMatchingCategoriesAsync("headphones");
        Assert.Equal("7", Assert.Single(result.Categories!).Parent?.Id);
    }

    [Fact]
    public async Task ProductChangeProposal_UsesAcceptLanguageHeader()
    {
        await _api.Products.ProposeProductChangesAsync("123", new(), "pl-PL");
        Assert.Equal("pl-PL", _capture.Language);
        Assert.Empty(_capture.Url!.Query);
    }

    [Fact]
    public async Task Listing_PreservesAllSellerIdentifiers()
    {
        await _api.Listing.GetListingAsync(new() { SellerIds = ["1", "2"], SellerLogins = ["a", "b"] });
        Assert.Contains("seller.id=1&seller.id=2", _capture.Url!.Query);
        Assert.Contains("seller.login=a&seller.login=b", _capture.Url.Query);
    }

    [Fact]
    public async Task Attachment_UsesOneTimeUploadLocationAndPreservesBinaryContent()
    {
        _capture.Response = """{"id":"123"}""";
        _capture.Location = new Uri("https://upload.allegro.pl/sale/offer-attachments/123?ticket=ab%2Bcd");
        var attachment = await _api.AdvancedOffers.CreateStandaloneAttachmentAsync(new());
        Assert.Equal(_capture.Location.AbsoluteUri, attachment.UploadUrl);
        byte[] bytes = [0, 10, 255, 24];
        await _api.AdvancedOffers.UploadOfferAttachmentAsync(attachment.UploadUrl!, bytes, "application/pdf");
        Assert.Equal(_capture.Location, _capture.Url);
        Assert.Equal("application/pdf", _capture.ContentType);
        Assert.Equal(bytes, _capture.Body);
    }

    [Theory]
    [InlineData("https://upload.allegro.pl.example.com/file")]
    [InlineData("https://user@upload.allegro.pl/file")]
    [InlineData("http://upload.allegro.pl/file")]
    public async Task Attachment_RejectsUntrustedLocationsBeforeSending(string url)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _api.AdvancedOffers.UploadOfferAttachmentAsync(url, [1], "application/pdf"));
        Assert.Null(_capture.Url);
    }

    [Fact]
    public async Task BulkCreate_UsesBetaWhileStatusUsesPublic()
    {
        await _api.BatchOperations.CreateOfferBulkModificationCommandAsync(new() { CommandId = "abc" });
        Assert.Equal("application/vnd.allegro.beta.v1+json", _capture.Accept);
        Assert.Equal(_capture.Accept, _capture.ContentType);
        await _api.BatchOperations.GetOfferBulkModificationCommandStatusAsync("abc");
        Assert.Equal("application/vnd.allegro.public.v1+json", _capture.Accept);
    }

    [Fact]
    public async Task PriceCommand_MapsLegacyUniformPricesAndReadsTaskCounts()
    {
        _capture.Response = """{"taskCount":{"total":2,"success":1,"failed":1}}""";
        var price = new PriceDto { Amount = 12.35m, Currency = "PLN" };
        var report = await _api.BatchOperations.ChangePricesAsync("abc", new()
        {
            Offers = [new() { Id = "123", BuyNowPrice = price }, new() { Id = "456", BuyNowPrice = price }]
        });
        using var body = JsonDocument.Parse(_capture.Body!);
        var root = body.RootElement;
        Assert.False(root.TryGetProperty("offers", out _));
        Assert.Equal("FIXED_PRICE", root.GetProperty("modification").GetProperty("type").GetString());
        Assert.Equal("12.35", root.GetProperty("modification").GetProperty("price").GetProperty("amount").GetString());
        Assert.Equal("456", root.GetProperty("offerCriteria")[0].GetProperty("offers")[1].GetProperty("id").GetString());
        Assert.Equal(2, report.Total);
        Assert.Equal(1, report.Failed);
        Assert.Equal(1, report.Success);
    }

    [Fact]
    public async Task QuantityCommand_ZeroIsValidAndMixedChangesAreRejected()
    {
        var first = new OfferQuantityDto { Id = "123", Stock = new() { Available = 0 } };
        var second = new OfferQuantityDto { Id = "456", Stock = new() { Available = 1 } };
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _api.BatchOperations.ChangeQuantitiesAsync("abc", new() { Offers = [first, second] }));
        Assert.Null(_capture.Url);

        await _api.BatchOperations.ChangeQuantitiesAsync("abc", new() { Offers = [first] });
        using var body = JsonDocument.Parse(_capture.Body!);
        var modification = body.RootElement.GetProperty("modification");
        Assert.Equal("FIXED", modification.GetProperty("changeType").GetString());
        Assert.Equal(0, modification.GetProperty("value").GetInt32());
    }

    [Fact]
    public async Task Publication_UsesScheduledForAndParsesNestedTaskOffers()
    {
        var date = new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        _capture.Response = """{"taskCount":{"total":1}}""";
        var report = await _api.Offers.ChangePublicationStatusAsync("abc", new()
        {
            Publication = new() { Action = "ACTIVATE", ScheduledAt = date }
        });
        using var body = JsonDocument.Parse(_capture.Body!);
        Assert.Equal(date, body.RootElement.GetProperty("publication").GetProperty("scheduledFor").GetDateTime());
        Assert.Equal(1, report.Summary?.Total);
        _capture.Response = """{"tasks":[{"offer":{"id":"123"},"status":"SUCCESS"}]}""";
        var tasks = await _api.Offers.GetPublicationTasksAsync("abc");
        Assert.Equal("123", Assert.Single(tasks.Tasks).OfferId);
    }

    [Fact]
    public async Task ProductOffer_ParsesIsoDurationAndEndingDate()
    {
        _capture.Response = """
            {
              "publication":{"duration":"PT24H","endingAt":"2031-01-04T11:01:59Z","endedBy":"USER"},
              "warnings":[{"code":"UnknownJSONProperty","message":"Unknown field"}]
            }
            """;
        var offer = await _api.Offers.GetProductOfferAsync("123");
        Assert.Equal("PT24H", offer.Publication?.Duration);
        Assert.Equal(new DateTime(2031, 1, 4, 11, 1, 59, DateTimeKind.Utc), offer.Publication?.EndingAt);
        Assert.Equal("UnknownJSONProperty", Assert.Single(offer.Warnings!).Code);
    }

    [Fact]
    public async Task OfferTranslations_KeepOriginsSectionsAndPerProductSafetyText()
    {
        _capture.Response = """
            {"translations":[{
              "language":"en-US",
              "title":{"translation":"Shoes","type":"MANUAL"},
              "description":{"translation":{"sections":[{"items":[
                {"type":"TEXT","content":"<p>First</p>"},
                {"type":"IMAGE","url":"https://example.com/image.jpg"}
              ]},{"items":[{"type":"TEXT","content":"<p>Second</p>"}]}]},"type":"AUTO"},
              "safetyInformation":{"products":[
                {"id":"a","translation":"Text A","type":"BASE"},
                {"id":"b","translation":"Text B","type":"MANUAL"}
              ]}
            }]}
            """;
        var response = await _api.Offers.GetOfferTranslationsAsync("123", "en-US");
        Assert.Equal("?language=en-US", _capture.Url!.Query);
        var translation = Assert.Single(response.Translations);
        Assert.Equal("Shoes", translation.Title);
        Assert.Equal("MANUAL", translation.TitleDetails?.Type);
        Assert.Equal("<p>First</p>\n<p>Second</p>", translation.Description);
        Assert.Equal("AUTO", translation.DescriptionDetails?.Type);
        Assert.Equal("https://example.com/image.jpg", translation.DescriptionDetails?.Translation?.Sections[0].Items[1].Url);
        Assert.Equal("Text A\nText B", translation.SafetyInformation);
        Assert.Equal("b", translation.SafetyInformationDetails?.Products[1].Id);
        Assert.Equal("BASE", translation.SafetyInformationDetails?.Products[0].Type);
    }

    [Fact]
    public async Task OfferTranslations_AcceptLegacyStringFields()
    {
        _capture.Response = """
            {"translations":[{"title":"Shoes","description":"Example","safetyInformation":"Safety"}]}
            """;
        var translation = Assert.Single((await _api.Offers.GetOfferTranslationsAsync("123")).Translations);
        Assert.Equal("Shoes", translation.Title);
        Assert.Equal("Example", translation.Description);
        Assert.Equal("Safety", translation.SafetyInformation);
    }

    [Fact]
    public async Task OfferTranslationPatch_WrapsManualContentAndHandlesEmptySuccess()
    {
        _capture.Response = "";
        await _api.Offers.UpdateOfferTranslationAsync("123", "en-US", new()
        {
            Title = "Shoes",
            Description = "<p>Example</p>",
            SafetyInformation = [new() { ProductId = "abc", Value = "Safety advice" }]
        });
        Assert.Equal(HttpMethod.Patch, _capture.Method);
        Assert.Equal("/sale/offers/123/translations/en-US", _capture.Url!.PathAndQuery);
        using var request = JsonDocument.Parse(_capture.Body!);
        var root = request.RootElement;
        Assert.Equal("Shoes", root.GetProperty("title").GetProperty("translation").GetString());
        var item = root.GetProperty("description").GetProperty("translation").GetProperty("sections")[0].GetProperty("items")[0];
        Assert.Equal("TEXT", item.GetProperty("type").GetString());
        Assert.Equal("<p>Example</p>", item.GetProperty("content").GetString());
        var product = root.GetProperty("safetyInformation").GetProperty("products")[0];
        Assert.Equal("abc", product.GetProperty("id").GetString());
        Assert.Equal("Safety advice", product.GetProperty("translation").GetString());
        Assert.False(product.TryGetProperty("type", out _));
    }

    [Fact]
    public async Task OfferTranslationPatch_RequiresAnElementAndOmitsUnchangedFields()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _api.Offers.UpdateOfferTranslationAsync("123", "en-US", new()));
        Assert.Null(_capture.Url);
        await _api.Offers.UpdateOfferTranslationAsync("123", "en-US", new() { Title = "Only title" });
        using var request = JsonDocument.Parse(_capture.Body!);
        Assert.Equal("title", Assert.Single(request.RootElement.EnumerateObject()).Name);
    }
}
