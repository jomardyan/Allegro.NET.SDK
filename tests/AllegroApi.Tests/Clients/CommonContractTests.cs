using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using AllegroApi.Configuration;
using AllegroApi.Models.Account;
using AllegroApi.Models.Common;
using AllegroApi.Models.ResponsiblePersons;

namespace AllegroApi.Tests.Clients;

public class CommonContractTests : IDisposable
{
    private readonly Handler _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public CommonContractTests()
    {
        _http = new HttpClient(_handler);
        _api = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test", MaxRetryAttempts = 0 });
    }

    private sealed class Handler : HttpMessageHandler
    {
        public Queue<(HttpMethod Verb, string Path, string Response, Action<JsonElement>? Check)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var expected = Requests.Dequeue();
            Assert.Equal(expected.Verb, request.Method);
            Assert.Equal(expected.Path, request.RequestUri!.PathAndQuery);
            if (expected.Check != null)
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                expected.Check(body.RootElement);
            }
            return string.IsNullOrEmpty(expected.Response)
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(expected.Response) };
        }
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
        Assert.Empty(_handler.Requests);
    }

    [Theory]
    [InlineData("pl-PL")]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    [InlineData("ar-EG")]
    public void Money_UsesInvariantDecimalAndOnlySendsWireFields(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var amount = new Money { Amount = "-1234.56", Currency = "PLN" };
            Assert.Equal(-1234.56m, amount.AmountValue);
            Assert.Equal(0m, new Money { Amount = "1,23" }.AmountValue);
            var json = JsonSerializer.SerializeToElement(amount, JsonSerializerOptions.Web);
            Assert.Equal("-1234.56", json.GetProperty("amount").GetString());
            Assert.Equal("PLN", json.GetProperty("currency").GetString());
            Assert.False(json.TryGetProperty("amountValue", out _));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task Contacts_ReadAllAddressesAndWriteLegacyValuesAsArrays()
    {
        const string contact = """
            {"id":"3","name":"sales","emails":[{"address":"a@example.org"},{"address":"b@example.org"}],
             "phones":[{"number":"+48111111111"}]}
            """;
        const string path = "/sale/offer-contacts";
        _handler.Requests.Enqueue((HttpMethod.Get, path, """{"contacts":[""" + contact + "]}", null));
        _handler.Requests.Enqueue((HttpMethod.Get, path + "/3", contact, null));
        static void Validate(JsonElement body)
        {
            Assert.Equal("a@example.org", body.GetProperty("emails")[0].GetProperty("address").GetString());
            Assert.Equal("+48111111111", body.GetProperty("phones")[0].GetProperty("number").GetString());
            Assert.False(body.TryGetProperty("email", out _));
            Assert.False(body.TryGetProperty("phoneNumber", out _));
        }
        _handler.Requests.Enqueue((HttpMethod.Post, path, contact, Validate));
        _handler.Requests.Enqueue((HttpMethod.Put, path + "/3", contact, Validate));
        var entry = Assert.Single((await _api.Contacts.GetContactsAsync()).Contacts!);
        Assert.Equal("b@example.org", entry.Emails![1].Address);
        var detail = await _api.Contacts.GetContactAsync(entry.Id!);
        Assert.Equal("a@example.org", detail.Email);
        Assert.Equal("+48111111111", detail.PhoneNumber);
        var request = new ContactRequest { Name = detail.Name, Email = detail.Email, PhoneNumber = detail.PhoneNumber };
        var created = await _api.Contacts.CreateContactAsync(request);
        await _api.Contacts.UpdateContactAsync(created.Id!, request);
    }

    [Fact]
    public async Task SizeTables_SendTemplateOnlyOnCreateAndPreserveMutableCells()
    {
        const string table = """
            {"name":"Shirts","template":{"id":"shirt"},"id":"12","headers":[{"name":"Size"}],"values":[{"cells":["S"]}]}
            """;
        const string path = "/sale/size-tables";
        _handler.Requests.Enqueue((HttpMethod.Get, path, """{"tables":[""" + table + "]}", null));
        _handler.Requests.Enqueue((HttpMethod.Get, path + "/12", table, null));
        _handler.Requests.Enqueue((HttpMethod.Post, path, table, body =>
        {
            Assert.Equal("shirt", body.GetProperty("template").GetProperty("id").GetString());
            Assert.Equal("Size", body.GetProperty("headers")[0].GetProperty("name").GetString());
            Assert.Equal("S", body.GetProperty("values")[0].GetProperty("cells")[0].GetString());
            Assert.False(body.TryGetProperty("rows", out _));
        }));
        _handler.Requests.Enqueue((HttpMethod.Put, path + "/12", table, body =>
        {
            Assert.False(body.TryGetProperty("template", out _));
            Assert.False(body.TryGetProperty("templateId", out _));
            Assert.Equal("M", body.GetProperty("values")[1].GetProperty("cells")[0].GetString());
        }));
        var id = Assert.Single((await _api.SizeTables.GetSizeTablesAsync()).Tables!).Id!;
        var detail = await _api.SizeTables.GetSizeTableAsync(id);
        Assert.Equal("shirt", detail.TemplateId);
        Assert.Equal("S", detail.Rows![0].Cells![0].Value);
        var request = new SizeTablePutRequest
        {
            Name = detail.Name, TemplateId = detail.TemplateId, Headers = detail.Headers, Rows = detail.Rows
        };
        var created = await _api.SizeTables.CreateSizeTableAsync(request);
        request.Values!.Add(new SizeTableCells { Cells = ["M"] });
        await _api.SizeTables.UpdateSizeTableAsync(created.Id!, request);
        Assert.Equal("shirt", request.TemplateId);
    }

    [Fact]
    public async Task AdditionalEmails_UseHyphenatedEnvelopeAndEscapeEachIdentifierOnce()
    {
        const string email = """{"id":"a/b ?#%","email":"a+b@example.org","createdAt":"2026-03-19T13:02:32Z"}""";
        const string path = "/account/additional-emails";
        const string individual = path + "/a%2Fb%20%3F%23%25";
        _handler.Requests.Enqueue((HttpMethod.Get, path, """{"additional-emails":[""" + email + "]}", null));
        _handler.Requests.Enqueue((HttpMethod.Get, individual, email, null));
        _handler.Requests.Enqueue((HttpMethod.Post, path, email,
            body => Assert.Equal("a+b@example.org", body.GetProperty("email").GetString())));
        _handler.Requests.Enqueue((HttpMethod.Delete, individual, "", null));
        var entry = Assert.Single((await _api.AdditionalEmails.GetAdditionalEmailsAsync()).Emails!);
        var result = await _api.AdditionalEmails.GetAdditionalEmailAsync(entry.Id!);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAt!.Value.Kind);
        var added = await _api.AdditionalEmails.AddAdditionalEmailAsync(new AdditionalEmailRequest { Email = result.Email });
        await _api.AdditionalEmails.DeleteAdditionalEmailAsync(added.Id!);
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(" ")]
    [InlineData("")]
    public async Task InvalidResourceSegments_AreRejectedBeforeSending(string id)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _api.Contacts.GetContactAsync(id));
        await Assert.ThrowsAsync<ArgumentException>(() => _api.AdditionalEmails.DeleteAdditionalEmailAsync(id));
    }

    [Fact]
    public async Task MarketplaceAndGpsrContracts_ReadNestedDetailsAndPageResults()
    {
        _handler.Requests.Enqueue((HttpMethod.Get, "/marketplaces", """
            {"marketplaces":[{"id":"allegro-pl","currencies":{"base":{"code":"PLN"}},
            "languages":{"offerCreation":[{"code":"pl-PL"}]},"shippingCountries":[{"code":"PL"}]}]}
            """, null));
        _handler.Requests.Enqueue((HttpMethod.Get, "/sale/responsible-persons?offset=2&limit=1", """
            {"responsiblePersons":[{"id":"4","personalData":{"name":"Alice","contact":{"formUrl":"https://example.org"}}}],
            "count":1,"totalCount":4}
            """, null));
        _handler.Requests.Enqueue((HttpMethod.Get, "/sale/responsible-producers?offset=0&limit=1", """
            {"responsibleProducers":[{"id":"5","producerData":{"tradeName":"Example","address":{"postalCode":"00-001"}}}],
            "count":1,"totalCount":1}
            """, null));
        _handler.Requests.Enqueue((HttpMethod.Put, "/sale/responsible-persons/4", """{"id":"4"}""",
            body => Assert.Equal("Alice", body.GetProperty("personalData").GetProperty("name").GetString())));
        _handler.Requests.Enqueue((HttpMethod.Delete, "/sale/responsible-producers/5", "", null));
        var market = Assert.Single((await _api.Marketplaces.GetAllMarketplacesAsync()).Marketplaces);
        Assert.Equal("PLN", market.Currencies!.Base!.Code);
        Assert.Equal("pl-PL", Assert.Single(market.Languages!.OfferCreation).Code);
        Assert.Equal("PL", Assert.Single(market.ShippingCountries).Code);
        var persons = await _api.ResponsiblePersons.GetResponsiblePersonsAsync(2, 1);
        Assert.Equal(4, persons.TotalCount);
        var person = Assert.Single(persons.ResponsiblePersons!);
        Assert.Equal("https://example.org", person.PersonalData!.Contact!.FormUrl);
        var producers = await _api.ResponsibleProducers.GetResponsibleProducersAsync(limit: 1);
        var producer = Assert.Single(producers.ResponsibleProducers!);
        Assert.Equal("00-001", producer.ProducerData!.Address!.PostalCode);
        await _api.ResponsiblePersons.UpdateResponsiblePersonAsync(person.Id!,
            new UpdateResponsiblePersonRequest { Id = person.Id, PersonalData = person.PersonalData });
        await _api.ResponsibleProducers.DeleteResponsibleProducerAsync(producer.Id!);
    }

    [Fact]
    public void PublicModels_HaveValidCaseInsensitiveJsonContracts()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        options.MakeReadOnly(populateMissingResolver: true);
        var types = typeof(AllegroApiClient).Assembly.ExportedTypes.Where(type =>
            type.Namespace?.StartsWith("AllegroApi.Models.", StringComparison.Ordinal) == true &&
            type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters);
        var failures = new List<string>();
        foreach (var type in types)
        {
            try
            {
                // Force constructor binding, naming collision checks and custom converter initialization.
                options.GetTypeInfo(type);
                JsonSerializer.Deserialize("{}", type, options);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
            {
                failures.Add($"{type.FullName} - {ex.Message}");
            }
            catch (JsonException)
            {
                // A model can legitimately require fields not supplied by an empty object.
            }
        }
        Assert.Empty(failures);
    }
}
