using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AllegroApi.Exceptions;

namespace AllegroApi.Authentication;

/// <summary>
/// Acquires and caches an application access token from the Allegro OAuth2 token
/// endpoint using the <c>client_credentials</c> grant, refreshing it automatically
/// shortly before it expires. Thread-safe.
/// </summary>
public sealed class ClientCredentialsTokenProvider : IAllegroTokenProvider, IDisposable
{
    // Refresh slightly before the real expiry to avoid races with in-flight requests.
    private static readonly TimeSpan ExpirySafetyMargin = TimeSpan.FromSeconds(60);

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string _tokenEndpoint;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly SemaphoreSlim _gate = new(1, 1);

    // Publish the token and its expiry together. A concurrent invalidation cannot
    // change the token between the freshness check and returning it to the caller.
    private sealed record CachedToken(string Value, DateTimeOffset ExpiresAt);
    private CachedToken? _cached;
    private CancellationTokenSource? _shutdown = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ClientCredentialsTokenProvider"/> class.
    /// </summary>
    /// <param name="tokenEndpoint">The OAuth2 token endpoint URL.</param>
    /// <param name="clientId">The OAuth2 client identifier.</param>
    /// <param name="clientSecret">The OAuth2 client secret.</param>
    /// <param name="httpClient">Optional HttpClient to use for token requests. When omitted, an internal one is created and disposed with the provider.</param>
    public ClientCredentialsTokenProvider(string tokenEndpoint, string clientId, string clientSecret, HttpClient? httpClient = null)
    {
        if (string.IsNullOrWhiteSpace(tokenEndpoint))
            throw new ArgumentException("Token endpoint cannot be null or empty.", nameof(tokenEndpoint));
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("Client id cannot be null or empty.", nameof(clientId));
        if (string.IsNullOrWhiteSpace(clientSecret))
            throw new ArgumentException("Client secret cannot be null or empty.", nameof(clientSecret));

        _tokenEndpoint = tokenEndpoint;
        _clientId = clientId;
        _clientSecret = clientSecret;
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient(AllegroAuthenticationHandler.CreatePrimaryHandler());
    }

    /// <inheritdoc />
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var shutdown = Volatile.Read(ref _shutdown);
        ObjectDisposedException.ThrowIf(shutdown is null, this);
        cancellationToken.ThrowIfCancellationRequested();

        var cached = Volatile.Read(ref _cached);
        if (cached != null && DateTimeOffset.UtcNow < cached.ExpiresAt)
            return cached.Value;

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            linked.Token.ThrowIfCancellationRequested();
            cached = Volatile.Read(ref _cached);
            if (cached != null && DateTimeOffset.UtcNow < cached.ExpiresAt)
                return cached.Value;

            var fresh = await RequestTokenAsync(linked.Token).ConfigureAwait(false);
            Volatile.Write(ref _cached, fresh);
            if (shutdown.IsCancellationRequested)
            {
                Invalidate();
                throw new OperationCanceledException(linked.Token);
            }
            return fresh.Value;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Invalidate() => Volatile.Write(ref _cached, null);

    // A delayed 401 must not evict the replacement obtained by another request.
    internal void InvalidateIfCurrent(string rejectedToken)
    {
        var cached = Volatile.Read(ref _cached);
        if (cached?.Value == rejectedToken)
            Interlocked.CompareExchange(ref _cached, null, cached);
    }

    private async Task<CachedToken> RequestTokenAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _tokenEndpoint);
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_clientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        request.Content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            // The token endpoint may echo credentials in its response or URL.
            throw new AllegroAuthenticationException(
                $"Failed to obtain an access token (HTTP {(int)response.StatusCode}).")
            {
                StatusCode = response.StatusCode
            };
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        OAuthTokenResponse? token;
        try
        {
            token = JsonSerializer.Deserialize<OAuthTokenResponse>(body);
        }
        catch (JsonException ex)
        {
            throw new AllegroAuthenticationException("Failed to parse the token endpoint response.", ex);
        }

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
            throw new AllegroAuthenticationException("The token endpoint did not return an access token.");

        var lifetime = TimeSpan.FromSeconds(Math.Max(token.ExpiresIn, 0));
        // Subtract the safety margin, but never produce a non-positive lifetime.
        if (lifetime > ExpirySafetyMargin)
            lifetime -= ExpirySafetyMargin;
        return new CachedToken(token.AccessToken, DateTimeOffset.UtcNow.Add(lifetime));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        var shutdown = Interlocked.Exchange(ref _shutdown, null);
        if (shutdown is null)
            return;

        // Cancel both the active grant and queued waiters. SemaphoreSlim.Dispose
        // is unsafe during WaitAsync/Release. This gate never creates an OS handle.
        try
        {
            shutdown.Cancel();
        }
        finally
        {
            Invalidate();
            shutdown.Dispose();
            if (_ownsHttpClient)
                _httpClient.Dispose();
        }
    }

    private sealed record OAuthTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; init; }

        [JsonPropertyName("token_type")]
        public string? TokenType { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; init; }

        [JsonPropertyName("scope")]
        public string? Scope { get; init; }
    }
}
