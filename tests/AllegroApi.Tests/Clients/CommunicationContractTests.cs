using System.Net;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Models.AfterSales;
using AllegroApi.Models.Disputes;
using AllegroApi.Models.Messaging;
using AllegroApi.Models.PostPurchaseIssues;

namespace AllegroApi.Tests.Clients;

public class CommunicationContractTests : IDisposable
{
    private const string Beta = "application/vnd.allegro.beta.v1+json";
    private const string Public = "application/vnd.allegro.public.v1+json";
    private readonly Recorder _handler = new();
    private readonly HttpClient _http;
    private readonly AllegroApiClient _api;

    public CommunicationContractTests()
    {
        _http = new HttpClient(_handler);
        _api = new AllegroApiClient(_http, new AllegroApiOptions { AccessToken = "test-token", MaxRetryAttempts = 0 });
    }

    public void Dispose()
    {
        _api.Dispose();
        _http.Dispose();
    }

    private sealed class Recorder : HttpMessageHandler
    {
        public HttpResponseMessage Response { get; set; } = null!;
        public HttpMethod Method { get; private set; } = null!;
        public Uri Uri { get; private set; } = null!;
        public string? Accept { get; private set; }
        public string? ContentType { get; private set; }
        public byte[]? Body { get; private set; }
        public JsonElement Payload => JsonSerializer.Deserialize<JsonElement>(Body!);

        public void Json(string json, string? location = null)
        {
            Response = new HttpResponseMessage { Content = new StringContent(json) };
            if (location != null)
                Response.Headers.Location = new Uri(location);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Method = request.Method;
            Uri = request.RequestUri!;
            Accept = request.Headers.Accept.Single().MediaType;
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            Body = request.Content == null ? null : await request.Content.ReadAsByteArrayAsync(token);
            return Response;
        }
    }

    [Theory]
    [InlineData(true, Beta)]
    [InlineData(false, Public)]
    public async Task ThreadReply_UsesAttachmentObjectsAndNestedThread(bool beta, string mediaType)
    {
        _handler.Json("""{"thread":{"id":"t"},"author":{"login":"buyer","isInterlocutor":true}}""");
        var request = new SendMessageRequest { Text = "Hello", AttachmentIds = ["a", "b"] };
        var result = beta
            ? await _api.Messaging.Beta.SendMessageAsync("t/1", request)
            : await _api.Messaging.SendMessageAsync("t/1", request);

        Assert.Equal("/messaging/threads/t%2F1/messages", _handler.Uri.AbsolutePath);
        Assert.Equal(HttpMethod.Post, _handler.Method);
        Assert.Equal(mediaType, _handler.Accept);
        Assert.Equal(mediaType, _handler.ContentType);
        Assert.False(_handler.Payload.TryGetProperty("attachmentIds", out _));
        Assert.Equal("b", _handler.Payload.GetProperty("attachments")[1].GetProperty("id").GetString());
        Assert.Equal("t", result.ThreadId);
        Assert.True(result.Author!.IsInterlocutor);
    }

    [Fact]
    public async Task PublicThreads_MapsPaginationAndReadState()
    {
        _handler.Json("""{"threads":[{"id":"t","read":false,"interlocutor":{"avatarUrl":"avatar"}}],"offset":5,"limit":1}""");
        var page = await _api.Messaging.GetThreadsAsync(1, 5);
        Assert.Equal(5, page.Offset);
        Assert.Equal(1, page.Limit);
        Assert.Equal(1, page.Count);
        var thread = Assert.Single(page.Threads!);
        Assert.True(thread.Unread);
        Assert.Equal("avatar", thread.Interlocutor!.AvatarUrl);
    }

    [Fact]
    public async Task Disputes_UseIssuesWithAllDisputeStatusesAndMapNestedFields()
    {
        _handler.Json("""
            {"issues":[{"type":"DISPUTE","id":"d","checkoutForm":{"id":"o"},"currentState":{"status":"DISPUTE_ONGOING"},
            "buyer":{"login":"buyer"},"subject":"Missing","openedDate":"2025-01-01T00:00:00Z"}]}
            """);
        var page = await _api.Disputes.GetDisputesAsync(4, 2);
        Assert.Equal(Beta, _handler.Accept);
        Assert.Equal("/sale/issues?limit=4&offset=2&status=DISPUTE_ONGOING&status=DISPUTE_CLOSED&status=DISPUTE_UNRESOLVED",
            _handler.Uri.PathAndQuery);
        Assert.Equal(1, page.Count);
        var dispute = Assert.Single(page.Disputes!);
        Assert.Equal("DISPUTE_ONGOING", dispute.Status);
        Assert.Equal("o", dispute.CheckoutFormId);
        Assert.Equal("buyer", dispute.Buyer!.Login);
        Assert.Equal("Missing", dispute.Reason);
        Assert.Equal(2025, dispute.CreatedAt!.Value.Year);
    }

