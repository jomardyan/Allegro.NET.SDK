using System.Net;
using System.Net.Http.Headers;

namespace AllegroApi.Authentication;

/// <summary>
/// A <see cref="DelegatingHandler"/> that attaches the OAuth2 bearer token from an
/// <see cref="IAllegroTokenProvider"/> to every outgoing request and, when enabled,
/// transparently refreshes the token once on a 401 response and retries.
/// </summary>
public sealed class AllegroAuthenticationHandler : DelegatingHandler
{
    private readonly IAllegroTokenProvider _tokenProvider;
    private readonly bool _autoRefresh;

    // Redirects run inside the primary handler, after endpoint validation.
    // A 307 or 308 could otherwise forward the request body to another origin.
    internal static HttpClientHandler CreatePrimaryHandler() => new() { AllowAutoRedirect = false };

    /// <summary>
    /// Initializes a new instance of the <see cref="AllegroAuthenticationHandler"/> class.
    /// </summary>
    /// <param name="tokenProvider">The token provider.</param>
    /// <param name="autoRefresh">Whether to refresh the token and retry once on a 401 response.</param>
    public AllegroAuthenticationHandler(IAllegroTokenProvider tokenProvider, bool autoRefresh = true)
    {
        _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
        _autoRefresh = autoRefresh && tokenProvider is not StaticTokenProvider;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // StreamContent and custom content may be single-use. Buffer those before
        // sending so a refresh can replay the original bytes. JSON and raw byte
        // uploads are already repeatable and do not need a copy on the happy path.
        var originalUri = request.RequestUri;
        byte[]? buffered = null;
        if (_autoRefresh && request.Content != null && !CanReplay(request.Content))
            buffered = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!_autoRefresh || response.StatusCode != HttpStatusCode.Unauthorized ||
            request.RequestUri != originalUri ||
            (response.RequestMessage != null && response.RequestMessage.RequestUri != originalUri))
            return response;

        // Release the rejected response even when refresh fails or is cancelled.
        response.Dispose();
        if (_tokenProvider is ClientCredentialsTokenProvider credentials)
            credentials.InvalidateIfCurrent(token);
        else
            _tokenProvider.Invalidate();

        var refreshed = await _tokenProvider.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        using var retry = new HttpRequestMessage(request.Method, originalUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };

        if (request.Content != null)
        {
            var bytes = buffered ?? await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            retry.Content = new ByteArrayContent(bytes);
            foreach (var header in request.Content.Headers)
                retry.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        foreach (var header in request.Headers)
            retry.Headers.TryAddWithoutValidation(header.Key, header.Value);
        foreach (var option in request.Options)
            retry.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);

        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed);
        return await base.SendAsync(retry, cancellationToken).ConfigureAwait(false);
    }

    private static bool CanReplay(HttpContent content) =>
        content is ByteArrayContent || (content is MultipartContent multipart && multipart.All(CanReplay));
}
