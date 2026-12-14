using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Exceptions;
using AllegroApi.Http;
using Microsoft.Extensions.Logging;

namespace AllegroApi.Tests.Http;

public class TransportReliabilityTests
{
    private static AllegroHttpClient Client(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> send, int retries = 0,
        bool retryWrites = false, ILogger<AllegroHttpClient>? logger = null) =>
        new(new HttpClient(new Handler(send)), new AllegroApiOptions
        {
            AccessToken = "private-token",
            MaxRetryAttempts = retries,
            RetryDelayMilliseconds = 0,
            RetryNonIdempotentRequests = retryWrites,
            EnableLogging = logger != null
        }, logger);

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            send(request);
    }

    private sealed class ObservedContent(string body) : StringContent(body)
    {
        public bool Released { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Released = true;
            base.Dispose(disposing);
        }
    }

    [Theory]
    [InlineData(400, typeof(AllegroBadRequestException))]
    [InlineData(401, typeof(AllegroAuthenticationException))]
    [InlineData(403, typeof(AllegroAuthorizationException))]
    [InlineData(404, typeof(AllegroNotFoundException))]
    [InlineData(409, typeof(AllegroConflictException))]
    [InlineData(412, typeof(AllegroApiException))]
    [InlineData(422, typeof(AllegroUnprocessableEntityException))]
    [InlineData(429, typeof(AllegroRateLimitException))]
    [InlineData(500, typeof(AllegroServerException))]
    [InlineData(503, typeof(AllegroServerException))]
    public async Task ErrorEnvelope_PreservesStatusCodeMetadataAndValidationDetails(int status, Type expected)
    {
        var body = new ObservedContent("""
            {"errors":[{"code":"EXAMPLE","userMessage":"Please check","metadata":{"id":"a"}},
                       {"code":"SECOND","path":"product.id"}]}
            """);
        using var client = Client(_ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = body }));
        var error = await Assert.ThrowsAnyAsync<AllegroApiException>(() => client.GetAsync<object>("/offers"));
        Assert.IsType(expected, error);
        Assert.Equal((HttpStatusCode)status, error.StatusCode);
        Assert.Equal("EXAMPLE", error.ErrorCode);
        Assert.Equal("a", error.ErrorMetadata!["id"].ToString());
        Assert.Contains("Please check", error.Message);
        if (error is AllegroBadRequestException bad) Assert.Equal("product.id", bad.ValidationErrors[1].Path);
        if (error is AllegroUnprocessableEntityException invalid) Assert.Equal("SECOND", invalid.ValidationErrors[1].Code);
        Assert.True(body.Released);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("POST")]
    [InlineData("bytes")]
    public async Task RawMethods_DisposeRejectedResponseAndLeaveSuccessToCaller(string method)
    {
        var failure = new ObservedContent("gateway failure");
        var success = new ObservedContent("ok");
        var calls = 0;
        using var client = Client(_ => Task.FromResult(++calls == 1
            ? new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = failure }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = success }));

        Task<HttpResponseMessage> Send() => method switch
        {
            "GET" => client.GetRawAsync("/file"),
            "PUT" => client.PutRawAsync("/file", [1], "image/png"),
            "POST" => client.PostRawAsync("/file", new { id = "1" }),
            _ => client.PostRawBytesAsync("/file", [1], "image/png")
        };

        await Assert.ThrowsAsync<AllegroServerException>(Send);
        Assert.True(failure.Released);
        using (var response = await Send())
        {
            Assert.False(success.Released);
            Assert.Equal("ok", await response.Content.ReadAsStringAsync());
        }
        Assert.True(success.Released);
    }

    [Fact]
    public async Task MalformedSuccessBody_IncludesStatusAndReleasesContentWithoutRetry()
    {
        var calls = 0;
        var body = new ObservedContent("not-json");
        using var client = Client(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted) { Content = body });
        }, retries: 2);
        var error = await Assert.ThrowsAsync<AllegroApiException>(() => client.GetAsync<object>("/offers"));
        Assert.Equal(HttpStatusCode.Accepted, error.StatusCode);
        Assert.IsType<JsonException>(error.InnerException);
        Assert.True(body.Released);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("POST", "timeout", typeof(AllegroTimeoutException))]
    [InlineData("POST", "network", typeof(AllegroNetworkException))]
    [InlineData("POST", "server", typeof(AllegroServerException))]
    [InlineData("PATCH", "timeout", typeof(AllegroTimeoutException))]
    [InlineData("PATCH", "network", typeof(AllegroNetworkException))]
    [InlineData("PATCH", "server", typeof(AllegroServerException))]
    public async Task AmbiguousWriteFailure_IsNotReplayedByDefault(string method, string failure, Type exception)
    {
        var calls = 0;
        using var client = Client(_ =>
        {
            calls++;
            return failure switch
            {
                "timeout" => throw new TaskCanceledException(),
                "network" => throw new HttpRequestException(),
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))
            };
        }, retries: 3);
        await Assert.ThrowsAsync(exception, () => method == "POST"
            ? client.PostAsync("/file", new { amount = 1 })
            : client.PatchAsync<object, object>("/file", new { amount = 1 }));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(502, true)]
    [InlineData(503, true)]
    [InlineData(504, true)]
    [InlineData(429, false)]
    public async Task Retry_RecreatesRequestAndContentWithoutEnumeratingInputTwice(int status, bool optIn)
    {
        var enumerations = 0;
        IEnumerable<int> Items()
        {
            enumerations++;
            yield return 2;
        }
        var bodies = new List<string>();
        var rejected = new ObservedContent("{}");
        using var client = Client(async request =>
        {
            bodies.Add(await request.Content!.ReadAsStringAsync());
            if (bodies.Count == 1)
                return new HttpResponseMessage((HttpStatusCode)status)
                {
                    Content = rejected,
                    Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero) }
                };
            Assert.True(rejected.Released);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("42") };
        }, retries: 1, retryWrites: optIn);

        Assert.Equal(42, await client.PostAsync<object, int>("/orders", new { items = Items() }));
        Assert.Equal(1, enumerations);
        Assert.Equal(new[] { """{"items":[2]}""", """{"items":[2]}""" }, bodies);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task RetryAfter_HttpDateIsRespectedAndDelayCanBeCancelled(HttpStatusCode status)
    {
        var sent = 0;
        var firstResponse = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var client = Client(_ =>
        {
            sent++;
            var rejected = new HttpResponseMessage(status)
            {
                Headers = { RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddMinutes(2)) }
            };
            firstResponse.TrySetResult();
            return Task.FromResult(rejected);
        }, retries: 3);
        using var cancellation = new CancellationTokenSource();
        var operation = client.GetAsync<object>("/offers", cancellationToken: cancellation.Token);
        await firstResponse.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(operation.IsCompleted);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, sent);
    }

    [Theory]
    [InlineData("https://example.com/data")]
    [InlineData("//example.com/data")]
    [InlineData("http://api.allegro.pl/data")]
    [InlineData("https://api.allegro.pl:8080/data")]
    [InlineData("https://user@api.allegro.pl/data")]
    [InlineData("https://upload.allegro.pl.allegrosandbox.pl/data")]
    [InlineData("/data#ignored")]
    public async Task EndpointOutsideConfiguredScope_IsRejectedBeforeSendingCredentials(string endpoint)
    {
        using var client = Client(_ => throw new InvalidOperationException("Request reached the transport"));
        await Assert.ThrowsAsync<ArgumentException>(() => client.GetRawAsync(endpoint));
    }

    [Fact]
    public async Task LogsOmitRequestAndResponseDataIncludingOnRetry()
    {
        var logger = new RecordingLogger();
        var calls = 0;
        using var client = Client(request =>
        {
            Assert.Equal("/orders/private-id?existing=x&q=private%20value%26%2B", request.RequestUri!.PathAndQuery);
            Assert.Equal("private-token", request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(++calls == 1 ? HttpStatusCode.BadGateway : HttpStatusCode.OK)
            {
                Content = new StringContent("""{"value":"private-result"}""")
            });
        }, retries: 1, logger: logger);
        await client.PutAsync<object, JsonElement>("/orders/private-id?existing=x", new { name = "private-buyer" },
            new() { ["q"] = "private value&+" });
        Assert.Equal(2, calls);
        Assert.Contains(logger.Messages, entry => entry.Contains("502"));
        Assert.All(logger.Messages, entry => Assert.DoesNotContain("private", entry));
    }

    [Fact]
    public async Task ParallelPublicBetaAndPdfRequests_KeepHeadersAndResponsesIsolated()
    {
        const int count = 240;
        var started = 0;
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(new Handler(async request =>
        {
            if (Interlocked.Increment(ref started) == count) pending.TrySetResult();
            await pending.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var uri = request.RequestUri!;
            var pdf = uri.AbsolutePath.EndsWith("/files", StringComparison.Ordinal);
            var beta = uri.AbsolutePath == "/messaging/threads" && uri.Query.Contains("page.id=");
            var accept = pdf ? "application/pdf" : beta
                ? "application/vnd.allegro.beta.v1+json" : "application/vnd.allegro.public.v1+json";
            Assert.Equal(accept, Assert.Single(request.Headers.Accept).MediaType);
            Assert.Equal(pdf ? "pl-PL" : "en-US", Assert.Single(request.Headers.AcceptLanguage).Value);
            Assert.Equal("sdk", request.Headers.Authorization?.Parameter);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = pdf ? new ByteArrayContent([37, 80, 68, 70]) : new StringContent("""{"threads":[]}""")
            };
        }));
        using var sdk = new AllegroApiClient(http, new AllegroApiOptions { AccessToken = "sdk", MaxRetryAttempts = 0 });
        await Task.WhenAll(Enumerable.Range(0, count).Select(async i =>
        {
            switch (i % 3)
            {
                case 0:
                    await sdk.Messaging.GetThreadsAsync(offset: i);
                    break;
                case 1:
                    await sdk.Messaging.Beta.GetThreadsAsync(pageId: $"page/{i}");
                    break;
                default:
                    var pdf = await sdk.CustomerReturns.DownloadCustomerReturnPdfAsync($"return-{i}", "pl-PL");
                    Assert.Equal(new byte[] { 37, 80, 68, 70 }, pdf);
                    break;
            }
        }));
        Assert.Equal(count, started);
        Assert.Empty(http.DefaultRequestHeaders);
    }

    [Fact]
    public async Task RetryAfterInPast_RetriesOnceWithSameBinaryPayload()
    {
        var attempts = 0;
        using var client = Client(async request =>
        {
            Assert.Equal("application/pdf", request.Content!.Headers.ContentType?.MediaType);
            Assert.Equal(new byte[] { 0, 1, 255 }, await request.Content.ReadAsByteArrayAsync());
            return ++attempts == 1
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UnixEpoch) }
                }
                : new HttpResponseMessage(HttpStatusCode.NoContent);
        }, retries: 1);
        using var response = await client.PutRawAsync("/file", [0, 1, 255], "application/pdf");
        Assert.Equal(2, attempts);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task InvalidRetryHeader_PreservesRateLimitException()
    {
        using var client = Client(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.TryAddWithoutValidation("Retry-After", "invalid");
            return Task.FromResult(response);
        });
        var error = await Assert.ThrowsAsync<AllegroRateLimitException>(() => client.DeleteAsync("/item"));
        Assert.Null(error.RetryAfterSeconds);
        Assert.Null(error.RetryAfterDate);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ExcessiveRetryDelay_PropagatesOriginalFailureWithoutOverflow(HttpStatusCode status)
    {
        var attempts = 0;
        using var client = Client(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromDays(60)) }
            });
        }, retries: 1);

        var error = await Assert.ThrowsAnyAsync<AllegroApiException>(() =>
            client.GetAsync<object>("/offers").WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task UnsupportedServerMethod_IsNeverRetried()
    {
        var attempts = 0;
        using var client = Client(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotImplemented));
        }, retries: 3);
        var error = await Assert.ThrowsAsync<AllegroServerException>(() => client.GetAsync<object>("/offers"));
        Assert.Equal(HttpStatusCode.NotImplemented, error.StatusCode);
        Assert.Equal(1, attempts);
    }

    private sealed class RecordingLogger : ILogger<AllegroHttpClient>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
