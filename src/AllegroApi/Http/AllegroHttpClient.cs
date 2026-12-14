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

        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.allegro.public.v1+json"));
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(_options.UserAgent);
        
        if (!string.IsNullOrEmpty(_options.AccessToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.AccessToken);
        }

        if (!string.IsNullOrEmpty(_options.AcceptLanguage))
        {
            _httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd(_options.AcceptLanguage);
        }
    }

    /// <summary>
    /// Perform GET request
    /// </summary>
    public async Task<T> GetAsync<T>(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("GET", url);
            using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<T>(response).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform GET request and return raw HTTP response (for binary files).
    /// </summary>
    public async Task<HttpResponseMessage> GetRawAsync(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("GET", url);
            var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            // Check for errors but don't deserialize - return raw response for binary content
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                await ThrowAppropriateException(response, content).ConfigureAwait(false);
            }
            return response;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform POST request
    /// </summary>
    public async Task<TResponse> PostAsync<TRequest, TResponse>(
        string endpoint, 
        TRequest data, 
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("POST", url, data);
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
            using var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<TResponse>(response).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform POST request and return raw HttpResponseMessage (useful for obtaining headers like Location).
    /// </summary>
    public async Task<HttpResponseMessage> PostRawAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        LogRequest("POST", url, data);
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
        var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var contentStr = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            await ThrowAppropriateException(response, contentStr).ConfigureAwait(false);
        }
        return response;
    }

    /// <summary>
    /// Perform POST request without response body
    /// </summary>
    public async Task PostAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("POST", url, data);
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
            using var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
            await HandleResponseAsync(response).ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform PUT request
    /// </summary>
    public async Task<TResponse> PutAsync<TRequest, TResponse>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("PUT", url, data);
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
            using var response = await _httpClient.PutAsync(url, content, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<TResponse>(response).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform PUT request without response body
    /// </summary>
    public async Task PutAsync<TRequest>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("PUT", url, data);
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
            using var response = await _httpClient.PutAsync(url, content, cancellationToken).ConfigureAwait(false);
            await HandleResponseAsync(response).ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform PUT request with binary content (byte[]) and return raw HttpResponseMessage.
    /// Useful for uploading files to absolute URLs returned by the API.
    /// </summary>
    public async Task<HttpResponseMessage> PutRawAsync(
        string endpoint,
        byte[] data,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, null);
        LogRequest("PUT", url);
        using var content = new ByteArrayContent(data);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        var response = await _httpClient.PutAsync(url, content, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var contentStr = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            await ThrowAppropriateException(response, contentStr).ConfigureAwait(false);
        }
        return response;
    }

    /// <summary>
    /// Perform POST request with binary content (byte[]) and return the raw HttpResponseMessage.
    /// Supports absolute URLs (e.g. the image upload host) as well as relative endpoints.
    /// </summary>
    public async Task<HttpResponseMessage> PostRawBytesAsync(
        string url,
        byte[] data,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("POST", url);
            using var content = new ByteArrayContent(data);
            content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            var response = await _httpClient.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var contentStr = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                await ThrowAppropriateException(response, contentStr).ConfigureAwait(false);
            }
            return response;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform PATCH request
    /// </summary>
    public async Task<TResponse> PatchAsync<TRequest, TResponse>(
        string endpoint,
        TRequest data,
        Dictionary<string, string>? queryParams = null,
        CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        return await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("PATCH", url, data);
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/vnd.allegro.public.v1+json");
            using var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = content };
            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<TResponse>(response).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Perform DELETE request
    /// </summary>
    public async Task DeleteAsync(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(endpoint, queryParams);
        await ExecuteWithRetryAsync(async () =>
        {
            LogRequest("DELETE", url);
            using var response = await _httpClient.DeleteAsync(url, cancellationToken).ConfigureAwait(false);
            await HandleResponseAsync(response).ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);
    }

    private const string BetaJson = "application/vnd.allegro.beta.v1+json";

    // Set Accept on each request so concurrent public and beta calls can share a client.
    internal Task<T> SendBetaAsync<T>(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        IEnumerable<KeyValuePair<string, string>>? query = null, object? body = null,
        Func<HttpContent>? createContent = null)
    {
        var url = BuildUrl(endpoint, query);
        return ExecuteWithRetryAsync(async () =>
        {
            LogRequest(method.Method, url, body);
            using var request = new HttpRequestMessage(method, url);
            request.Headers.Accept.ParseAdd(BetaJson);
            if (createContent != null)
                request.Content = createContent();
            else if (body != null)
                request.Content = new StringContent(JsonSerializer.Serialize(body, _jsonOptions), Encoding.UTF8, BetaJson);

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<T>(response).ConfigureAwait(false);
        }, cancellationToken);
    }

    internal Task<byte[]> GetPdfAsync(string endpoint, string? language, CancellationToken cancellationToken)
    {
        return ExecuteWithRetryAsync(async () =>
        {
            LogRequest("GET", endpoint);
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Accept.ParseAdd("application/pdf");
            if (!string.IsNullOrEmpty(language))
                request.Headers.AcceptLanguage.ParseAdd(language);

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                await HandleResponseAsync(response).ConfigureAwait(false);
            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken);
    }

    internal Task<T> PostMultipartAsync<T>(string endpoint, Func<MultipartFormDataContent> createContent,
        CancellationToken cancellationToken)
    {
        return ExecuteWithRetryAsync(async () =>
        {
            LogRequest("POST", endpoint);
            using var content = createContent();
            using var response = await _httpClient.PostAsync(endpoint, content, cancellationToken).ConfigureAwait(false);
            return await HandleResponseAsync<T>(response).ConfigureAwait(false);
        }, cancellationToken);
    }

    private string BuildUrl(string endpoint, IEnumerable<KeyValuePair<string, string>>? queryParams)
    {
        if (queryParams == null || !queryParams.Any())
            return endpoint;

        var queryString = string.Join("&", queryParams.Select(kvp => 
            $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
        
        return $"{endpoint}?{queryString}";
    }

    private async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        var attemptCount = 0;
        var maxAttempts = _options.MaxRetryAttempts + 1;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            attemptCount++;
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (AllegroRateLimitException ex)
            {
                if (attemptCount >= maxAttempts)
                    throw;

                var delay = ex.RetryAfterSeconds.HasValue
                    ? TimeSpan.FromSeconds(ex.RetryAfterSeconds.Value)
                    : TimeSpan.FromMilliseconds(_options.RetryDelayMilliseconds * attemptCount);

                _logger?.LogWarning("[Allegro API] Rate limit exceeded. Retrying after {Delay}s (attempt {Attempt}/{Max})", delay.TotalSeconds, attemptCount, maxAttempts);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (AllegroServerException)
            {
                if (attemptCount >= maxAttempts)
                    throw;

                var delay = TimeSpan.FromMilliseconds(_options.RetryDelayMilliseconds * attemptCount);
                _logger?.LogWarning("[Allegro API] Server error. Retrying after {DelayMs}ms (attempt {Attempt}/{Max})", delay.TotalMilliseconds, attemptCount, maxAttempts);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Genuine cancellation requested by the caller - propagate as-is.
                throw;
            }
            catch (HttpRequestException ex)
            {
                if (attemptCount >= maxAttempts)
                    throw new AllegroNetworkException("Network error occurred while communicating with the Allegro API", ex);

                var delay = TimeSpan.FromMilliseconds(_options.RetryDelayMilliseconds * attemptCount);
                _logger?.LogWarning("[Allegro API] Network error. Retrying after {DelayMs}ms (attempt {Attempt}/{Max})", delay.TotalMilliseconds, attemptCount, maxAttempts);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex)
            {
                // Not caller-requested (handled above) - treat as a request timeout.
                if (attemptCount >= maxAttempts)
                    throw new AllegroTimeoutException(
                        $"Request to the Allegro API timed out after {_options.TimeoutSeconds} seconds",
                        TimeSpan.FromSeconds(_options.TimeoutSeconds),
                        ex);

                var delay = TimeSpan.FromMilliseconds(_options.RetryDelayMilliseconds * attemptCount);
                _logger?.LogWarning("[Allegro API] Request timed out. Retrying after {DelayMs}ms (attempt {Attempt}/{Max})", delay.TotalMilliseconds, attemptCount, maxAttempts);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not AllegroApiException)
            {
                throw new AllegroApiException("Unexpected error occurred", ex);
            }
        }
    }

    private async Task<T> HandleResponseAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        LogResponse(response.StatusCode, content);

        if (response.IsSuccessStatusCode)
        {
            if (string.IsNullOrWhiteSpace(content))
                return default!;

            try
            {
                return JsonSerializer.Deserialize<T>(content, _jsonOptions)!;
            }
            catch (JsonException ex)
            {
                throw new AllegroApiException("Failed to deserialize response", ex);
            }
        }

        await ThrowAppropriateException(response, content).ConfigureAwait(false);
        return default!;
    }

    /// <summary>
    /// Read JSON body from HttpResponseMessage and deserialize to T using client's serializer settings.
    /// </summary>
    public async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(content))
            return default!;

        try
        {
            return JsonSerializer.Deserialize<T>(content, _jsonOptions)!;
        }
        catch (JsonException ex)
        {
            throw new AllegroApiException("Failed to deserialize response", ex);
        }
    }

    private async Task HandleResponseAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        LogResponse(response.StatusCode, content);

        if (!response.IsSuccessStatusCode)
        {
            await ThrowAppropriateException(response, content).ConfigureAwait(false);
        }
    }

    private Task ThrowAppropriateException(HttpResponseMessage response, string content)
    {
        ErrorsHolder? errors = null;
        AuthError? authError = null;

        try
        {
            if (!string.IsNullOrWhiteSpace(content))
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    authError = JsonSerializer.Deserialize<AuthError>(content, _jsonOptions);
                }
                else
                {
                    errors = JsonSerializer.Deserialize<ErrorsHolder>(content, _jsonOptions);
                }
            }
        }
        catch (JsonException)
        {
            // Ignore deserialization errors and use raw content
        }

        var message = errors?.Errors?.FirstOrDefault()?.Message 
            ?? authError?.ErrorDescription 
            ?? response.ReasonPhrase 
            ?? "Unknown error";

        switch (response.StatusCode)
        {
            case HttpStatusCode.BadRequest:
                throw new AllegroBadRequestException(message, errors?.Errors ?? new List<Error>());

            case HttpStatusCode.Unauthorized:
                throw new AllegroAuthenticationException(
                    authError?.ErrorDescription ?? "Authentication failed");

            case HttpStatusCode.Forbidden:
                var errorCode = errors?.Errors?.FirstOrDefault()?.Code;
                throw new AllegroAuthorizationException(message, errorCode ?? "FORBIDDEN");

            case HttpStatusCode.NotFound:
                throw new AllegroNotFoundException(message);

            case HttpStatusCode.Conflict:
                throw new AllegroConflictException(message, 
                    errors?.Errors?.FirstOrDefault()?.Code ?? "CONFLICT");

            case (HttpStatusCode)422: // Unprocessable Entity
                throw new AllegroUnprocessableEntityException(message, errors?.Errors ?? new List<Error>());

            case (HttpStatusCode)429: // Too Many Requests
                int? retryAfter = null;
                if (response.Headers.TryGetValues("Retry-After", out var retryValues))
                {
                    if (int.TryParse(retryValues.FirstOrDefault(), out var seconds))
                    {
                        retryAfter = seconds;
                    }
                }
                throw new AllegroRateLimitException(message, retryAfter);

            case HttpStatusCode.InternalServerError:
            case HttpStatusCode.BadGateway:
            case HttpStatusCode.ServiceUnavailable:
            case HttpStatusCode.GatewayTimeout:
                throw new AllegroServerException(message, response.StatusCode);

            default:
                throw new AllegroApiException($"Request failed with status {(int)response.StatusCode}: {message}", 
                    response.StatusCode);
        }
    }

    private void LogRequest(string method, string url, object? data = null)
    {
        if (!_options.EnableLogging || _logger == null)
            return;

        _logger.Log(_options.SdkLogLevel, "[Allegro API] {Method} {Url}", method, url);
        if (data != null)
            _logger.Log(_options.SdkLogLevel, "[Allegro API] Request body: {Body}", JsonSerializer.Serialize(data, _jsonOptions));
    }

    private void LogResponse(HttpStatusCode statusCode, string content)
    {
        if (!_options.EnableLogging || _logger == null)
            return;

        _logger.Log(_options.SdkLogLevel, "[Allegro API] Response: {StatusCode} {StatusName}", (int)statusCode, statusCode);
        if (!string.IsNullOrWhiteSpace(content))
            _logger.Log(_options.SdkLogLevel, "[Allegro API] Response body: {Body}", content);
    }

    public void Dispose()
    {
        if (_disposeHttpClient)
            _httpClient?.Dispose();
    }
}
