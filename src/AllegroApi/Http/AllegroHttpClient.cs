using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AllegroApi.Configuration;
using AllegroApi.Exceptions;
using AllegroApi.Models.Common;
using Microsoft.Extensions.Logging;

namespace AllegroApi.Http;

/// <summary>
/// Base HTTP client for making requests to Allegro API
/// </summary>
public class AllegroHttpClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly AllegroApiOptions _options;
    private readonly ILogger<AllegroHttpClient>? _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly bool _disposeHttpClient;
    private const string PublicJson = "application/vnd.allegro.public.v1+json";
    private const string BetaJson = "application/vnd.allegro.beta.v1+json";
    private readonly Uri _baseAddress;
    internal bool LoggingEnabled => _options.EnableLogging;
    internal string UploadBaseUrl { get; }

    internal static string PathSegment(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value is "." or "..")
            throw new ArgumentException("Expected a resource identifier.", nameof(value));
        return Uri.EscapeDataString(value);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AllegroHttpClient"/> class.
    /// </summary>
    /// <param name="httpClient">The underlying HttpClient.</param>
    /// <param name="options">API options.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="disposeHttpClient">
    /// Whether this instance owns the <paramref name="httpClient"/> and should dispose it.
    /// Set to <c>false</c> when the HttpClient is managed externally (e.g. by IHttpClientFactory).
    /// </param>
    public AllegroHttpClient(HttpClient httpClient, AllegroApiOptions options, ILogger<AllegroHttpClient>? logger = null, bool disposeHttpClient = true)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
        _disposeHttpClient = disposeHttpClient;

        _options.Validate();

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        _baseAddress = new Uri(_options.BaseUrl);
        UploadBaseUrl = _baseAddress.GetLeftPart(UriPartial.Authority) switch
        {
            "https://api.allegro.pl" => "https://upload.allegro.pl",
            "https://api.allegro.pl.allegrosandbox.pl" => "https://upload.allegro.pl.allegrosandbox.pl",
            var customOrigin => customOrigin
        };
        if (_disposeHttpClient)
            ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = _baseAddress;
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(PublicJson));
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(_options.UserAgent);

        if (!string.IsNullOrWhiteSpace(_options.AcceptLanguage))
        {
            _httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd(_options.AcceptLanguage);
        }
    }

    /// <summary>
    /// Perform GET request
    /// </summary>
    public Task<T> GetAsync<T>(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default) =>
        SendJsonAsync<T>(HttpMethod.Get, endpoint, cancellationToken, queryParams);

    /// <summary>
    /// Perform GET request and return raw HTTP response (for binary files).
    /// </summary>
    public Task<HttpResponseMessage> GetRawAsync(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Get, BuildUrl(endpoint, queryParams), cancellationToken, accept: "*/*");

    /// <summary>
    /// Perform POST request
    /// </summary>
    public Task<TResponse> PostAsync<TRequest, TResponse>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<TResponse>(HttpMethod.Post, endpoint, cancellationToken, queryParams, data);

    /// <summary>
    /// Perform POST request and return raw HttpResponseMessage (useful for obtaining headers like Location).
    /// </summary>
    public Task<HttpResponseMessage> PostRawAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, BuildUrl(endpoint, queryParams), cancellationToken, JsonBody(data, PublicJson));

    /// <summary>
    /// Perform POST request without response body
    /// </summary>
    public Task PostAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(HttpMethod.Post, endpoint, queryParams, cancellationToken, JsonBody(data, PublicJson));

    /// <summary>
    /// Perform PUT request
    /// </summary>
    public Task<TResponse> PutAsync<TRequest, TResponse>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<TResponse>(HttpMethod.Put, endpoint, cancellationToken, queryParams, data);

    /// <summary>
    /// Perform PUT request without response body
    /// </summary>
    public Task PutAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(HttpMethod.Put, endpoint, queryParams, cancellationToken, JsonBody(data, PublicJson));

    /// <summary>
    /// Perform PUT request with binary content (byte[]) and return raw HttpResponseMessage.
    /// Useful for uploading files to absolute URLs returned by the API.
    /// </summary>
    public Task<HttpResponseMessage> PutRawAsync(
        string endpoint,
        byte[] data,
        string contentType,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, endpoint, cancellationToken, BinaryBody(data, contentType));

    /// <summary>
    /// Perform POST request with binary content (byte[]) and return the raw HttpResponseMessage.
    /// Supports absolute URLs (e.g. the image upload host) as well as relative endpoints.
    /// </summary>
    public Task<HttpResponseMessage> PostRawBytesAsync(
        string url,
        byte[] data,
        string contentType,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, url, cancellationToken, BinaryBody(data, contentType));

    /// <summary>
    /// Perform PATCH request
    /// </summary>
    public Task<TResponse> PatchAsync<TRequest, TResponse>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<TResponse>(HttpMethod.Patch, endpoint, cancellationToken, queryParams, data);

    /// <summary>
    /// Perform DELETE request
    /// </summary>
    public Task DeleteAsync(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default) =>
        SendWithoutResultAsync(HttpMethod.Delete, endpoint, queryParams, cancellationToken);

    internal Task<T> SendJsonAsync<T>(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        IEnumerable<KeyValuePair<string, string>>? query = null, object? body = null, string? language = null,
        string? ifMatch = null, Action<HttpResponseMessage>? onSuccess = null) =>
        SendForResultAsync<T>(method, BuildUrl(endpoint, query), cancellationToken,
            body == null ? null : JsonBody(body, PublicJson), PublicJson, language, ifMatch, onSuccess);

    internal Task<T> SendBetaAsync<T>(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        IEnumerable<KeyValuePair<string, string>>? query = null, object? body = null,
        Func<HttpContent>? createContent = null, Action<HttpResponseMessage>? onSuccess = null) =>
        SendForResultAsync<T>(method, BuildUrl(endpoint, query), cancellationToken,
            createContent ?? (body == null ? null : JsonBody(body, BetaJson)), BetaJson, onSuccess: onSuccess);

    internal Task<T> PostMultipartAsync<T>(string endpoint, Func<MultipartFormDataContent> createContent,
        CancellationToken cancellationToken) =>
        SendForResultAsync<T>(HttpMethod.Post, endpoint, cancellationToken, createContent, PublicJson);

    internal Task<byte[]> GetPdfAsync(string endpoint, string? language, CancellationToken cancellationToken) =>
        SendForBytesAsync(HttpMethod.Get, endpoint, "application/pdf", cancellationToken, language: language);

    internal Task<byte[]> GetBinaryAsync(string endpoint, string accept, CancellationToken cancellationToken) =>
        SendForBytesAsync(HttpMethod.Get, endpoint, accept, cancellationToken);

    internal Task<byte[]> PostBinaryAsync<T>(string endpoint, T data, CancellationToken cancellationToken) =>
        SendForBytesAsync(HttpMethod.Post, endpoint, "application/octet-stream", cancellationToken, JsonBody(data, PublicJson));

    private async Task<byte[]> SendForBytesAsync(HttpMethod method, string url, string accept,
        CancellationToken cancellationToken, Func<HttpContent>? createContent = null, string? language = null)
    {
        using var response = await SendAsync(method, url, cancellationToken, createContent, accept, language).ConfigureAwait(false);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SendWithoutResultAsync(HttpMethod method, string endpoint,
        Dictionary<string, string>? query, CancellationToken cancellationToken, Func<HttpContent>? createContent = null)
    {
        using var response = await SendAsync(method, BuildUrl(endpoint, query), cancellationToken, createContent)
            .ConfigureAwait(false);
    }

    private async Task<T> SendForResultAsync<T>(HttpMethod method, string url, CancellationToken cancellationToken,
        Func<HttpContent>? createContent, string accept, string? language = null, string? ifMatch = null,
        Action<HttpResponseMessage>? onSuccess = null)
    {
        using var response = await SendAsync(method, url, cancellationToken, createContent, accept, language, ifMatch)
            .ConfigureAwait(false);
        onSuccess?.Invoke(response);
        return await ReadJsonAsync<T>(response, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads JSON without taking ownership of a raw response.</summary>
    public Task<T> ReadJsonAsync<T>(HttpResponseMessage response) => ReadJsonAsync<T>(response, CancellationToken.None);

    private async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(content))
            return default!;

        try
        {
            return JsonSerializer.Deserialize<T>(content, _jsonOptions)!;
        }
        catch (JsonException ex)
        {
            throw new AllegroApiException("Failed to deserialize response", ex) { StatusCode = response.StatusCode };
        }
    }

    // Serialize once even for lazy enumerables, but give each retry fresh, independently owned content.
    private Func<HttpContent> JsonBody(object? data, string mediaType)
    {
        string? json = null;
        return () => new StringContent(json ??= JsonSerializer.Serialize(data, _jsonOptions), Encoding.UTF8, mediaType);
    }

    private static Func<HttpContent> BinaryBody(byte[] data, string contentType)
    {
        ArgumentNullException.ThrowIfNull(data);
        var mediaType = MediaTypeHeaderValue.Parse(contentType);
        return () => new ByteArrayContent(data) { Headers = { ContentType = mediaType } };
    }

    private static string BuildUrl(string endpoint, IEnumerable<KeyValuePair<string, string>>? query)
    {
        if (query == null)
            return endpoint;
        var encoded = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        if (encoded.Length == 0)
            return endpoint;

        var separator = endpoint.EndsWith('?') || endpoint.EndsWith('&') ? "" : endpoint.Contains('?') ? "&" : "?";
        return endpoint + separator + encoded;
    }

    private Uri ResolveEndpoint(string endpoint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        // Validate the resolved URI before HttpClient or the authentication handler attaches a bearer token.
        var uri = new Uri(_baseAddress, endpoint);
        var origin = uri.GetLeftPart(UriPartial.Authority);
        if (uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 ||
            (origin != _baseAddress.GetLeftPart(UriPartial.Authority) && origin != UploadBaseUrl))
            throw new ArgumentException("Expected a URL on the configured API or upload host without a fragment.", nameof(endpoint));

        return uri;
    }

    // Success transfers the response to the caller. Failures are always disposed here, before any retry.
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        Func<HttpContent>? createContent = null, string accept = PublicJson, string? language = null, string? ifMatch = null)
    {
        var uri = ResolveEndpoint(endpoint);
        var allowReplay = method == HttpMethod.Get || method == HttpMethod.Put || method == HttpMethod.Delete
            || _options.RetryNonIdempotentRequests;
        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan delay;
            try
            {
                using var request = new HttpRequestMessage(method, uri);
                request.Headers.Accept.ParseAdd(accept);
                if (!string.IsNullOrWhiteSpace(_options.AccessToken))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.AccessToken);
                // Keep caller-owned clients usable for unrelated requests, even if already in use.
                if (!_disposeHttpClient)
                    request.Headers.UserAgent.ParseAdd(_options.UserAgent);
                var requestLanguage = string.IsNullOrWhiteSpace(language) ? _options.AcceptLanguage : language;
                if (!string.IsNullOrWhiteSpace(requestLanguage))
                    request.Headers.AcceptLanguage.ParseAdd(requestLanguage);
                if (!string.IsNullOrWhiteSpace(ifMatch))
                {
                    // Allegro also returns unquoted numeric ASN versions. Preserve those verbatim.
                    if (ifMatch.All(char.IsAsciiDigit))
                        request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
                    else
                        request.Headers.IfMatch.ParseAdd(ifMatch);
                }
                request.Content = createContent?.Invoke();

                if (_options.EnableLogging)
                    _logger?.Log(_options.SdkLogLevel, "[Allegro API] {Method} on {Host}", method, uri.Host);

                using var timeout = _disposeHttpClient ? null : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout?.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
                var response = await _httpClient.SendAsync(request, timeout?.Token ?? cancellationToken).ConfigureAwait(false);
                try
                {
                    if (_options.EnableLogging)
                        _logger?.Log(_options.SdkLogLevel, "[Allegro API] Response {StatusCode}", (int)response.StatusCode);
                    if (response.IsSuccessStatusCode)
                        return response;

                    var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    throw CreateException(response, content);
                }
                catch
                {
                    response.Dispose();
                    throw;
                }
            }
            catch (AllegroRateLimitException ex) when (attempt < _options.MaxRetryAttempts)
            {
                // A 429 is an explicit rejection, unlike a timeout or 5xx after a write.
                if (ex.RetryAfterSeconds is > int.MaxValue / 1000)
                    throw;
                delay = ex.RetryAfterSeconds is int seconds ? TimeSpan.FromSeconds(seconds) : Backoff(attempt);
            }
            catch (AllegroServerException ex) when (allowReplay && attempt < _options.MaxRetryAttempts &&
                ex.StatusCode is HttpStatusCode.InternalServerError or HttpStatusCode.BadGateway
                    or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout)
            {
                if (ex.RetryAfterSeconds is > int.MaxValue / 1000)
                    throw;
                delay = ex.RetryAfterSeconds is int seconds ? TimeSpan.FromSeconds(seconds) : Backoff(attempt);
            }
            catch (HttpRequestException ex)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!allowReplay || attempt >= _options.MaxRetryAttempts)
                    throw new AllegroNetworkException("Network error occurred while communicating with the Allegro API", ex);
                delay = Backoff(attempt);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                if (!allowReplay || attempt >= _options.MaxRetryAttempts)
                    throw new AllegroTimeoutException(
                        $"Request to the Allegro API timed out after {_options.TimeoutSeconds} seconds",
                        TimeSpan.FromSeconds(_options.TimeoutSeconds), ex);
                delay = Backoff(attempt);
            }

            if (_options.EnableLogging)
                _logger?.LogWarning("[Allegro API] Retrying {Method} in {Delay} ms (retry {Retry}/{Max})",
                    method, delay.TotalMilliseconds, attempt + 1, _options.MaxRetryAttempts);
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private TimeSpan Backoff(int attempt) =>
        TimeSpan.FromMilliseconds(Math.Min(int.MaxValue, (long)_options.RetryDelayMilliseconds << Math.Min(attempt, 31)));

    private AllegroApiException CreateException(HttpResponseMessage response, string content)
    {
        ErrorsHolder? errors = null;
        AuthError? authError = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(content))
            {
                errors = JsonSerializer.Deserialize<ErrorsHolder>(content, _jsonOptions);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    authError = JsonSerializer.Deserialize<AuthError>(content, _jsonOptions);
            }
        }
        catch (JsonException)
        {
            // Gateways can return HTML or text. Keep the HTTP status and never log the raw body.
        }

        var first = errors?.Errors?.FirstOrDefault();
        var message = new[] { first?.Message, first?.UserMessage, authError?.ErrorDescription, response.ReasonPhrase }
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "Unknown error";
        var code = string.IsNullOrWhiteSpace(first?.Code) ? authError?.ErrorType : first.Code;
        AllegroApiException exception = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => new AllegroBadRequestException(message, errors?.Errors ?? []),
            HttpStatusCode.Unauthorized => new AllegroAuthenticationException(message),
            HttpStatusCode.Forbidden => new AllegroAuthorizationException(message, code ?? "FORBIDDEN"),
            HttpStatusCode.NotFound => new AllegroNotFoundException(message),
            HttpStatusCode.Conflict => new AllegroConflictException(message, code ?? "CONFLICT"),
            HttpStatusCode.UnprocessableEntity => new AllegroUnprocessableEntityException(message, errors?.Errors ?? []),
            HttpStatusCode.TooManyRequests => new AllegroRateLimitException(message, RetryAfterSeconds(response)),
            >= HttpStatusCode.InternalServerError and < (HttpStatusCode)600 => new AllegroServerException(message, response.StatusCode)
                { RetryAfterSeconds = RetryAfterSeconds(response) },
            _ => new AllegroApiException($"Request failed with status {(int)response.StatusCode}: {message}", response.StatusCode)
        };
        exception.StatusCode = response.StatusCode;
        if (!string.IsNullOrWhiteSpace(code))
            exception.ErrorCode = code;
        exception.ErrorMetadata = first?.Metadata;
        return exception;
    }

    private static int? RetryAfterSeconds(HttpResponseMessage response)
    {
        var retry = response.Headers.RetryAfter;
        if (retry == null)
            return null;
        var delay = retry.Delta ?? (retry.Date!.Value - DateTimeOffset.UtcNow);
        return (int)Math.Clamp(Math.Ceiling(delay.TotalSeconds), 0, int.MaxValue);
    }

    public void Dispose()
    {
        if (_disposeHttpClient)
            _httpClient.Dispose();
    }
}