    [Fact]
    public async Task Chat_MapsMessagesAndPreservesLegacyEventsAndDisputeView()
    {
        const string chat = """
            {"chat":[{"id":"m","text":"Hello","author":{"login":"buyer","role":"BUYER"},
            "attachments":[{"fileName":"photo.jpg","url":"file"}]}]}
            """;
        _handler.Json(chat);
        var result = await _api.PostPurchaseIssues.GetIssueChatAsync("d");
        Assert.Equal("Hello", Assert.Single(result.Chat!).Text);
        Assert.Equal("m", Assert.Single(result.Events!).Message!.Id);

        _handler.Json(chat);
        var messages = await _api.Disputes.GetDisputeMessagesAsync("d");
        Assert.Equal("/sale/issues/d/chat?limit=100", _handler.Uri.PathAndQuery);
        var message = Assert.Single(messages.Messages!);
        Assert.Equal("BUYER", message.Author!.Role);
        Assert.Equal("photo.jpg", Assert.Single(message.Attachments!).FileName);
    }

    [Fact]
    public async Task DisputeReply_UsesRegularMessageAndAttachments()
    {
        _handler.Json("""{"id":"m","text":"Attached"}""");
        var result = await _api.Disputes.SendDisputeMessageAsync("d", new SendDisputeMessageRequest
        {
            Text = "Attached", Attachments = [new IssueAttachmentId { Id = "a", UploadUrl = "private" }]
        });
        Assert.Equal("/sale/issues/d/message", _handler.Uri.AbsolutePath);
        Assert.Equal("REGULAR", _handler.Payload.GetProperty("type").GetString());
        var attachment = _handler.Payload.GetProperty("attachments")[0];
        Assert.Equal("a", attachment.GetProperty("id").GetString());
        Assert.False(attachment.TryGetProperty("uploadUrl", out _));
        Assert.Equal("m", result.Id);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(null)]
    [InlineData(5_242_881L)]
    public async Task MessagingDeclaration_RejectsInvalidSizes(long? size)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _api.Messaging.CreateAttachmentDeclarationAsync(
            new NewAttachmentDeclaration { Filename = "photo.jpg", Size = size }));
    }

    [Fact]
    public async Task MessagingDeclaration_AcceptsMaximumSizeAndUsesLowercaseFilename()
    {
        _handler.Json("""{"id":"a"}""");
        await _api.Messaging.CreateAttachmentDeclarationAsync(
            new NewAttachmentDeclaration { Filename = "photo.jpg", Size = 5_242_880 });
        Assert.Equal("/messaging/message-attachments", _handler.Uri.AbsolutePath);
        Assert.Equal("photo.jpg", _handler.Payload.GetProperty("filename").GetString());
        Assert.Equal(5_242_880, _handler.Payload.GetProperty("size").GetInt64());
    }

    [Fact]
    public async Task IssueUpload_DeclaresByteSizeAndFollowsLocation()
    {
        const string upload = "https://api.allegro.pl/sale/issues/attachments/a?token=abc%2Fdef";
        _handler.Json("""{"id":"a"}""", upload);
        var declaration = new IssueAttachmentDeclaration { FileName = "a.pdf", Size = 3, MimeType = "application/pdf" };
        var attachment = await _api.PostPurchaseIssues.CreateAttachmentDeclarationAsync(declaration);
        Assert.Equal("/sale/issues/attachments", _handler.Uri.AbsolutePath);
        Assert.Equal(3, _handler.Payload.GetProperty("size").GetInt32());
        Assert.False(_handler.Payload.TryGetProperty("mimeType", out _));
        Assert.Equal(upload, attachment.UploadUrl);

        _handler.Json("""{"id":"a"}""");
        byte[] bytes = [0, 255, 12];
        await _api.PostPurchaseIssues.UploadAttachmentAsync(attachment.UploadUrl!, bytes, "application/pdf");
        Assert.Equal(upload, _handler.Uri.AbsoluteUri);
        Assert.Equal(HttpMethod.Put, _handler.Method);
        Assert.Equal(Beta, _handler.Accept);
        Assert.Equal("application/pdf", _handler.ContentType);
        Assert.Equal(bytes, _handler.Body);
    }

    [Fact]
    public async Task IssueDeclaration_RejectsMissingByteSize()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _api.PostPurchaseIssues.CreateAttachmentDeclarationAsync(new IssueAttachmentDeclaration { FileName = "a.pdf" }));
    }

    [Theory]
    [InlineData(true, "/sale/issues/attachments/a%2Fb")]
    [InlineData(false, "/messaging/message-attachments/a%2Fb")]
    public async Task AttachmentDownloads_AcceptBinaryResponses(bool dispute, string path)
    {
        byte[] bytes = [0, 255, 12];
        _handler.Response = new HttpResponseMessage { Content = new ByteArrayContent(bytes) };
        var result = dispute
            ? await _api.DisputeAttachments.DownloadAttachmentAsync("a/b")
            : await _api.Messaging.DownloadAttachmentAsync("a/b");
        Assert.Equal("*/*", _handler.Accept);
        Assert.Equal(path, _handler.Uri.AbsolutePath);
        Assert.Equal(bytes, result);
    }

    [Fact]
    public async Task WarrantyAttachment_PreservesSeparateUploadAndDownloadUrls()
    {
        const string upload = "https://upload.allegro.pl/after-sales-service-conditions/attachments/a?token=x";
        const string response = """{"id":"a","name":"document.pdf","url":"download"}""";
        _handler.Json(response, upload);
        var attachment = await _api.AfterSales.CreateAttachmentAsync("document.pdf");
        Assert.Equal("document.pdf", _handler.Payload.GetProperty("name").GetString());
        Assert.Equal(upload, attachment.UploadUrl);
        Assert.Equal("download", attachment.Url);

        _handler.Json(response);
        await _api.AfterSales.UploadAttachmentAsync(attachment.UploadUrl!, [1, 2]);
        Assert.Equal(HttpMethod.Put, _handler.Method);
        Assert.Equal(upload, _handler.Uri.AbsoluteUri);
        Assert.Equal("application/pdf", _handler.ContentType);

        _handler.Json(response);
        await _api.AfterSales.UploadAttachmentAsync(attachment.Id!, [1, 2]);
        Assert.Equal("https://upload.allegro.pl/after-sales-service-conditions/attachments/a", _handler.Uri.AbsoluteUri);
    }

    [Fact]
    public async Task ReturnPolicy_MapsDurationAndOmitsCreateOnlyFlagOnUpdate()
    {
        const string json = """{"withdrawalPeriod":"P14D","returnCost":{"coveredBy":"BUYER"},"seller":{"id":"s"}}""";
        _handler.Json(json);
        var request = new ReturnPolicyRequest
        {
            Name = "Returns", ReturnPeriod = 14, ShippingCosts = "BUYER", Availability = new ReturnAvailability("FULL")
        };
        var result = await _api.AfterSales.CreateReturnPolicyAsync(request);
        Assert.False(_handler.Payload.GetProperty("isFulfillment").GetBoolean());
        Assert.Equal("P14D", _handler.Payload.GetProperty("withdrawalPeriod").GetString());
        Assert.Equal("BUYER", _handler.Payload.GetProperty("returnCost").GetProperty("coveredBy").GetString());
        Assert.Equal("s", result.Seller!.Id);
        Assert.Equal(14, result.ReturnPeriod);
        Assert.Equal("BUYER", result.ShippingCosts);

        _handler.Json(json);
        await _api.AfterSales.UpdateReturnPolicyAsync("id", request with { IsFulfillment = true });
        Assert.False(_handler.Payload.TryGetProperty("isFulfillment", out _));

        _handler.Response = new HttpResponseMessage(HttpStatusCode.NoContent);
        await _api.AfterSales.DeleteReturnPolicyAsync("id");
        Assert.Equal(HttpMethod.Delete, _handler.Method);
        Assert.Equal("/after-sales-service-conditions/return-policies/id", _handler.Uri.AbsolutePath);
    }

    [Fact]
    public async Task Warranties_MapLegacyMonthsToIndividualPeriods()
    {
        _handler.Json("""{"individual":{"period":"P12M"},"corporate":{"lifetime":true}}""");
        var warranty = await _api.AfterSales.CreateWarrantyAsync(new WarrantyRequest
        {
            Name = "Warranty", Type = "SELLER", Period = 12, Corporate = new WarrantyPeriod(Lifetime: true),
            Attachment = new WarrantyAttachment { Id = "a", Name = "terms.pdf", Url = "download" }
        });
        var attachment = _handler.Payload.GetProperty("attachment");
        Assert.Equal("terms.pdf", attachment.GetProperty("name").GetString());
        Assert.False(attachment.TryGetProperty("url", out _));
        Assert.Equal("P12M", _handler.Payload.GetProperty("individual").GetProperty("period").GetString());
        Assert.False(_handler.Payload.TryGetProperty("period", out _));
        Assert.Equal(12, warranty.Period);
        Assert.True(warranty.Corporate!.Lifetime);

        _handler.Json("""{"individual":{"period":"P2Y"}}""");
        var implied = await _api.AfterSales.CreateImpliedWarrantyAsync(new ImpliedWarrantyRequest { Period = 24 });
        Assert.Equal("P2Y", _handler.Payload.GetProperty("individual").GetProperty("period").GetString());
        Assert.Equal(24, implied.Period);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImpliedWarrantyRequest { Period = 13 });
    }
}
