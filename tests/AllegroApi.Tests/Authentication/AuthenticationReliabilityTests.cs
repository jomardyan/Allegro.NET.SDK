using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AllegroApi.Authentication;
using AllegroApi.Configuration;
using AllegroApi.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace AllegroApi.Tests.Authentication;

public sealed class AuthenticationReliabilityTests
{
    private const string TokenEndpoint = "https://auth.example.test/token";
    private const string ApiEndpoint = "https://api.example.test/items";

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            send(request, token);
    }

    private static HttpResponseMessage OAuthResponse(string value, int lifetime = 3600) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new { access_token = value, expires_in = lifetime }))
        };

    private static HttpClient ApiClient(IAllegroTokenProvider provider, HttpMessageHandler inner, bool refresh = true) =>
        new(new AllegroAuthenticationHandler(provider, refresh) { InnerHandler = inner });

    [Fact]
    public async Task ParallelRequestsShareOneTokenRequestAndCanCancelIndependently()
    {
        var calls = 0;
        var pending = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var tokenClient = new HttpClient(new Handler(async (request, ct) =>
        {
            Interlocked.Increment(ref calls);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(TokenEndpoint, request.RequestUri!.AbsoluteUri);
            Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
            Assert.Equal("id:secret", Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)));
            Assert.Equal("grant_type=client_credentials", await request.Content!.ReadAsStringAsync(ct));
            return await pending.Task.WaitAsync(ct);
        }));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        var requests = Enumerable.Range(0, 100).Select(_ => provider.GetAccessTokenAsync()).ToArray();

        using var cts = new CancellationTokenSource();
        var wait = provider.GetAccessTokenAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait.WaitAsync(TimeSpan.FromSeconds(5)));

        pending.SetResult(OAuthResponse("shared"));
        var tokens = await Task.WhenAll(requests).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.All(tokens, value => Assert.Equal("shared", value));
        Assert.Equal(1, calls);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.GetAccessTokenAsync(cts.Token));
    }

    [Fact]
    public async Task DisposalCancelsActiveAndQueuedTokenRequestsWithoutClosingTheCallerClient()
    {
        var calls = 0;
        using var tokenClient = new HttpClient(new Handler(async (_, ct) =>
        {
            if (Interlocked.Increment(ref calls) == 1)
                await Task.Delay(Timeout.Infinite, ct);
            return OAuthResponse("new");
        }));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        var pending = Enumerable.Range(0, 50).Select(_ => provider.GetAccessTokenAsync()).ToArray();
        Assert.Equal(1, calls);
        provider.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.All(pending, request => Assert.True(request.IsCanceled));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => provider.GetAccessTokenAsync());
        Assert.Equal(1, calls);
        using var response = await tokenClient.GetAsync(TokenEndpoint);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task DelayedUnauthorizedResponseDoesNotEvictARefreshedToken()
    {
        var grants = 0;
        using var tokenClient = new HttpClient(new Handler((_, _) =>
            Task.FromResult(OAuthResponse($"token-{Interlocked.Increment(ref grants)}"))));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        var delayed = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var api = ApiClient(provider, new Handler((request, ct) =>
        {
            var token = request.Headers.Authorization!.Parameter;
            if (token == "token-1" && request.RequestUri!.Query == "?first")
                return delayed.Task.WaitAsync(ct);
            return Task.FromResult(new HttpResponseMessage(token == "token-1"
                ? HttpStatusCode.Unauthorized : HttpStatusCode.OK));
        }));

        var first = api.GetAsync(ApiEndpoint + "?first");
        using var second = await api.GetAsync(ApiEndpoint + "?second");
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        delayed.SetResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        using var completed = await first.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.Equal("token-2", await provider.GetAccessTokenAsync());
        Assert.Equal(2, grants);
    }

    [Fact]
    public async Task ZeroLifetimeIsNotCachedAndDisposedProviderCannotReturnOldToken()
    {
        var calls = 0;
        using var tokenClient = new HttpClient(new Handler((_, _) =>
            Task.FromResult(++calls == 1 ? OAuthResponse("expired", 0) : OAuthResponse("fresh"))));
        var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        Assert.Equal("expired", await provider.GetAccessTokenAsync());
        Assert.Equal("fresh", await provider.GetAccessTokenAsync());
        provider.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => provider.GetAccessTokenAsync());

        // Caller-supplied HttpClient remains usable.
        using var response = await tokenClient.GetAsync(TokenEndpoint);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Theory]
    [InlineData("invalid JSON")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"access_token\":\"    \"}")]
    public async Task InvalidTokenResponsesDoNotPoisonTheCache(string payload)
    {
        var calls = 0;
        using var tokenClient = new HttpClient(new Handler((_, _) => Task.FromResult(++calls == 1
            ? new HttpResponseMessage { Content = new StringContent(payload) }
            : OAuthResponse("recovered"))));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        await Assert.ThrowsAsync<AllegroAuthenticationException>(() => provider.GetAccessTokenAsync());
        Assert.Equal("recovered", await provider.GetAccessTokenAsync());
    }

    [Fact]
    public async Task RefreshFailureDisposesRejectedResponseAndKeepsCredentialsOutOfErrors()
    {
        var calls = 0;
        using var tokenClient = new HttpClient(new Handler((_, _) => Task.FromResult(++calls == 1
            ? OAuthResponse("old")
            : new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("sensitive-response"),
                ReasonPhrase = "sensitive-reason"
            })));
        using var provider = new ClientCredentialsTokenProvider(
            TokenEndpoint + "?key=sensitive-url", "id", "secret", tokenClient);
        var content = new StringContent("rejected");
        using var api = ApiClient(provider, new Handler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = content })));

        var error = await Assert.ThrowsAsync<AllegroAuthenticationException>(() => api.GetAsync(ApiEndpoint));
        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
        Assert.DoesNotContain("sensitive", error.ToString());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => content.ReadAsStringAsync());
    }

    private sealed class SingleUseContent : HttpContent
    {
        private bool _written;

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            if (_written)
                throw new InvalidOperationException("Body can be written only once.");
            _written = true;
            return stream.WriteAsync(new byte[] { 1, 0, 255 }, 0, 3);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 3;
            return true;
        }
    }

    [Fact]
    public async Task RetryReplaysSingleUseBodyWithHeadersVersionAndOptionsOnlyOnce()
    {
        var grants = 0;
        using var tokenClient = new HttpClient(new Handler((_, _) =>
            Task.FromResult(OAuthResponse($"token-{++grants}"))));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        var calls = 0;
        var key = new HttpRequestOptionsKey<int>("request-id");
        using var api = ApiClient(provider, new Handler(async (request, ct) =>
        {
            Assert.Equal($"token-{++calls}", request.Headers.Authorization!.Parameter);
            Assert.True(request.Options.TryGetValue(key, out var value));
            Assert.Equal(123, value);
            Assert.Equal(HttpVersion.Version20, request.Version);
            Assert.Equal(HttpVersionPolicy.RequestVersionExact, request.VersionPolicy);
            Assert.Equal("en-US", request.Headers.AcceptLanguage.Single().Value);
            Assert.Equal("application/pdf", request.Content!.Headers.ContentType!.MediaType);
            using var stream = new MemoryStream();
            await request.Content.CopyToAsync(stream, ct);
            Assert.Equal(new byte[] { 1, 0, 255 }, stream.ToArray());
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }));

        using var request = new HttpRequestMessage(HttpMethod.Post, ApiEndpoint)
        {
            Content = new SingleUseContent(),
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        request.Headers.AcceptLanguage.ParseAdd("en-US");
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        request.Options.Set(key, 123);

        using var response = await api.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(2, calls);
        Assert.Equal(2, grants);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task DisabledRefreshOrRedirectDoesNotReplayUnauthorizedRequest(bool refresh, bool redirect)
    {
        using var tokenClient = new HttpClient(new Handler((_, _) => Task.FromResult(OAuthResponse("token"))));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        var calls = 0;
        using var api = ApiClient(provider, new Handler((request, _) =>
        {
            calls++;
            if (redirect)
                request.RequestUri = new Uri("https://redirect.example.test/new");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        }), refresh);

        using var response = await api.GetAsync(ApiEndpoint);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(false, false, HttpStatusCode.TemporaryRedirect)]
    [InlineData(true, false, HttpStatusCode.PermanentRedirect)]
    [InlineData(false, true, HttpStatusCode.TemporaryRedirect)]
    [InlineData(true, true, HttpStatusCode.PermanentRedirect)]
    public async Task StandaloneAndTypedClientsRejectRedirectsForUploadsAndTokenGrants(
        bool typed, bool tokenGrant, HttpStatusCode status)
    {
        // A loopback listener exercises the real primary handlers without reaching Allegro.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var origin = $"http://{server.LocalEndpoint}";
        void Configure(AllegroApiOptions options)
        {
            options.BaseUrl = origin;
            options.TokenEndpoint = origin + "/token";
            options.MaxRetryAttempts = 0;
            options.AccessToken = tokenGrant ? null : "token";
            options.ClientId = "id";
            options.ClientSecret = "secret";
        }

        var options = new AllegroApiOptions();
        Configure(options);
        var services = new ServiceCollection();
        services.AddAllegroApi(Configure);
        using var container = services.BuildServiceProvider();
        using var sdk = typed ? container.GetRequiredService<AllegroApiClient>() : new AllegroApiClient(options);
        var pending = sdk.Images.UploadImageAsync([1, 2, 3], "image/png", timeout.Token);

        using var connection = await server.AcceptTcpClientAsync(timeout.Token);
        server.Stop();
        using var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        var firstLine = await reader.ReadLineAsync(timeout.Token);
        Assert.StartsWith(tokenGrant ? "POST /token " : "POST /sale/images ", firstLine);
        var length = 0;
        while (await reader.ReadLineAsync(timeout.Token) is { Length: > 0 } header)
            if (header.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                length = int.Parse(header.Split(':')[1]);
        Assert.True(length > 0);
        Assert.Equal(length, await reader.ReadBlockAsync(new char[length], timeout.Token));
        await stream.WriteAsync(Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {(int)status} Redirect\r\nLocation: {origin}/unexpected\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"),
            timeout.Token);

        var error = await Assert.ThrowsAnyAsync<AllegroApiException>(() => pending);
        Assert.Equal(status, error.StatusCode);
    }

    [Fact]
    public async Task TypedClientDoesNotReplayWithAStaticTokenOnUnauthorized()
    {
        var calls = 0;
        var services = new ServiceCollection();
        services.AddAllegroApi(options => options.AccessToken = "fixed")
            .ConfigurePrimaryHttpMessageHandler(() => new Handler((request, _) =>
            {
                calls++;
                Assert.Equal("Bearer fixed", request.Headers.Authorization!.ToString());
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            }));

        using var container = services.BuildServiceProvider();
        using var client = container.GetRequiredService<AllegroApiClient>();
        await Assert.ThrowsAsync<AllegroAuthenticationException>(() => client.Account.GetMeAsync());
        Assert.Equal(1, calls);
    }

    [Fact]
    public void TypedClientHonorsConfiguredTimeoutAboveHttpClientDefault()
    {
        var services = new ServiceCollection();
        var builder = services.AddAllegroApi(options =>
        {
            options.AccessToken = "token";
            options.TimeoutSeconds = 150;
        });
        using var container = services.BuildServiceProvider();
        using var client = container.GetRequiredService<IHttpClientFactory>().CreateClient(builder.Name);
        Assert.Equal(TimeSpan.FromSeconds(150), client.Timeout);
    }

    [Fact]
    public void TypedClientTreatsWhitespaceAccessTokenAsMissing()
    {
        var services = new ServiceCollection();
        services.AddAllegroApi(options =>
        {
            options.AccessToken = " ";
            options.ClientId = "id";
            options.ClientSecret = "secret";
        });
        using var container = services.BuildServiceProvider();
        Assert.IsType<ClientCredentialsTokenProvider>(container.GetRequiredService<IAllegroTokenProvider>());
        using var client = container.GetRequiredService<AllegroApiClient>();
    }

    [Fact]
    public async Task AlreadyUsedCallerClientKeepsItsOwnSettingsAuthorizationAndLifetime()
    {
        var requests = new List<(string? Host, string? Authorization)>();
        using var shared = new HttpClient(new Handler((request, _) =>
        {
            requests.Add((request.RequestUri?.Host, request.Headers.Authorization?.ToString()));
            if (request.RequestUri?.Host == "api.allegro.pl")
            {
                Assert.Equal("application/vnd.allegro.public.v1+json", request.Headers.Accept.Single().MediaType);
                Assert.Equal("en-US", request.Headers.AcceptLanguage.Single().Value);
                Assert.Equal("AllegroApi-CSharp", request.Headers.UserAgent.Single().Product!.Name);
            }
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent("{}") });
        }))
        {
            BaseAddress = new Uri("https://other.example.test/app/"),
            Timeout = TimeSpan.FromSeconds(23)
        };
        shared.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "caller-token");
        shared.DefaultRequestHeaders.Accept.ParseAdd("text/plain");
        shared.DefaultRequestHeaders.UserAgent.ParseAdd("Caller/1.0");
        shared.DefaultRequestHeaders.AcceptLanguage.ParseAdd("pl-PL");
        var originalHeaders = shared.DefaultRequestHeaders.ToString();
        using var before = await shared.GetAsync("before");

        using (var sdk = new AllegroApiClient(shared, new AllegroApiOptions { AccessToken = "sdk-token" }))
            await sdk.Account.GetMeAsync();

        Assert.Equal(new Uri("https://other.example.test/app/"), shared.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(23), shared.Timeout);
        Assert.Equal(originalHeaders, shared.DefaultRequestHeaders.ToString());
        using var response = await shared.GetAsync("after");
        Assert.Equal(3, requests.Count);
        Assert.Equal(("other.example.test", "Bearer caller-token"), requests[0]);
        Assert.Equal(("api.allegro.pl", "Bearer sdk-token"), requests[1]);
        Assert.Equal(("other.example.test", "Bearer caller-token"), requests[2]);
    }

    [Fact]
    public async Task StaticProviderHonorsCallerCancellation()
    {
        var provider = new StaticTokenProvider("token");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => provider.GetAccessTokenAsync(new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task CancelledTokenRequestReleasesGateForNextCaller()
    {
        var calls = 0;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var tokenClient = new HttpClient(new Handler(async (_, ct) =>
        {
            if (++calls == 1)
            {
                started.SetResult();
                await Task.Delay(Timeout.Infinite, ct);
            }
            return OAuthResponse("new");
        }));
        using var provider = new ClientCredentialsTokenProvider(TokenEndpoint, "id", "secret", tokenClient);
        using var cts = new CancellationTokenSource();
        var cancelled = provider.GetAccessTokenAsync(cts.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var next = provider.GetAccessTokenAsync();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Equal("new", await next.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void ConstructorsRejectMissingCredentialsBeforeStartingRequests()
    {
        Assert.Throws<ArgumentException>("accessToken", () => new StaticTokenProvider(" "));
        Assert.Throws<ArgumentException>("tokenEndpoint", () => new ClientCredentialsTokenProvider("", "id", "secret"));
        Assert.Throws<ArgumentException>("clientId", () => new ClientCredentialsTokenProvider(TokenEndpoint, "", "secret"));
        Assert.Throws<ArgumentException>("clientSecret", () => new ClientCredentialsTokenProvider(TokenEndpoint, "id", ""));
        Assert.Throws<ArgumentNullException>("tokenProvider", () => new AllegroAuthenticationHandler(null!));
    }

    [Fact]
    public void StandaloneCredentialsClientCanBeDisposedBeforeTheFirstRequest()
    {
        var options = new AllegroApiOptions { ClientId = "id", ClientSecret = "secret" };
        using var sdk = new AllegroApiClient(options);
        sdk.Dispose();
    }
}
